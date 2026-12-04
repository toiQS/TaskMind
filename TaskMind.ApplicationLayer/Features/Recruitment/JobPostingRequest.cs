namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record JobPostingRequest(string Title, IReadOnlyCollection<Guid>? RequiredSkillIds);
