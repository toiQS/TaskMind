namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields required to update a project.</summary>
public sealed record UpdateProjectRequest(string Title, string Description);
