namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Project workspace registration and source environment details.
/// <para>VI: Thông tin đăng ký workspace dự án và môi trường mã nguồn.</para>
/// </summary>
public sealed record ProjectWorkspaceRequest(string Name, string Environment, string StorageReference);
