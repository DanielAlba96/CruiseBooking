#pragma warning disable MEAI001 // IDecisionClient esta en fase experimental.

using Core.Application.Abstractions;
using Microsoft.Extensions.AI;
using Shared.Domain.Enums;

namespace Core.Agents.Decision;

internal class TicketCategoryClassifier(IDecisionClient decisionClient) : ITicketCategoryClassifier
{
    public async Task<TicketCategory> ClassifyAsync(string title, string description)
    {
        List<DecisionQuestion> questions =
        [
            new ChoiceDecisionQuestion("category",
            [
                new("billing", "Payment, invoice, or charge concerns."),
                new("technical", "Product defects, errors, or outages."),
                new("account", "Sign-in, profile, or account access."),
                new("general", "General inquiries, feedback, or other topics not related to billing, technical, or account issues.")
            ], "Classify the customer's main concern.")
        ];

        DecisionResponse response = await decisionClient.GetDecisionAsync(new { title, description }, questions);

        string? category = response.GetAnswer("category") is ChoiceDecisionAnswer choice
            ? choice.SelectedCandidateId
            : null;

        return Enum.Parse<TicketCategory>(category ?? "general", ignoreCase: true);
    }
}
