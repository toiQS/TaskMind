using Microsoft.AspNetCore.Http;

namespace TaskMind.ApplicationLayer.Commons
{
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
        public static ApiResponse FromServiceResult(ServiceResult result)
        {
            return new ApiResponse
            {
                StatusCode = MapStatusCode(result.Status),
                Status = result.Status.ToString(),
                Message = result.Message,
                Data = null
            };
        }

        /// <summary>Chuyển kết quả có payload thành phản hồi API.</summary>
        public static ApiResponse FromServiceResult<T>(ServiceResult<T> result)
        {
            return new ApiResponse
            {
                StatusCode = MapStatusCode(result.Status),
                Status = result.Status.ToString(),
                Message = result.Message,
                Data = result.Data
            };
        }

        private static int MapStatusCode(ResultStatus status)
        {
            return status switch
            {
                ResultStatus.Success => StatusCodes.Status200OK,
                ResultStatus.NotFound => StatusCodes.Status404NotFound,
                ResultStatus.Failed => StatusCodes.Status400BadRequest,
                ResultStatus.Error => StatusCodes.Status500InternalServerError,
                ResultStatus.Unauthorized => StatusCodes.Status401Unauthorized,
                ResultStatus.Forbidden => StatusCodes.Status403Forbidden,
                ResultStatus.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status204NoContent
            };
        }
    }
}