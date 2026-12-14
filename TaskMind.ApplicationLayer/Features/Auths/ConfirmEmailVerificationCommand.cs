using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Request to confirm an account email address using its token.</summary>
public sealed record ConfirmEmailVerificationCommand(string Email, string Token) : IRequest<ServiceResult>;

/// <summary>Handles the workflow to confirm an account email address using its token.</summary>
public sealed class ConfirmEmailVerificationHandler :
    IRequestHandler<ConfirmEmailVerificationCommand, ServiceResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IAuthenticationTokenService _tokenService;

    public ConfirmEmailVerificationHandler(
        IApplicationDbContext dbContext,
        IAuthenticationTokenService tokenService)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
    }

    /// <summary>Processes the request to confirm an account email address using its token.</summary>
    public async Task<ServiceResult> Handle(
        ConfirmEmailVerificationCommand command,
        CancellationToken cancellationToken)
    {
        if (!AuthRules.IsValidEmail(command.Email) ||
            string.IsNullOrWhiteSpace(command.Token) ||
            command.Token.Length > 256)
            return ServiceResult.Failure("Mã xác minh không hợp lệ hoặc đã hết hạn.");

        var email = command.Email.Trim().ToUpperInvariant();
        var tokenHash = _tokenService.HashToken(command.Token);
        var account = await _dbContext.Users.SingleOrDefaultAsync(
            user => user.Profile.Email.ToUpper() == email &&
                    user.Security.EmailVerificationTokenHash == tokenHash,
            cancellationToken);
        if (account is null)
            return ServiceResult.Unauthorized("Mã xác minh không hợp lệ hoặc đã hết hạn.");

        var consumeResult = account.Security.ConsumeEmailVerificationToken(tokenHash, DateTime.UtcNow);
        if (!consumeResult.IsSuccess)
            return ServiceResult.Unauthorized("Mã xác minh không hợp lệ hoặc đã hết hạn.");
        var verifyResult = account.Verify();
        if (!verifyResult.IsSuccess)
            return ServiceResult.Failure(verifyResult.Message);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Unauthorized("Mã xác minh đã được sử dụng.");
        }

        return ServiceResult.Success("Xác minh email thành công.");
    }
}
