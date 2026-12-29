using Core.Agents.Models;
using Microsoft.Agents.AI.Workflows;

namespace Core.Agents.Chat.Approvals;

internal class ApprovalEvent : WorkflowEvent
{
    public required PendingApproval Approval { get; set; }
}
