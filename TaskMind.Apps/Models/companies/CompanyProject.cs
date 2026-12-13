using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyProject(
    Guid Id,
    string Title,
    string Description,
    string Category,
    CompanyProjectStatus Status,
    string CreatedAt,
    string LastUpdated,
    IReadOnlyList<CompanyProjectMember> Members)
{
    public string? SourceStoragePath { get; init; }
    public string? SourceStorageType { get; init; }

    public string StatusLabel => Status switch
    {
        CompanyProjectStatus.InProgress => "Đang thực hiện",
        CompanyProjectStatus.Paused => "Tạm dừng",
        CompanyProjectStatus.Completed => "Đã hoàn thành",
        CompanyProjectStatus.Cancelled => "Đã hủy",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái dự án không được hỗ trợ.")
    };
}

