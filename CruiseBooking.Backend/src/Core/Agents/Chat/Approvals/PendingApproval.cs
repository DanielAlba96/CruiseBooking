using Core.Agents.Chat.Orchestration;
using Core.Agents.Models;
using Microsoft.Extensions.AI;
using System.Text.Json;

namespace Core.Agents.Chat.Approvals;

internal sealed record PendingApproval(
    string CallId,
    int UserId,
    RoutedAgent Agent,
    JsonElement Session,
    ApprovalSummary Summary,
    ToolApprovalRequestContent Request);

internal sealed record ApprovalResume(PendingApproval Pending, bool Approved);
