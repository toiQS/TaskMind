using Microsoft.AspNetCore.Http;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Định dạng phản hồi API thống nhất cho kết quả xử lý từ Application Layer.</summary>
public class ApiResponse
{
    /// <summary>Mã trạng thái HTTP tương ứng với kết quả xử lý.</summary>
    public int StatusCode { get; set; }
    /// <summary>Tên trạng thái xử lý.</summary>
    public string Status { get; set; } = string.Empty;
    /// <summary>Thông điệp mô tả kết quả.</summary>
    public string Message { get; set; } = string.Empty;
    /// <summary>Dữ liệu trả về nếu kết quả có payload.</summary>
    public object? Data { get; set; }

    /// <summary>Chuyển kết quả không có payload thành phản hồi API.</summary>
    public static ApiResponse FromServiceResult(ServiceResult result) =>
        Create(result.Status, result.Message, null);

    /// <summary>Chuyển kết quả có payload thành phản hồi API.</summary>
    public static ApiResponse FromServiceResult<T>(ServiceResult<T> result) =>
        Create(result.Status, result.Message, result.Data);

    private static ApiResponse Create(ResultStatus status, string message, object? data) => new()
    {
        StatusCode = MapStatusCode(status),
        Status = status.ToString(),
        Message = message,
        Data = data
    };

    private static int MapStatusCode(ResultStatus status) => status switch
    {
        ResultStatus.Success => StatusCodes.Status200OK,
        ResultStatus.NotFound => StatusCodes.Status404NotFound,
        ResultStatus.Failed => StatusCodes.Status400BadRequest,
        ResultStatus.Unauthorized => StatusCodes.Status401Unauthorized,
        ResultStatus.Forbidden => StatusCodes.Status403Forbidden,
        ResultStatus.Conflict => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
}
