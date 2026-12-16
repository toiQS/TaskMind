using MediatR;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Request to request password-reset instructions for an account.</summary>
public sealed record RequestPasswordResetCommand(
    string Email,
    AccountRole? Role = null,
    Guid? AccountId = null) : IRequest<ServiceResult>;

/// <summary>Handles the workflow to request password-reset instructions for an account.</summary>
public sealed class RequestPasswordResetHandler : IRequestHandler<RequestPasswordResetCommand, ServiceResult>
{
    private const string GenericResponse =
        "Nếu tài khoản tồn tại, hướng dẫn đặt lại mật khẩu sẽ được gửi tới email đã đăng ký.";
    private readonly IApplicationDbContext _dbContext;
    private readonly IAuthenticationTokenService _tokenService;
    private readonly IEmailSender _emailSender;
    private readonly ILogger<RequestPasswordResetHandler> _logger;

    public RequestPasswordResetHandler(
        IApplicationDbContext dbContext,
        IAuthenticationTokenService tokenService,
        IEmailSender emailSender,
        ILogger<RequestPasswordResetHandler> logger)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _emailSender = emailSender;
        _logger = logger;
    }

    /// <summary>Processes the request to request password-reset instructions for an account.</summary>
    public async Task<ServiceResult> Handle(
        RequestPasswordResetCommand command,
        CancellationToken cancellationToken)
    {
        if (!AuthRules.IsValidEmail(command.Email) ||
            command.Role.HasValue && (!Enum.IsDefined(command.Role.Value) || command.Role == AccountRole.None) ||
            command.AccountId == Guid.Empty)
            return ServiceResult.Failure("Thông tin yêu cầu đặt lại mật khẩu không hợp lệ.");

        var accounts = (await AccountEmailQueries.FindByEmailAsync(
                _dbContext, command.Email, cancellationToken))
            .Where(account =>
                (!command.Role.HasValue || account.Role == command.Role.Value) &&
                (!command.AccountId.HasValue || account.Id == command.AccountId.Value) &&
                account.IsVerified)
            .Take(2)
            .ToList();
        if (accounts.Count != 1)
            return ServiceResult.Success(GenericResponse);

        var account = accounts[0];
        var rawToken = _tokenService.CreateOpaqueToken();
        var issueResult = account.Security.IssuePasswordResetToken(
            _tokenService.HashToken(rawToken),
            DateTime.UtcNow.AddMinutes(30));
        if (!issueResult.IsSuccess)
            return ServiceResult.Error("Không thể tạo mã đặt lại mật khẩu.");
        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var sent = await _emailSender.SendAsync(
            account.Profile.Email,
            "Đặt lại mật khẩu TaskMind",
            $"<p>Mã đặt lại mật khẩu của bạn: <strong>{System.Net.WebUtility.HtmlEncode(rawToken)}</strong></p><p>Mã có hiệu lực trong 30 phút.</p>",
            cancellationToken);
        if (!sent)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError("Không gửi được email đặt lại mật khẩu cho tài khoản {AccountId}", account.Id);
        }
        else
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return ServiceResult.Success(GenericResponse);
    }
}
