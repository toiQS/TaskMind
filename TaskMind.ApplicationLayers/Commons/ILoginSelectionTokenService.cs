namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Thông tin tài khoản và các không gian làm việc được phép chọn sau khi đăng nhập.</summary>
public sealed record LoginSelection(Guid UserId, IReadOnlyCollection<LoginWorkspace> Workspaces);

/// <summary>Tạo và xác thực token tạm dùng để chọn không gian làm việc.</summary>
public interface ILoginSelectionTokenService
{
    /// <summary>Tạo token lựa chọn cho tài khoản và danh sách không gian được phép.</summary>
    string Create(Guid userId, IReadOnlyCollection<LoginWorkspace> workspaces);

    /// <summary>Xác thực token và trả về thông tin lựa chọn nếu token còn hợp lệ.</summary>
    bool TryValidate(string token, out LoginSelection selection);
}
