using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace TaskMind.DomainLayers.Commons
{
    /// <summary>Trạng thái tổng quát của kết quả xử lý ca sử dụng.</summary>
    public enum ResultStatus
    {
        [Description("Không xác định")]
        None,

        [Description("Thành công")]
        Success,

        [Description("Không tìm thấy")]
        NotFound,

        [Description("Thất bại")]
        Failed,

        [Description("Đã xảy ra lỗi")]
        Error,

        [Description("Chưa xác thực")]
        Unauthorized,

        [Description("Không có quyền")]
        Forbidden,

        [Description("Xung đột dữ liệu")]
        Conflict
    }

    /// <summary>Kết quả của một thao tác không trả về dữ liệu.</summary>
    public class ServiceResult
    {
        /// <summary>Cho biết thao tác hoàn tất thành công.</summary>
        public bool IsSuccess => Status == ResultStatus.Success;
        /// <summary>Cho biết thao tác bị từ chối do dữ liệu hoặc quy tắc nghiệp vụ không hợp lệ.</summary>
        public bool IsFailed => Status == ResultStatus.Failed;
        /// <summary>Cho biết đã xảy ra lỗi khi xử lý thao tác.</summary>
        public bool IsError => Status == ResultStatus.Error;
        /// <summary>Cho biết không tìm thấy tài nguyên được yêu cầu.</summary>
        public bool IsNotFound => Status == ResultStatus.NotFound;
        /// <summary>Cho biết yêu cầu chưa được xác thực.</summary>
        public bool IsUnauthorized => Status == ResultStatus.Unauthorized;
        /// <summary>Cho biết tài khoản không có quyền thực hiện thao tác.</summary>
        public bool IsForbidden => Status == ResultStatus.Forbidden;
        /// <summary>Cho biết thao tác xung đột với trạng thái hoặc dữ liệu hiện tại.</summary>
        public bool IsConflict => Status == ResultStatus.Conflict;

        /// <summary>Thông điệp mô tả kết quả xử lý.</summary>
        public string Message { get; private set; } = string.Empty;
        /// <summary>Mã trạng thái của kết quả.</summary>
        public ResultStatus Status { get; private set; }

        /// <summary>Tạo kết quả thành công.</summary>
        public static ServiceResult Success(string message = "Thành công")
        {
            return new()
            {
                Message = message,
                Status = ResultStatus.Success
            };
        }

        /// <summary>Tạo kết quả thất bại do yêu cầu hoặc quy tắc nghiệp vụ không hợp lệ.</summary>
        public static ServiceResult Failure(string message = "Thất bại")
        {
            return new()
            {
                Message = message,
                Status = ResultStatus.Failed
            };
        }

        /// <summary>Tạo kết quả lỗi trong quá trình xử lý.</summary>
        public static ServiceResult Error(string message = "Đã xảy ra lỗi")
        {
            return new()
            {
                Message = message,
                Status = ResultStatus.Error
            };
        }

        /// <summary>Tạo kết quả cho biết không tìm thấy tài nguyên.</summary>
        public static ServiceResult NotFound(string message = "Không tìm thấy")
        {
            return new()
            {
                Message = message,
                Status = ResultStatus.NotFound
            };
        }

        /// <summary>Tạo kết quả cho biết yêu cầu chưa được xác thực.</summary>
        public static ServiceResult Unauthorized(string message = "Chưa xác thực")
        {
            return new()
            {
                Message = message,
                Status = ResultStatus.Unauthorized
            };
        }

        /// <summary>Tạo kết quả cho biết người gọi không có quyền thực hiện thao tác.</summary>
        public static ServiceResult Forbidden(string message = "Không có quyền truy cập")
        {
            return new()
            {
                Message = message,
                Status = ResultStatus.Forbidden
            };
        }

        /// <summary>Tạo kết quả cho biết thao tác xung đột với trạng thái hoặc dữ liệu hiện tại.</summary>
        public static ServiceResult Conflict(string message = "Xung đột dữ liệu")
        {
            return new()
            {
                Message = message,
                Status = ResultStatus.Conflict
            };
        }
    }

    /// <summary>Kết quả xử lý ca sử dụng có thể kèm dữ liệu trả về.</summary>
    public class ServiceResult<T>
    {
        /// <summary>Cho biết thao tác hoàn tất thành công và có dữ liệu hợp lệ.</summary>
        public bool IsSuccess => Status == ResultStatus.Success;
        /// <summary>Cho biết thao tác bị từ chối do dữ liệu hoặc quy tắc nghiệp vụ không hợp lệ.</summary>
        public bool IsFailed => Status == ResultStatus.Failed;
        /// <summary>Cho biết đã xảy ra lỗi khi xử lý thao tác.</summary>
        public bool IsError => Status == ResultStatus.Error;
        /// <summary>Cho biết không tìm thấy tài nguyên hoặc tập dữ liệu rỗng.</summary>
        public bool IsNotFound => Status == ResultStatus.NotFound;
        /// <summary>Cho biết yêu cầu chưa được xác thực.</summary>
        public bool IsUnauthorized => Status == ResultStatus.Unauthorized;
        /// <summary>Cho biết tài khoản không có quyền thực hiện thao tác.</summary>
        public bool IsForbidden => Status == ResultStatus.Forbidden;
        /// <summary>Cho biết thao tác xung đột với trạng thái hoặc dữ liệu hiện tại.</summary>
        public bool IsConflict => Status == ResultStatus.Conflict;

        /// <summary>Thông điệp mô tả kết quả xử lý.</summary>
        public string Message { get; private set; } = string.Empty;
        /// <summary>Mã trạng thái của kết quả.</summary>
        public ResultStatus Status { get; private set; }
        /// <summary>Dữ liệu kết quả; không có giá trị khi thao tác thất bại hoặc không tìm thấy dữ liệu.</summary>
        public T? Data { get; private set; }

        /// <summary>Tạo kết quả thành công với dữ liệu trả về.</summary>
        public static ServiceResult<T> Success(T data, string message = "Thành công")
        {
            ArgumentNullException.ThrowIfNull(data);
            return new()
            {
                Data = data,
                Message = message,
                Status = ResultStatus.Success
            };
        }

        /// <summary>Tạo kết quả thất bại do yêu cầu hoặc quy tắc nghiệp vụ không hợp lệ.</summary>
        public static ServiceResult<T> Failure(string message = "Thất bại")
        {
            return new()
            {
                Data = default,
                Message = message,
                Status = ResultStatus.Failed
            };
        }

        /// <summary>Tạo kết quả lỗi trong quá trình xử lý.</summary>
        public static ServiceResult<T> Error(string message = "Đã xảy ra lỗi")
        {
            return new()
            {
                Data = default,
                Message = message,
                Status = ResultStatus.Error
            };
        }

        /// <summary>Tạo kết quả cho biết không tìm thấy tài nguyên.</summary>
        public static ServiceResult<T> NotFound(string message = "Không tìm thấy")
        {
            return new()
            {
                Data = default,
                Message = message,
                Status = ResultStatus.NotFound
            };
        }

        /// <summary>Tạo kết quả cho biết yêu cầu chưa được xác thực.</summary>
        public static ServiceResult<T> Unauthorized(string message = "Chưa xác thực")
        {
            return new()
            {
                Data = default,
                Message = message,
                Status = ResultStatus.Unauthorized
            };
        }

        /// <summary>Tạo kết quả cho biết người gọi không có quyền thực hiện thao tác.</summary>
        public static ServiceResult<T> Forbidden(string message = "Không có quyền truy cập")
        {
            return new()
            {
                Data = default,
                Message = message,
                Status = ResultStatus.Forbidden
            };
        }

        /// <summary>Tạo kết quả cho biết thao tác xung đột với trạng thái hoặc dữ liệu hiện tại.</summary>
        public static ServiceResult<T> Conflict(string message = "Xung đột dữ liệu")
        {
            return new()
            {
                Data = default,
                Message = message,
                Status = ResultStatus.Conflict
            };
        }
    }
}