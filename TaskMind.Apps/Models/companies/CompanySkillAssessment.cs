using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanySkillAssessment(
    string Id,
    string ProjectId,
    string ProjectName,
    string StaffName,
    string Skill,
    int PreviousLevel,
    int NewLevel,
    string Reason,
    string ResponsiblePerson,
    string RecordedAt)
{
    public string ChangeLabel => NewLevel > PreviousLevel ? "Nâng cấp" : "Hạ cấp";
    public string LevelChangeLabel => $"Cấp {PreviousLevel} → Cấp {NewLevel}";
}

