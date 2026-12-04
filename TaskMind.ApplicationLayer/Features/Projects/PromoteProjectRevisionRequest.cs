namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record PromoteProjectRevisionRequest(Guid RevisionId, string Environment);
