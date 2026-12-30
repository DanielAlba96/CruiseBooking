using Core.Agents.Models;
using Core.Agents.Resources;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AGUI.Abstractions;
using AGUI.Server;

namespace Core.Agents.Chat;

/// <summary>
/// Agente personalizado para adaptar los eventos del workflow a los de un agente unico. Necesario para el protocolo AG-UI.
/// </summary>
public sealed class CruiseAssistantAgent(IChatManager chatManager) : AIAgent
{
    public override string Name => "cruise_assistant";

    protected override ValueTask<AgentSession> CreateSessionCoreAsync(CancellationToken cancellationToken = default)
        => ValueTask.FromResult<AgentSession>(new CruiseAssistantSession());

    protected override ValueTask<JsonElement> SerializeSessionCoreAsync(AgentSession session, JsonSerializerOptions? jsonSerializerOptions = null, CancellationToken cancellationToken = default)
        => ValueTask.FromResult(JsonSerializer.SerializeToElement(new { }));

    protected override ValueTask<AgentSession> DeserializeSessionCoreAsync(JsonElement serializedState, JsonSerializerOptions? jsonSerializerOptions = null, CancellationToken cancellationToken = default)
        => ValueTask.FromResult<AgentSession>(new CruiseAssistantSession());

    protected override async Task<AgentResponse> RunCoreAsync(IEnumerable<ChatMessage> messages, AgentSession? session = null, AgentRunOptions? options = null, CancellationToken cancellationToken = default)
    {
        return await RunCoreStreamingAsync(messages, session, options, cancellationToken)
            .ToAgentResponseAsync(cancellationToken);
    }

    protected override async IAsyncEnumerable<AgentResponseUpdate> RunCoreStreamingAsync(IEnumerable<ChatMessage> messages, AgentSession? session = null, AgentRunOptions? options = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var input = GetRunAgentInput(options);

        if (!Guid.TryParse(input.ThreadId, out var sessionId))
        {
            yield return Error(ErrorMessages.InvalidThreadId);
            yield break;
        }

        IAsyncEnumerable<ChatStreamEvent> chatEvents;

        if (input.Resume is not null && input.Resume.Count > 0)
        {
            var resume = input.Resume[0];
            chatEvents = chatManager.StartChatStreamWithApprovalAsync(sessionId, resume.InterruptId, IsApproved(resume), cancellationToken);
        }
        else
        {
            var message = messages.LastOrDefault(m => m.Role == ChatRole.User)?.Text;
            if (string.IsNullOrWhiteSpace(message) || message.Length > 2000)
            {
                yield return Error(ErrorMessages.InvalidMessageLength);
                yield break;
            }

            chatEvents = chatManager.StartChatStreamAsync(sessionId, message, cancellationToken);
        }

        var messageId = Guid.NewGuid().ToString("N");

        await foreach (var chatEvent in chatEvents)
        {
            switch (chatEvent)
            {
                case ChatStreamEventToken token:
                    yield return Text(token.Text, messageId);
                    break;

                case ChatStreamEventApproval approval:
                    yield return ApprovalRequest(approval);
                    break;

                case ChatStreamEventError error:
                    yield return Error(error.Reason);
                    yield break;
            }
        }
    }

    private static RunAgentInput GetRunAgentInput(AgentRunOptions? options)
    {
        return options is ChatClientAgentRunOptions { ChatOptions: { } chatOptions }
            && chatOptions.TryGetRunAgentInput(out RunAgentInput? input)
            ? input
            : throw new InvalidOperationException(ErrorMessages.NotAguiRequest);
    }

    private static AgentResponseUpdate Text(string text, string messageId)
        => new(ChatRole.Assistant, text) { MessageId = messageId };

    private static AgentResponseUpdate Error(string reason)
        => new() { RawRepresentation = new ChatResponseUpdate { RawRepresentation = new RunErrorEvent { Message = reason } } };

    private static AgentResponseUpdate ApprovalRequest(ChatStreamEventApproval approval)
    {
        var arguments = new Dictionary<string, object?>
        {
            ["summary"] = JsonSerializer.SerializeToElement(approval.Summary, JsonSerializerOptions.Web)
        };

        var call = new FunctionCallContent(approval.CallId, "booking_operation", arguments);

        return new(ChatRole.Assistant, [new ToolApprovalRequestContent(approval.CallId, call)]);
    }

    private static bool IsApproved(AGUIResume resume)
    => resume is { Status: "resolved", Payload: { ValueKind: JsonValueKind.Object } payload }
        && payload.TryGetProperty("approved", out var approved)
        && approved.ValueKind == JsonValueKind.True;

    private sealed class CruiseAssistantSession : AgentSession;
}
