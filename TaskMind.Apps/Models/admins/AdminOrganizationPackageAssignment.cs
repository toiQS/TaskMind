using System.Collections.ObjectModel;
using System.Globalization;

namespace TaskMind.Apps.Models.Admins;

public sealed record AdminOrganizationPackageAssignment(
    string Id,
    string Name,
    string OrganizationType,
    string PackageId,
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

