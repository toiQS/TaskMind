using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Request to set a new password using a reset token.</summary>
public sealed record ConfirmPasswordResetCommand(
    string Email,
    string Token,
    string NewPassword) : IRequest<ServiceResult>;

/// <summary>Handles the workflow to set a new password using a reset token.</summary>
public sealed class ConfirmPasswordResetHandler : IRequestHandler<ConfirmPasswordResetCommand, ServiceResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IAuthenticationTokenService _tokenService;

    public ConfirmPasswordResetHandler(
        IApplicationDbContext dbContext,
        IAuthenticationTokenService tokenService)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
    }

    /// <summary>Processes the request to set a new password using a reset token.</summary>
    public async Task<ServiceResult> Handle(
        ConfirmPasswordResetCommand command,
        CancellationToken cancellationToken)
    {
        if (!AuthRules.IsValidEmail(command.Email) ||
            string.IsNullOrWhiteSpace(command.Token) ||
            command.Token.Length > 256)
            return ServiceResult.Failure("Yêu cầu đặt lại mật khẩu không hợp lệ.");
        if (!AuthRules.IsValidPassword(command.NewPassword))
            return ServiceResult.Failure("Mật khẩu phải có ít nhất 8 ký tự và tối đa 72 byte UTF-8.");

        var tokenHash = _tokenService.HashToken(command.Token);
        var candidates = await AccountEmailQueries.FindByEmailAsync(
            _dbContext, command.Email, cancellationToken);
        var account = candidates.SingleOrDefault(
            candidate => candidate.Security.PasswordResetTokenHash == tokenHash);
        if (account is null || !account.IsVerified)
            return ServiceResult.Unauthorized("Mã đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");

        var consumeResult = account.Security.ConsumePasswordResetToken(tokenHash, DateTime.UtcNow);
        if (!consumeResult.IsSuccess)
            return ServiceResult.Unauthorized("Mã đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.NewPassword, workFactor: 12);
        var updateResult = account.Security.UpdatePassword(passwordHash);
        if (!updateResult.IsSuccess)
            return ServiceResult.Failure(updateResult.Message);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Unauthorized("Mã đặt lại mật khẩu đã được sử dụng.");
        }

        return ServiceResult.Success("Đặt lại mật khẩu thành công. Hãy đăng nhập lại.");
    }
}
