#pragma warning disable MEAI001 // IDecisionClient esta en fase experimental.

using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Core.Agents.Chat.Orchestration.Executors;

/// <summary>
/// Executor que decide a que agente enviar la peticion
/// </summary>
internal sealed partial class TriageExecutor(IDecisionClient decisionClient) : Executor("TriageExecutor")
{
    private readonly IDecisionClient _decisionClient = decisionClient;

    [MessageHandler]
    private async ValueTask<RoutedAgent> HandleAsync(List<ChatMessage> messages, IWorkflowContext context, CancellationToken cancellationToken = default)
    {
        await context.QueueStateUpdateAsync("messages", messages, scopeName: "chat",  cancellationToken);

        List<DecisionQuestion> questions =
       [
           new ChoiceDecisionQuestion("agent",
            [
                new("booking", "Buscar cruceros disponibles y crear nuevas reservas"),
                new("management", "Gestionar reservas existentes"),
                new("general", "Todo lo que no tenga que ver con nuevas reservas ni gestionar existentes.")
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
