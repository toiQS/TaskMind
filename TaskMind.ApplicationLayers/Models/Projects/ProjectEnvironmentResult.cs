namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Source environment metadata returned to project contributors.
/// <para>VI: Thông tin môi trường mã nguồn trả về cho cộng tác viên dự án.</para>
/// </summary>
public sealed record ProjectEnvironmentResult(Guid Id, string Name, string RepositoryPath, string Branch, string Status);
