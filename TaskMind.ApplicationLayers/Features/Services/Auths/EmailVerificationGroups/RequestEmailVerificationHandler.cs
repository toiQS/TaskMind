using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

public sealed class RequestEmailVerificationHandler(
    IApplicationDbContext db, IAuthenticationTokenService tokens, IEmailSender emails,
    ILogger<RequestEmailVerificationHandler> logger)
    : IRequestHandler<RequestEmailVerificationCommand, ServiceResult>
{
    // Luôn trả cùng một câu để không lộ email nào đã đăng ký.
    private const string Sent = "Nếu email hợp lệ và chưa xác minh, mã xác minh sẽ được gửi.";

    public async Task<ServiceResult> Handle(RequestEmailVerificationCommand command, CancellationToken ct)
    {
        var email = AuthRules.NormalizeEmail(command.Email);
        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Profile.Email.ToLower() == email, ct);
        if (account is null || account.IsVerified || account.Status != EntityStatus.Pending)
            return ServiceResult.Success(Sent);

        var token = tokens.CreateOpaqueToken();
        var issued = account.Security.IssueEmailVerificationToken(
            tokens.HashToken(token), DateTime.UtcNow.AddHours(24));
        if (!issued.IsSuccess) return issued;
        await db.SaveChangesAsync(ct);

        var body = EmailTemplate.Build(new EmailContent
        {
            Title = "Xác minh tài khoản TaskMind",
            BodyHtml = $"<p>Mã xác minh của bạn:</p><p style=\"word-break:break-all\"><strong>{WebUtility.HtmlEncode(token)}</strong></p>",
            Note = "Mã có hiệu lực trong 24 giờ."
        });
        if (!await emails.SendAsync(account.Profile.Email, "Xác minh tài khoản TaskMind", body, ct))
            logger.LogError("Không gửi được email xác minh cho {AccountId}.", account.Id);
        return ServiceResult.Success(Sent);
    }
}
