using AgentMemory.AgentFramework;
using Core.Agents.Chat.Orchestration;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

[YieldsOutput(typeof(List<ChatMessage>))]
internal sealed partial class AgentExecutor(string id, AIAgent agent, WorkflowSession workflowSession) : Executor(id)
{
    [MessageHandler]
    private async ValueTask HandleAsync(RoutedAgent routingAgent, IWorkflowContext context, CancellationToken ct)
    {
        var messages = await context.ReadStateAsync<List<ChatMessage>>("messages", scopeName: "chat", ct)
            ?? throw new InvalidOperationException("No hay mensajes en el estado.");

        var session = (await agent.CreateSessionAsync(ct))
            .WithMemoryIdentity(
                userId: workflowSession.UserId.ToString(),
                sessionId: workflowSession.SessionId.ToString());

        List<AgentResponseUpdate> updates = [];
        await foreach (var update in agent.RunStreamingAsync(messages, session, cancellationToken: ct))
        {
            updates.Add(update);
            await context.AddEventAsync(new AgentResponseUpdateEvent(Id, update), ct);
        }

        List<ChatMessage> history = [.. messages, .. updates.ToAgentResponse().Messages];
        await context.YieldOutputAsync(history, ct);
    }
}
