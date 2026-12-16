namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Category or skill taxonomy entry managed by an administrator.
/// <para>VI: Mục danh mục hoặc kỹ năng do quản trị viên quản lý.</para>
/// </summary>
public sealed record AdminCategoryResult(Guid Id, string Name, string Description, string Status);
