namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields required to review a project revision.</summary>
public sealed record ReviewProjectRevisionRequest(string Result, string? Comment);
