using System.Collections.ObjectModel;
using System.Globalization;

namespace TaskMind.Apps.Models.Admins;

public sealed record AdminOrganizationPackageAssignment(
    Guid Id,
    string Name,
    string OrganizationType,
    Guid PackageId,
    string PackageName,
    string Status,
    string? LastActionReason = null)
{
    public string OrganizationTypeLabel => OrganizationType switch
    {
        "Company" => "Cơ sở việc làm",
        "School" => "Cơ sở giảng dạy",
        _ => OrganizationType
    };
}

