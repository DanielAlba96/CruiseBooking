#pragma warning disable MEAI001 // IDecisionClient esta en fase experimental.

using Core.Agents.Chat.Approvals;
using Core.Agents.Chat.Orchestration.Executors;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Core.Agents.Chat.Orchestration;

internal class WorkflowFactory(IAgentFactory agentFactory, IDecisionClient decisionClient, IServiceProvider serviceProvider) : IWorkflowFactory
{
    private readonly IAgentFactory _agentFactory = agentFactory;
    private readonly IDecisionClient _decisionClient = decisionClient;
    private readonly IServiceProvider _serviceProvider = serviceProvider;

    public Workflow CreateChatWorkflow(WorkflowSession session, ApprovalResume? approvalResume)
    {
        var triageExecutor = new TriageExecutor(_decisionClient, approvalResume);

        var agents = _agentFactory.CreateChatAgents(session.SessionId);
        var bookingExecutor =  new  AgentExecutor("booking", agents.Booking, session, approvalResume, _serviceProvider);
        var managementExecutor = new AgentExecutor("management", agents.Management, session, approvalResume, _serviceProvider);
        var generalExecutor = new AgentExecutor("general", agents.General, session, approvalResume, _serviceProvider);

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
