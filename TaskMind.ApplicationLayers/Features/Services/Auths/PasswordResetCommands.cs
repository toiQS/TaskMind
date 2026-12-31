using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Auths;

public sealed record RequestPasswordResetCommand(string Email) : IRequest<ServiceResult>;
public sealed record ConfirmPasswordResetCommand(string Email, string Token, string NewPassword)
    : IRequest<ServiceResult>;

public sealed class RequestPasswordResetHandler(
    IApplicationDbContext db, IAuthenticationTokenService tokens, IEmailSender emails,
    ILogger<RequestPasswordResetHandler> logger)
    : IRequestHandler<RequestPasswordResetCommand, ServiceResult>
{
    private const string Sent = "Nếu email hợp lệ, mã đặt lại mật khẩu sẽ được gửi.";

    public async Task<ServiceResult> Handle(RequestPasswordResetCommand command, CancellationToken ct)
    {
        var email = AuthRules.NormalizeEmail(command.Email);
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Profile.Email.ToLower() == email, ct);
        if (account is null || account.Status != EntityStatus.Active)
            return ServiceResult.Success(Sent);

        var token = tokens.CreateOpaqueToken();
        var issued = account.Security.IssuePasswordResetToken(
            tokens.HashToken(token), DateTime.UtcNow.AddMinutes(30));
        if (!issued.IsSuccess) return issued;
        await db.SaveChangesAsync(ct);

        var body = EmailTemplate.Build(new EmailContent
        {
            Title = "Đặt lại mật khẩu TaskMind",
            BodyHtml = $"<p>Mã đặt lại mật khẩu:</p><p style=\"word-break:break-all\"><strong>{WebUtility.HtmlEncode(token)}</strong></p>",
            Note = "Mã có hiệu lực trong 30 phút. Bỏ qua email này nếu bạn không yêu cầu."
        });
        if (!await emails.SendAsync(account.Profile.Email, "Đặt lại mật khẩu TaskMind", body, ct))
            logger.LogError("Không gửi được email đặt lại mật khẩu cho {AccountId}.", account.Id);
        return ServiceResult.Success(Sent);
    }
}

public sealed class ConfirmPasswordResetHandler(IApplicationDbContext db, IAuthenticationTokenService tokens)
    : IRequestHandler<ConfirmPasswordResetCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(ConfirmPasswordResetCommand command, CancellationToken ct)
    {
        const string invalid = "Mã đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
        if (!AuthRules.IsValidPassword(command.NewPassword))
            return ServiceResult.Failure("Mật khẩu phải có ít nhất 8 ký tự và tối đa 72 byte UTF-8.");

        var email = AuthRules.NormalizeEmail(command.Email);
        var token = command.Token?.Trim();
        if (string.IsNullOrEmpty(token)) return ServiceResult.Failure(invalid);

        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Profile.Email.ToLower() == email, ct);
        if (account is null) return ServiceResult.Failure(invalid);

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.NewPassword, workFactor: 12);
        if (!account.ResetPassword(tokens.HashToken(token), passwordHash).IsSuccess)
            return ServiceResult.Failure(invalid);

        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đặt lại mật khẩu thành công.");
    }
}
