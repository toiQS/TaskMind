namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectEnvironmentDto(string Environment, Guid? CurrentRevisionId);
