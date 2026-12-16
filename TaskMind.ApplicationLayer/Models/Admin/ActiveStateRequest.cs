namespace TaskMind.ApplicationLayer.Models.Admin;

/// <summary>
///     Enables or disables a managed catalog entry.
/// <para>VI: Bật hoặc tắt một mục trong danh mục được quản lý.</para>
/// </summary>
public sealed record ActiveStateRequest(bool IsActive);
