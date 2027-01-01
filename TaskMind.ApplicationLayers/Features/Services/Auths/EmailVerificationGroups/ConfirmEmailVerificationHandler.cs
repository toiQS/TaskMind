using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

public sealed class ConfirmEmailVerificationHandler(IApplicationDbContext db, IAuthenticationTokenService tokens)
    : IRequestHandler<ConfirmEmailVerificationCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(ConfirmEmailVerificationCommand command, CancellationToken ct)
    {
        const string invalid = "Mã xác minh email không hợp lệ hoặc đã hết hạn.";
        var email = AuthRules.NormalizeEmail(command.Email);
        var token = command.Token?.Trim();
        if (string.IsNullOrEmpty(token)) return ServiceResult.Failure(invalid);

        var account = await db.Accounts.SingleOrDefaultAsync(a => a.Profile.Email.ToLower() == email, ct);
        if (account is null || !account.VerifyEmail(tokens.HashToken(token)).IsSuccess)
            return ServiceResult.Failure(invalid);

        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Xác minh email thành công.");
    }
}
