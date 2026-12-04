namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectMemberRequest(Guid AccountId, string Role);
