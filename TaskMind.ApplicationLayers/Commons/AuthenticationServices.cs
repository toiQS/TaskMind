using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace TaskMind.ApplicationLayers.Commons;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; init; } = string.Empty;
    public string Audience { get; init; } = string.Empty;
    public string SigningKey { get; init; } = string.Empty;
    public int AccessTokenMinutes { get; init; } = 15;
    public int RefreshTokenDays { get; init; } = 30;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");
        if (string.IsNullOrWhiteSpace(SigningKey) || Encoding.UTF8.GetByteCount(SigningKey) < 32)
            throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 UTF-8 bytes.");
        if (AccessTokenMinutes is < 1 or > 1440 || RefreshTokenDays is < 1 or > 365)
            throw new InvalidOperationException("JWT token lifetimes are outside the supported range.");
    }
}

public sealed class JwtAuthenticationTokenService(IOptions<JwtOptions> options)
    : IAuthenticationTokenService
{
    private readonly JwtOptions _options = options.Value;

    public AuthenticationTokenPair CreateTokenPair(Guid accountId, string email, LoginWorkspace workspace)
    {
        var now = DateTimeOffset.UtcNow;
        var accessExpiry = now.AddMinutes(_options.AccessTokenMinutes);
        var refreshExpiry = now.AddDays(_options.RefreshTokenDays);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, accountId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(ClaimTypes.Role, workspace.Kind.ToString()),
            new(WorkspaceClaimTypes.Kind, workspace.Kind.ToString())
        };
        if (workspace.OrganizationId is { } organizationId)
            claims.Add(new Claim(WorkspaceClaimTypes.OrganizationId, organizationId.ToString()));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            _options.Issuer,
            _options.Audience,
            claims,
            now.UtcDateTime,
            accessExpiry.UtcDateTime,
            credentials);

        return new AuthenticationTokenPair(
            new JwtSecurityTokenHandler().WriteToken(token),
            accessExpiry,
            CreateOpaqueToken(),
            refreshExpiry);
    }

    public string CreateOpaqueToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed class LoginSelectionTokenService : ILoginSelectionTokenService
{
    private readonly ITimeLimitedDataProtector _protector;

    public LoginSelectionTokenService(IDataProtectionProvider provider) =>
        _protector = provider.CreateProtector("TaskMind.LoginSelection.v1").ToTimeLimitedDataProtector();

    public string Create(Guid userId, IReadOnlyCollection<LoginWorkspace> workspaces)
    {
        var payload = JsonSerializer.Serialize(new LoginSelection(userId, workspaces));
        return _protector.Protect(payload, TimeSpan.FromMinutes(10));
    }

    public bool TryValidate(string token, out LoginSelection selection)
    {
        selection = new LoginSelection(Guid.Empty, Array.Empty<LoginWorkspace>());
        if (string.IsNullOrWhiteSpace(token)) return false;

        try
        {
            var payload = _protector.Unprotect(token, out _);
            var parsed = JsonSerializer.Deserialize<LoginSelection>(payload);
            if (parsed is null || parsed.UserId == Guid.Empty ||
                parsed.Workspaces is null || parsed.Workspaces.Count == 0)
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
    }
}
