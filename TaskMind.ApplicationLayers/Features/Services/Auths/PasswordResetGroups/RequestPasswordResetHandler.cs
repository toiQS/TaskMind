using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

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
