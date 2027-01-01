using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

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
