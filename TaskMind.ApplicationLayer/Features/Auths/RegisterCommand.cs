using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Request to register a user account.</summary>
public sealed record RegisterCommand(
    string Email,
    string Password,
    string CitizenId,
    string? DisplayName = null,
    string AccountType = "User") : IRequest<ServiceResult<RegisteredAccountDto>>;

/// <summary>Handles the workflow to register a user account.</summary>
public sealed class RegisterHandler : IRequestHandler<RegisterCommand, ServiceResult<RegisteredAccountDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IAuthenticationTokenService _tokenService;
    private readonly IEmailSender _emailSender;

    public RegisterHandler(
        IApplicationDbContext dbContext,
        IAuthenticationTokenService tokenService,
        IEmailSender emailSender)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _emailSender = emailSender;
    }

    /// <summary>Processes the request to register a user account.</summary>
    public async Task<ServiceResult<RegisteredAccountDto>> Handle(
        RegisterCommand command,
        CancellationToken cancellationToken)
    {
        var email = command.Email?.Trim().ToLowerInvariant();
        var citizenId = command.CitizenId?.Trim();
        if (!AuthRules.IsValidEmail(email))
            return ServiceResult<RegisteredAccountDto>.Failure("Email không hợp lệ.");
        if (!AuthRules.IsValidPassword(command.Password))
            return ServiceResult<RegisteredAccountDto>.Failure("Mật khẩu phải có ít nhất 8 ký tự và tối đa 72 byte UTF-8.");
        if (citizenId is null || !Profile.IsValidCitizenId(citizenId))
            return ServiceResult<RegisteredAccountDto>.Failure(
                "Mã số định danh phải gồm đúng 12 chữ số ASCII. Định dạng này chưa xác minh danh tính.");
        if (!string.Equals(command.AccountType, "User", StringComparison.OrdinalIgnoreCase))
            return ServiceResult<RegisteredAccountDto>.Failure("Chỉ hỗ trợ đăng ký tài khoản cá nhân.");
        if (string.IsNullOrWhiteSpace(command.DisplayName))
            return ServiceResult<RegisteredAccountDto>.Failure("Tên hiển thị không được để trống.");

        var emailExists = await _dbContext.Users
            .AnyAsync(user => user.Profile.Email.ToUpper() == email!.ToUpper(), cancellationToken);
        if (emailExists)
            return ServiceResult<RegisteredAccountDto>.Failure("Email đã được sử dụng.");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.Password, workFactor: 12);
        var createResult = User.CreateUser(citizenId, email!, passwordHash);
        if (!createResult.IsSuccess || createResult.Data is null)
            return ServiceResult<RegisteredAccountDto>.Failure(createResult.Message);

        var user = createResult.Data;
        var nicknameResult = user.Profile.ChangeNickName(command.DisplayName.Trim());
        if (!nicknameResult.IsSuccess)
            return ServiceResult<RegisteredAccountDto>.Failure(nicknameResult.Message);
        var welcomeNotificationResult = Notification.Create(
            user.Id,
            "Chào mừng đến với TaskMind",
            "Tài khoản đã được tạo. Vui lòng xác minh email để bắt đầu sử dụng TaskMind.",
            NotificationType.System);
        if (!welcomeNotificationResult.IsSuccess || welcomeNotificationResult.Data is null)
            return ServiceResult<RegisteredAccountDto>.Error(welcomeNotificationResult.Message);

        var rawToken = _tokenService.CreateOpaqueToken();
        var tokenResult = user.Security.IssueEmailVerificationToken(
            _tokenService.HashToken(rawToken),
            DateTime.UtcNow.AddHours(24));
        if (!tokenResult.IsSuccess)
            return ServiceResult<RegisteredAccountDto>.Error("Không thể tạo mã xác minh email.");

        _dbContext.Users.Add(user);
        _dbContext.Notifications.Add(welcomeNotificationResult.Data);
        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "IX_Accounts_User_Email"
            })
        {
            await transaction.RollbackAsync(cancellationToken);
            return ServiceResult<RegisteredAccountDto>.Failure("Email đã được sử dụng.");
        }

        var sent = await _emailSender.SendAsync(
            email!,
            "Xác minh tài khoản TaskMind",
            $"<p>Mã xác minh của bạn: <strong>{System.Net.WebUtility.HtmlEncode(rawToken)}</strong></p><p>Mã có hiệu lực trong 24 giờ.</p>",
            cancellationToken);
        if (!sent)
        {
            await transaction.RollbackAsync(cancellationToken);
            return ServiceResult<RegisteredAccountDto>.Error("Không gửi được email xác minh. Vui lòng yêu cầu gửi lại.");
        }

        await transaction.CommitAsync(cancellationToken);
        return ServiceResult<RegisteredAccountDto>.Success(new RegisteredAccountDto
        {
            AccountId = user.Id,
            Email = user.Profile.Email,
            IsVerified = user.IsVerified
        }, "Đăng ký thành công. Vui lòng kiểm tra email để xác minh tài khoản.");
    }
}
