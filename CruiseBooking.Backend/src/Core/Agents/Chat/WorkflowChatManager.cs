using Core.Agents.Chat.Approvals;
using Core.Agents.Chat.Orchestration;
using Core.Agents.Common;
using Core.Agents.Models;
using Core.Agents.Resources;
using Core.Application.Models;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Shared.Domain.Services;
using System.Runtime.CompilerServices;

namespace Core.Agents.Chat;

/// <summary>
/// Gestor de chat mediante un workflow con forma de grafo.
/// Un nodo de decision determina cual de los agentes disponibles debe responder a cada mensaje del usuario.
/// Las aprobacionbes se realizan de forma nativa con MAF.
/// </summary>
internal class WorkflowChatManager(
    IWorkflowFactory workflowFactory,
    ICacheService cacheService,
    UserInfo userInfo,
    IChatReducer reducer,
    ILogger<WorkflowChatManager> logger) : IChatManager
{
    private readonly ICacheService _cacheService = cacheService;
    private readonly UserInfo _userInfo = userInfo;
    private readonly IWorkflowFactory _workflowFactory = workflowFactory;
    private readonly IChatReducer _reducer = reducer;
    private readonly ILogger<WorkflowChatManager> _logger = logger;

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatStreamEvent> StartChatStreamAsync(
        Guid sessionId,
        string message,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var workflowSession = await LoadSessionAsync(sessionId);

        await foreach (var e in StreamChatCoreAsync(workflowSession, new ChatMessage(ChatRole.User, message), null, ct))
            yield return e;
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<ChatStreamEvent> StartChatStreamWithApprovalAsync(
        Guid sessionId,
        string toolCallId,
        bool approved, 
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        var workflowSession = await LoadSessionAsync(sessionId);
        var pendingApproval = await _cacheService.GetAsync<PendingApproval>(ChatCacheKeyReference.PendingApproval(sessionId), ct);
        if (pendingApproval is null
            || pendingApproval.CallId != toolCallId
            || pendingApproval.UserId != _userInfo.Id)
        {
            yield return new ChatStreamEventError(ErrorMessages.ChatStreamFailed);
            yield break;
        }

        await _cacheService.RemoveAsync(ChatCacheKeyReference.PendingApproval(sessionId), ct);

        await foreach (var e in StreamChatCoreAsync(workflowSession, null, new ApprovalResume(pendingApproval, approved), ct))
            yield return e;
    }

    private async IAsyncEnumerable<ChatStreamEvent> StreamChatCoreAsync(
        WorkflowSession workflowSession,
        ChatMessage? message,
        ApprovalResume? approvalResume,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        if (message is not null)
        {
            workflowSession.Messages.Add(message);
        }

        LogContextSize("entrada", workflowSession.SessionId, workflowSession.Messages);

        var workflow = _workflowFactory.CreateChatWorkflow(workflowSession, approvalResume);
        await using StreamingRun run = await InProcessExecution.RunStreamingAsync(workflow, workflowSession.Messages, cancellationToken: ct);
        await run.TrySendMessageAsync(new TurnToken(emitEvents: true));

        List<ChatMessage>? newMessages = [];
        await foreach (var evt in run.WatchStreamAsync(ct))
        {
            switch (evt)
            {
                case AgentResponseUpdateEvent agentResponse:
                    if (!string.IsNullOrEmpty(agentResponse.Update.Text))
                        yield return new ChatStreamEventToken(agentResponse.Update.Text);
                    break;

                case WorkflowOutputEvent output when output.Is<List<ChatMessage>>():
                    newMessages = output.As<List<ChatMessage>>();
                    break;

                case ApprovalEvent approvalEvent:
                    await _cacheService.SetAsync(
                        ChatCacheKeyReference.PendingApproval(workflowSession.SessionId),
                        approvalEvent.Approval,
                        TimeSpan.FromMinutes(10),
                        ct);
                    yield return new ChatStreamEventApproval(approvalEvent.Approval.CallId, approvalEvent.Approval.Summary);
                    break;

                case WorkflowErrorEvent:
                case ExecutorFailedEvent:
                    yield return new ChatStreamEventError(ErrorMessages.ChatStreamFailed);
                    yield break;
            }
        }

        if (newMessages is { Count: > 0 })
            workflowSession = workflowSession with { Messages = Sanitize(newMessages) };

        var compactedMessages = await _reducer.ReduceAsync(workflowSession.Messages, ct);
        workflowSession = workflowSession with
        {
            Messages = [.. Sanitize(compactedMessages)]
        };

        await _cacheService.SetAsync(ChatCacheKeyReference.State(workflowSession.SessionId), workflowSession,
            TimeSpan.FromMinutes(10),
            CancellationToken.None);

        LogContextSize("salida", workflowSession.SessionId, workflowSession.Messages);
    }

    private async Task<WorkflowSession> LoadSessionAsync(Guid sessionId)
    {
        var workflowSession = await _cacheService.GetAsync<WorkflowSession>(ChatCacheKeyReference.State(sessionId), CancellationToken.None);
        if (workflowSession is null)
            return new WorkflowSession(sessionId, _userInfo.Id, []);

        if (workflowSession.UserId != _userInfo.Id)
            throw new UnauthorizedAccessException(ErrorMessages.SessionAccessDenied);

        if (workflowSession.SessionId != sessionId)
            throw new InvalidOperationException(ErrorMessages.SessionIdMismatch);

        if (workflowSession.Messages is null)
            throw new InvalidOperationException(ErrorMessages.SessionHasNoMessages);

        return workflowSession;
    }

    private static List<ChatMessage> Sanitize(IEnumerable<ChatMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);

        List<ChatMessage> sanitized = [];

        foreach (var message in messages)
        {
            var contents = message.Contents.Where(IsRelevant).ToList();
            if (contents.Count == 0)
                continue;

            if (contents.Count == message.Contents.Count)
            {
                sanitized.Add(message);
                continue;
            }

            sanitized.Add(new ChatMessage(message.Role, contents)
            {
                AuthorName = message.AuthorName,
                MessageId = message.MessageId,
                CreatedAt = message.CreatedAt,
                AdditionalProperties = message.AdditionalProperties
            });
        }

        return sanitized;
    }

    private static bool IsRelevant(AIContent content) => content switch
    {
        TextReasoningContent => false,
        TextContent text => !string.IsNullOrWhiteSpace(text.Text),
        _ => true
    };

    private void LogContextSize(string stage, Guid sessionId, List<ChatMessage> messages)
    {
        if (!_logger.IsEnabled(LogLevel.Debug))
            return;

        var characters = messages.SelectMany(m => m.Contents).Sum(EstimateLength);

        _logger.LogDebug("Contexto [{Stage}] de la sesión {SessionId}: {Messages} mensajes, ~{Tokens} tokens estimados",
            stage, sessionId, messages.Count, characters / 4);
    }

    private static int EstimateLength(AIContent content) => content switch
    {
        TextContent text => text.Text.Length,
        TextReasoningContent reasoning => reasoning.Text.Length,
        FunctionResultContent result => result.Result?.ToString()?.Length ?? 0,
        FunctionCallContent call => call.Name.Length + 32,
        _ => 0
    };
}
