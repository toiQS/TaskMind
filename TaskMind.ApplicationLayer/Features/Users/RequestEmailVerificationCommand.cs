using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths;

namespace TaskMind.ApplicationLayer.Features.Users;

/// <summary>Request to request email verification for an account.</summary>
public sealed record RequestEmailVerificationCommand(string Email) : IRequest<ServiceResult>;

/// <summary>Handles the workflow to request email verification for an account.</summary>
public sealed class RequestEmailVerificationHandler : IRequestHandler<RequestEmailVerificationCommand, ServiceResult>
{
    private const string GenericResponse =
        "Nếu tài khoản cần xác minh tồn tại, email hướng dẫn sẽ được gửi tới địa chỉ đã đăng ký.";
    private readonly IApplicationDbContext _dbContext;
    private readonly IAuthenticationTokenService _tokenService;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<RequestEmailVerificationHandler> _logger;

    public RequestEmailVerificationHandler(
        IApplicationDbContext dbContext,
        IAuthenticationTokenService tokenService,
        IEmailSender emailSender,
        ILogger<RequestEmailVerificationHandler> logger)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _emailSender = emailSender;
        _logger = logger;
    }

    /// <summary>Processes the request to request email verification for an account.</summary>
    public async Task<ServiceResult> Handle(
        RequestEmailVerificationCommand command,
        CancellationToken cancellationToken)
    {
        if (!AuthRules.IsValidEmail(command.Email))
            return ServiceResult.Failure("Email không hợp lệ.");

        var email = command.Email.Trim().ToUpperInvariant();
        var account = await _dbContext.Users.SingleOrDefaultAsync(
            user => user.Profile.Email.ToUpper() == email,
            cancellationToken);
        if (account is null || account.IsVerified)
            return ServiceResult.Success(GenericResponse);

        var rawToken = _tokenService.CreateOpaqueToken();
        var issueResult = account.Security.IssueEmailVerificationToken(
            _tokenService.HashToken(rawToken),
            DateTime.UtcNow.AddHours(24));
        if (!issueResult.IsSuccess)
            return ServiceResult.Error("Không thể tạo mã xác minh email.");
        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var sent = await _emailSender.SendAsync(
            account.Profile.Email,
            "Xác minh tài khoản TaskMind",
            $"<p>Mã xác minh của bạn: <strong>{System.Net.WebUtility.HtmlEncode(rawToken)}</strong></p><p>Mã có hiệu lực trong 24 giờ.</p>",
            cancellationToken);
        if (!sent)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError("Không gửi được email xác minh cho tài khoản {AccountId}", account.Id);
        }
        else
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return ServiceResult.Success(GenericResponse);
    }
}
