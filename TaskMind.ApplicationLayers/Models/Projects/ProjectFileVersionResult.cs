namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     A saved version of a project file or source artifact.
/// <para>VI: Phiên bản tệp hoặc mã nguồn được lưu trong workspace dự án.</para>
/// </summary>
public sealed record ProjectFileVersionResult(Guid Id, string Path, string Version, string? Author, DateTimeOffset CreatedAt);
