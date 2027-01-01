using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;

namespace TaskMind.ApplicationLayers.Features.Services.Auths;

/// <summary>Yêu cầu đăng ký tài khoản cá nhân.</summary>
public sealed record RegisterCommand(
    string Email,
    string Password,
    string CitizenId,
    string? DisplayName = null,
    string AccountType = "User") : IRequest<ServiceResult<RegisteredAccountDto>>;

public sealed class RegisterHandler(
    IApplicationDbContext dbContext,
    IAuthenticationTokenService tokenService,
    IEmailSender emailSender,
    ILogger<RegisterHandler> logger) : IRequestHandler<RegisterCommand, ServiceResult<RegisteredAccountDto>>
{
    private const string EmailTaken = "Email đã được sử dụng.";

    public async Task<ServiceResult<RegisteredAccountDto>> Handle(
        RegisterCommand command, CancellationToken cancellationToken)
    {
        var email = AuthRules.NormalizeEmail(command.Email);
        var citizenId = command.CitizenId?.Trim() ?? string.Empty;
        var displayName = command.DisplayName?.Trim();

        if (!AuthRules.IsValidEmail(email))
            return Fail("Email không hợp lệ.");
        if (!AuthRules.IsValidPassword(command.Password))
            return Fail("Mật khẩu phải có ít nhất 8 ký tự và tối đa 72 byte UTF-8.");
        if (!Profile.IsValidCitizenId(citizenId))
            return Fail("Số căn cước công dân phải gồm đúng 12 chữ số.");
        if (!string.Equals(command.AccountType, "User", StringComparison.OrdinalIgnoreCase))
            return Fail("Chỉ hỗ trợ đăng ký tài khoản cá nhân.");
        if (string.IsNullOrEmpty(displayName))
            return Fail("Tên hiển thị không được để trống.");

        // Email là duy nhất trên cả User và Admin.
        if (await dbContext.Accounts.AnyAsync(a => a.Profile.Email.ToLower() == email, cancellationToken))
            return Fail(EmailTaken);

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(command.Password, workFactor: 12);
        var created = User.Register(citizenId, email, passwordHash);
        if (!created.IsSuccess) return Fail(created.Message);
        var user = created.Data!;

        var renamed = user.Profile.UpdateProfile(
            null, null, displayName, null, null, null, null, null, null);
        if (!renamed.IsSuccess) return Fail(renamed.Message);

        var rawToken = tokenService.CreateOpaqueToken();
        var issued = user.Security.IssueEmailVerificationToken(
            tokenService.HashToken(rawToken), DateTime.UtcNow.AddHours(24));
        if (!issued.IsSuccess)
            return ServiceResult<RegisteredAccountDto>.Error("Không thể tạo mã xác minh email.");

        dbContext.Users.Add(user);
        await using var transaction = await dbContext.BeginTransactionAsync(cancellationToken);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Accounts_Profile_Email"
        })
        {
            return Fail(EmailTaken);
        }

        var body = EmailTemplate.Build(new EmailContent
        {
            Title = "Xác minh tài khoản TaskMind",
            BodyHtml = $"<p>Mã xác minh của bạn:</p><p style=\"word-break:break-all\"><strong>{WebUtility.HtmlEncode(rawToken)}</strong></p>",
            Note = "Mã có hiệu lực trong 24 giờ."
        });
        // Không commit thì transaction tự rollback khi dispose.
        if (!await emailSender.SendAsync(email, "Xác minh tài khoản TaskMind", body, cancellationToken))
        {
            logger.LogError("Không gửi được email xác minh cho {AccountId}.", user.Id);
            return ServiceResult<RegisteredAccountDto>.Error(
                "Không gửi được email xác minh. Vui lòng đăng ký lại sau.");
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Đã đăng ký tài khoản {AccountId}.", user.Id);
        return ServiceResult<RegisteredAccountDto>.Success(new RegisteredAccountDto
        {
            AccountId = user.Id,
            Email = user.Profile.Email,
            IsVerified = user.IsVerified
        }, "Đăng ký thành công. Vui lòng kiểm tra email để xác minh tài khoản.");
    }

    private static ServiceResult<RegisteredAccountDto> Fail(string message) =>
        ServiceResult<RegisteredAccountDto>.Failure(message);
}
