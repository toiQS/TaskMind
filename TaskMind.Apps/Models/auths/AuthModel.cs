namespace TaskMind.Apps.Models.Auths;

public sealed class AuthModel
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string CitizenId { get; set; } = string.Empty;
    public string EmailVerificationToken { get; set; } = string.Empty;
    public string PasswordResetToken { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public bool RememberMe { get; set; } = false;
}
