using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Api
/// <summary>
///     API response envelope; scaffold endpoints return an unimplemented status until business
///     handlers are added.
/// <para>VI: Envelop bọc kết quả API; scaffold trả trạng thái chưa triển khai cho đến khi có
///     handler nghiệp vụ.</para>
/// </summary>
public sealed record ApiResult<T>(bool Succeeded, string Code, string Message, T? Data)
{
    public static ApiResult<T> FromServiceResult(ServiceResult<T> result) =>
        new(result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message, result.Data);

    /// <summary>
    ///     Creates an explicit response for a contracted endpoint whose business handler is not
    ///     implemented.
    /// <para>VI: Tạo phản hồi rõ ràng cho endpoint đã có hợp đồng nhưng chưa có xử lý nghiệp
    ///     vụ.</para>
    /// </summary>
    public static ApiResult<T> NotImplemented(string operation) =>
        new(false, "not_implemented", $"Handler for '{operation}' has not been implemented.", default);
}

public sealed record ApiResult(bool Succeeded, string Code, string Message)
{
    public static ApiResult FromServiceResult(ServiceResult result) =>
        new(result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message);
    /// <summary>
    ///     Creates an explicit response for a contracted endpoint whose business handler is not
    ///     implemented.
    /// <para>VI: Tạo phản hồi rõ ràng cho endpoint đã có hợp đồng nhưng chưa có xử lý nghiệp
    ///     vụ.</para>
    /// </summary>
    public static ApiResult NotImplemented(string operation) =>
        new(false, "not_implemented", $"Handler for '{operation}' has not been implemented.");
}
#endregion

#region Operation
/// <summary>
///     Result of a resource create, update or delete operation.
/// <para>VI: Kết quả một thao tác tạo/cập nhật/xóa tài nguyên.</para>
/// </summary>
public sealed record OperationResult(Guid? Id, string Status, string Message);
#endregion

#region Page
/// <summary>
///     Shared paginated result for app lists.
/// <para>VI: Kết quả phân trang dùng chung cho danh sách trong app.</para>
/// </summary>
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
#endregion
