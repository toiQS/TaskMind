namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Fields used to create or update an administrative category.
/// <para>VI: Tạo hoặc cập nhật danh mục quản trị.</para>
/// </summary>
public sealed record AdminCategoryRequest(string Name, string Description);
