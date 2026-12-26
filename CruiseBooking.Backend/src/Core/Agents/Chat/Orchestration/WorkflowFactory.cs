#pragma warning disable MEAI001 // IDecisionClient esta en fase experimental.

using Core.Agents.Chat.Orchestration.Executors;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Core.Agents.Chat.Orchestration;

internal class WorkflowFactory(IAgentFactory agentFactory, IDecisionClient decisionClient) : IWorkflowFactory
{
    private readonly IAgentFactory _agentFactory = agentFactory;
    private readonly IDecisionClient _decisionClient = decisionClient;

    public Workflow CreateChatWorkflow(WorkflowSession session)
    {
        var triageExecutor = new TriageExecutor(_decisionClient);

        var agents = _agentFactory.CreateChatAgents(session.SessionId);
        var bookingExecutor =  new  AgentExecutor("booking", agents.Booking, session);
        var managementExecutor = new AgentExecutor("management", agents.Management, session);
        var generalExecutor = new AgentExecutor("general", agents.General, session);

        return new WorkflowBuilder(triageExecutor)
            .AddEdge<RoutedAgent>(triageExecutor, bookingExecutor,
                condition: decision => decision == RoutedAgent.Booking)
            .AddEdge<RoutedAgent>(triageExecutor, managementExecutor,
                condition: decision => decision == RoutedAgent.Management)
            .AddEdge<RoutedAgent>(triageExecutor, generalExecutor,
                condition: decision => decision == RoutedAgent.General)
            .WithOutputFrom(bookingExecutor, managementExecutor, generalExecutor)
            .Build();
    }
}
