namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields required to promote a project revision.</summary>
public sealed record PromoteProjectRevisionRequest(Guid RevisionId, string Environment);
