namespace TaskMind.ApplicationLayer.Models.Common;

/// <summary>
///     Result of a resource create, update or delete operation.
/// <para>VI: Kết quả một thao tác tạo/cập nhật/xóa tài nguyên.</para>
/// </summary>
public sealed record OperationResult(Guid? Id, string Status, string Message);
