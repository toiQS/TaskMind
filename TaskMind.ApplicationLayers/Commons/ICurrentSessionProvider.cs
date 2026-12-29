namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Cung cấp danh tính người dùng gắn với yêu cầu hiện tại.</summary>
public interface ICurrentSessionProvider
{
    /// <summary>Lấy ID người dùng hiện tại, hoặc <see langword="null"/> nếu chưa xác thực.</summary>
    Guid? GetUserId();

    /// <summary>Không gian làm việc đang chọn, hoặc <see langword="null"/> nếu chưa xác thực.</summary>
    LoginWorkspace? GetWorkspace();
}
