using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Commons;

/// <summary>Cặp access token và refresh token cùng thời điểm hết hạn tương ứng.</summary>
public sealed record AuthenticationTokenPair(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);

/// <summary>Tạo và xử lý token dùng cho xác thực tài khoản.</summary>
public interface IAuthenticationTokenService
{
    /// <summary>Tạo access token và refresh token cho tài khoản với vai trò đã chọn.</summary>
    AuthenticationTokenPair CreateTokenPair(Guid accountId, string email, AccountRole role);

    /// <summary>Tạo token ngẫu nhiên dạng opaque dùng cho quy trình xác thực.</summary>
    string CreateOpaqueToken();

    /// <summary>Tính giá trị băm của token để lưu trữ hoặc đối chiếu an toàn.</summary>
    string HashToken(string token);
}