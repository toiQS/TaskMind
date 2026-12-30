namespace TaskMind.ApplicationLayer.Models.Admin;

public sealed record AdminWorkflowDecisionRequest(AdminWorkflowStatus Status, string Reason);
