namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Fields for saving a project file version, including its path and content or storage
///     reference.
/// <para>VI: Lưu phiên bản tệp dự án, gồm đường dẫn và nội dung hoặc tham chiếu lưu trữ.</para>
/// </summary>
public sealed record ProjectFileVersionRequest(
    string Path, string Version, string StorageReference, string ChangeSummary);
