namespace TaskMind.Apps.Models.auths;

public sealed class SavedSessionModel
{
    public string Email { get; set; } = string.Empty;
    // Base64 của dữ liệu đã mã hóa DPAPI (token hoặc mật khẩu)
    public string Secret { get; set; } = string.Empty;
}