namespace TaskMind.ApplicationLayer.Models.Recruitment;

/// <summary>
///     An open job posting or a posting managed by a company.
/// <para>VI: Tin tuyển dụng đang mở hoặc do công ty quản lý.</para>
/// </summary>
public sealed record JobResult(Guid Id, string Title, string CompanyName, string Location, string EmploymentType, string Status);
