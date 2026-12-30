namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     External-storage upload reference used to import students, subjects or other school data.
/// <para>VI: Thông tin nhập danh sách học viên/môn học từ tệp.</para>
/// </summary>
public sealed record ImportRequest(string FileName, string ContentType, string StorageReference);
