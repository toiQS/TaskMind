using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyProjectMember(
    string Name,
    string Role)
{
    public bool IsProjectLead => Role.ToUpperInvariant() is
        "OWNER" or "PROJECT MANAGER" or "PROJECT LEAD" or "TEAM LEAD" or
        "QUẢN LÝ DỰ ÁN" or "TRƯỞNG DỰ ÁN" or "TRƯỞNG NHÓM";
}

