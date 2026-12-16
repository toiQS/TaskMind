namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Source environment configuration used by a project's contributors.
/// <para>VI: Cấu hình môi trường mã nguồn dùng bởi các cộng tác viên dự án.</para>
/// </summary>
public sealed record ProjectEnvironmentRequest(string Name, string RepositoryPath, string Branch);
