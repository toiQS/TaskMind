using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Models.Common;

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