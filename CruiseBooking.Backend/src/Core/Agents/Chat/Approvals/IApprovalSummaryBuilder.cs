using Core.Agents.Models;

namespace Core.Agents.Chat.Approvals;

internal interface IApprovalSummaryBuilder
{
    Task<ApprovalSummary> GetSummaryAsync(Guid sessionId, IDictionary<string, object?>? arguments, CancellationToken cancellationToken = default);
}
