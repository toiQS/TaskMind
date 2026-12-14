using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Commons;

/// <summary>Thông tin tài khoản và các vai trò được phép chọn sau khi đăng nhập.</summary>
public sealed record LoginSelection(Guid UserId, IReadOnlyCollection<AccountRole> Roles);

/// <summary>Tạo và xác thực token tạm dùng để chọn vai trò đăng nhập.</summary>
public interface ILoginSelectionTokenService
{
    /// <summary>Tạo token lựa chọn vai trò cho tài khoản và danh sách vai trò được phép.</summary>
    string Create(Guid userId, IReadOnlyCollection<AccountRole> roles);

    /// <summary>Xác thực token và trả về thông tin lựa chọn nếu token còn hợp lệ.</summary>
    bool TryValidate(string token, out LoginSelection selection);
}
