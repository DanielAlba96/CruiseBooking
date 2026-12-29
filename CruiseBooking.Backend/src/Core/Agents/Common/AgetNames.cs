﻿namespace Core.Agents.Common;

/// <summary>
/// Identifiers of the chat agents. These values are used as the <c>Id</c> and <c>Name</c> of each agent.
/// <see cref="Triage"/> identifies the general agent; routing is done by <c>TriageExecutor</c>, which is not an agent.
/// </summary>
internal static class AgentNames
{
    public const string Triage = "triage_agent";
    public const string Booking = "booking_agent";
    public const string Management = "management_agent";
}
