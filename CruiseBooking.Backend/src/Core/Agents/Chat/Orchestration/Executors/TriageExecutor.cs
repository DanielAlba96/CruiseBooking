#pragma warning disable MEAI001 // IDecisionClient esta en fase experimental.

using Core.Agents.Chat.Approvals;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Core.Agents.Chat.Orchestration.Executors;

/// <summary>
/// Executor que decide a que agente enviar la peticion
/// </summary>
internal sealed partial class TriageExecutor(IDecisionClient decisionClient, ApprovalResume? approvalResume) : Executor("TriageExecutor")
{
    private readonly IDecisionClient _decisionClient = decisionClient;

    [MessageHandler]
    private async ValueTask<RoutedAgent> HandleAsync(List<ChatMessage> messages, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        await context.QueueStateUpdateAsync("messages", messages, scopeName: "chat",  cancellationToken);

        if (approvalResume is not null)
        {
            return approvalResume.Pending.Agent;
        }

        List<DecisionQuestion> questions =
       [
           new ChoiceDecisionQuestion("agent",
            [
                new("booking", "Buscar cruceros disponibles, realizar nuevas reservas y confirmarlas."),
                new("management", "Visualizar, pagar o cancelar reservas existentes que ya han sido confirmadas."),
                new("general", "Saludos, preguntas sobre qué puede hacer el asistente y temas ajenos a reservas de cruceros")
            ], "Determina el agente adecuado para la consulta")
       ];

        List<ChatMessage> recent =
        [
            .. messages
                .Where(m => (m.Role == ChatRole.User || m.Role == ChatRole.Assistant)
                            && !string.IsNullOrWhiteSpace(m.Text))
                .TakeLast(6)
                .Select(m => new ChatMessage(m.Role, m.Text))
        ];

        var response = await _decisionClient.GetDecisionAsync(recent, questions);

        string? agent = response.GetAnswer("agent") is ChoiceDecisionAnswer choice
            ? choice.SelectedCandidateId
            : null;

        return Enum.Parse<RoutedAgent>(agent ?? "general", ignoreCase: true);
    }
}
