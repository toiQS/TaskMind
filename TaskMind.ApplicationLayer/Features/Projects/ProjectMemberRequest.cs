namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the account and role for project membership changes.</summary>
public sealed record ProjectMemberRequest(Guid AccountId, string Role);
