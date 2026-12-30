namespace TaskMind.ApplicationLayer.Models.Education;

public sealed record SchoolDepartmentResult(Guid Id, Guid SchoolId, string Name, string Description, string Status);
