namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields required to redact a project revision.</summary>
public sealed record RedactProjectRevisionRequest(string Reason);
