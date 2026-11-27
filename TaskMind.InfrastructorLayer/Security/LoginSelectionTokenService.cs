using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;
using System.Text.Json;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.InfrastructorLayer.Security;

public sealed class LoginSelectionTokenService : ILoginSelectionTokenService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromMinutes(3);
    private readonly ITimeLimitedDataProtector _protector;

    public LoginSelectionTokenService(IDataProtectionProvider dataProtectionProvider)
    {
        _protector = dataProtectionProvider
            .CreateProtector("TaskMind.Auth.RoleSelection.v1")
            .ToTimeLimitedDataProtector();
    }

    public string Create(Guid userId, IReadOnlyCollection<AccountRole> roles)
    {
        if (userId == Guid.Empty || roles.Count < 2 || roles.Any(role => !Enum.IsDefined(role)))
            throw new ArgumentException("Login selection data is invalid.");

        var payload = JsonSerializer.SerializeToUtf8Bytes(new LoginSelection(userId, roles));
        return Convert.ToBase64String(_protector.Protect(payload, TokenLifetime));
    }

    public bool TryValidate(string token, out LoginSelection selection)
    {
        selection = default!;
        if (string.IsNullOrWhiteSpace(token) || token.Length > 4096)
            return false;

        try
        {
            var payload = _protector.Unprotect(Convert.FromBase64String(token), out _);
            var parsed = JsonSerializer.Deserialize<LoginSelection>(payload);
            if (parsed is null || parsed.UserId == Guid.Empty || parsed.Roles.Count < 2 ||
                parsed.Roles.Any(role => !Enum.IsDefined(role)))
                return false;

            selection = parsed;
            return true;
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
