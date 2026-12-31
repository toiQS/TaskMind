using System.Net.Mail;
using System.Text;
using TaskMind.ApplicationLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

/// <summary>Quy tắc dùng chung cho đăng ký và đăng nhập.</summary>
internal static class AuthRules
{
    public static string NormalizeEmail(string? email) => email?.Trim().ToLowerInvariant() ?? string.Empty;

    public static bool IsValidEmail(string email) =>
        email.Length is > 0 and <= 254 &&
        MailAddress.TryCreate(email, out var address) && address.Address == email;

    // BCrypt chỉ dùng 72 byte đầu của mật khẩu.
    public static bool IsValidPassword(string? password) =>
        !string.IsNullOrWhiteSpace(password) && password.Length >= 8 &&
        Encoding.UTF8.GetByteCount(password) <= 72;

    public static bool PasswordMatches(string password, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch (BCrypt.Net.SaltParseException) { return false; }
    }
}

/// <summary>Chuỗi đại diện không gian làm việc: "Personal", "Admin", "Company:{id}", "School:{id}".</summary>
internal static class WorkspaceKey
{
    public static string Format(LoginWorkspace workspace) =>
        workspace.OrganizationId is { } id ? $"{workspace.Kind}:{id}" : workspace.Kind.ToString();

    public static LoginWorkspace? Find(string? key, IEnumerable<LoginWorkspace> workspaces) =>
        workspaces.FirstOrDefault(w => string.Equals(Format(w), key?.Trim(), StringComparison.OrdinalIgnoreCase));
}
