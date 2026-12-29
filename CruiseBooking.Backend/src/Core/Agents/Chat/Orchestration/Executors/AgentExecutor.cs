using AgentMemory.AgentFramework;
using Core.Agents.Chat.Approvals;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Shared.Domain.Exceptions;

namespace Core.Agents.Chat.Orchestration.Executors;

[YieldsOutput(typeof(List<ChatMessage>))]
internal sealed partial class AgentExecutor(string id, AIAgent agent, WorkflowSession workflowSession, ApprovalResume? approvalResume, IServiceProvider serviceProvider) : Executor(id)
{
    [MessageHandler]
    private async ValueTask HandleAsync(RoutedAgent routingAgent, IWorkflowContext context, CancellationToken ct)
    {
        var messages = await context.ReadStateAsync<List<ChatMessage>>("messages", scopeName: "chat", ct)
            ?? throw new InvalidOperationException("No hay mensajes en el estado.");

        AgentSession session;
        IEnumerable<ChatMessage> input;

        if (approvalResume is null)
        {
            session = (await agent.CreateSessionAsync(ct))
                .WithMemoryIdentity(
                    userId: workflowSession.UserId.ToString(),
                    sessionId: workflowSession.SessionId.ToString());
            input = messages;
        }
        else
        {
            var pending = approvalResume.Pending;
            session = await agent.DeserializeSessionAsync(pending.Session, cancellationToken: ct);

            var reason = approvalResume.Approved ? null : "El usuario ha rechazado la operación";
            input = [new ChatMessage(ChatRole.User, [pending.Request.CreateResponse(approvalResume.Approved, reason)])];
        }

        List<AgentResponseUpdate> updates = [];
        await foreach (var update in agent.RunStreamingAsync(input, session, cancellationToken: ct))
        {
            updates.Add(update);
            await context.AddEventAsync(new AgentResponseUpdateEvent(Id, update), ct);
        }

        var approvalRequest = updates.SelectMany(u => u.Contents).OfType<ToolApprovalRequestContent>().FirstOrDefault();
        if (approvalRequest?.ToolCall is FunctionCallContent call)
        {
            try
            {
                var builder = serviceProvider.GetRequiredKeyedService<IApprovalSummaryBuilder>(call.Name);
                var summary = await builder.GetSummaryAsync(workflowSession.SessionId, call.Arguments, ct);

                var approval = new PendingApproval(
                    approvalRequest.RequestId,
                    workflowSession.UserId,
                    routingAgent,
                    await agent.SerializeSessionAsync(session, cancellationToken: ct),
                    summary,
                    approvalRequest);

                await context.AddEventAsync(new ApprovalEvent { Approval = approval }, ct);
            }
            catch(ControlledException ex)
            {
                var notice = new AgentResponseUpdate(ChatRole.Assistant, $"\n\n{ex.Message}");
                updates.Add(notice);
                await context.AddEventAsync(new AgentResponseUpdateEvent(Id, notice), ct);
            }
        }

        var responseMessages = updates.ToAgentResponse().Messages;
        foreach (var message in responseMessages)
        {
            message.Contents = [.. message.Contents.Where(c => c is not ToolApprovalRequestContent and not ToolApprovalResponseContent)];
        }

        List<ChatMessage> history = [.. messages, .. responseMessages];

        await context.YieldOutputAsync(history, ct);
    }
}
