using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed partial class LoginHandler
{
    private const string InvalidCredentialsMessage = "Email hoặc mật khẩu không chính xác.";
    private readonly IApplicationDbContext _dbContext;
    private readonly IAuthenticationTokenService _tokenService;
    private readonly ILoginSelectionTokenService _selectionTokenService;

    public LoginHandler(
        IApplicationDbContext dbContext,
        IAuthenticationTokenService tokenService,
        ILoginSelectionTokenService selectionTokenService)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _selectionTokenService = selectionTokenService;
    }





    private async Task<Account?> FindAccountForRoleAsync(
        Guid userId, AccountRole role, CancellationToken cancellationToken) =>
        role switch
        {
            AccountRole.User => await _dbContext.Users.SingleOrDefaultAsync(
                account => account.Id == userId, cancellationToken),
            AccountRole.Admin => await _dbContext.Admins.SingleOrDefaultAsync(
                account => account.Id == userId, cancellationToken),
            AccountRole.AdminCompany => await _dbContext.AdminCompanies.SingleOrDefaultAsync(
                account => account.LinkedUserId == userId && account.Status == EntityStatus.Active,
                cancellationToken),
            AccountRole.AdminSchool => await _dbContext.AdminSchools.SingleOrDefaultAsync(
                account => account.LinkedUserId == userId && account.Status == EntityStatus.Active,
                cancellationToken),
            AccountRole.Staff => await _dbContext.Staffs.SingleOrDefaultAsync(
                account => account.LinkedUserId == userId && account.IsActive &&
                           account.Status == EntityStatus.Active,
                cancellationToken),
            AccountRole.Teacher => await _dbContext.Teachers.SingleOrDefaultAsync(
                account => account.LinkedUserId == userId && account.IsActive &&
                           account.Status == EntityStatus.Active,
                cancellationToken),
            AccountRole.Student => await _dbContext.Students.SingleOrDefaultAsync(
                account => account.LinkedUserId == userId && account.IsActive &&
                           account.Status == EntityStatus.Active,
                cancellationToken),
            _ => null
        };

    private async Task<bool> IsEligibleAsync(Account account, CancellationToken cancellationToken) =>
        await GetEligibilityFailureAsync(account, cancellationToken) is null;

    private async Task<string?> GetEligibilityFailureAsync(
        Account account, CancellationToken cancellationToken)
    {
        if (!account.IsVerified)
            return "Vui lòng xác minh email trước khi đăng nhập.";
        if (account.Status != EntityStatus.Active)
        {
            return account.Status switch
            {
                EntityStatus.Blocked => "Tài khoản đã bị cấm.",
                EntityStatus.Paused => "Tài khoản đang bị tạm khoá.",
                EntityStatus.Deleted => "Tài khoản đã bị xoá.",
                _ => "Tài khoản không ở trạng thái hoạt động."
            };
        }
        if (!AuthRules.IsMembershipActive(account) ||
            !await AuthRules.IsOrganizationActive(_dbContext, account, cancellationToken))
            return "Tài khoản thành viên hoặc tổ chức liên kết không hoạt động.";

        return null;
    }

    private async Task<ServiceResult<LoginResultDto>> AuthenticateAsync(
        Account account, CancellationToken cancellationToken)
    {
        var tokens = _tokenService.CreateTokenPair(account.Id, account.Profile.Email, account.Role);
        var rotateResult = account.Security.RotateRefreshToken(
            _tokenService.HashToken(tokens.RefreshToken),
            tokens.RefreshTokenExpiresAtUtc.UtcDateTime);
        if (!rotateResult.IsSuccess)
            return ServiceResult<LoginResultDto>.Error("Không thể tạo phiên đăng nhập.");

        var response = CreateLoginResult(account, tokens);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<LoginResultDto>.Error(
                "Phiên đăng nhập vừa được cập nhật. Vui lòng thử lại.");
        }

        return ServiceResult<LoginResultDto>.Success(response, "Đăng nhập thành công.");
    }

    private static Guid GetUserId(Account account) =>
        account switch
        {
            User user => user.Id,
            AdminCompany admin => admin.LinkedUserId,
            AdminSchool admin => admin.LinkedUserId,
            Staff staff => staff.LinkedUserId,
            Teacher teacher => teacher.LinkedUserId,
            Student student => student.LinkedUserId,
            Admin admin => admin.Id,
            _ => account.Id
        };

    internal static LoginResultDto CreateLoginResult(Account account, AuthenticationTokenPair tokens) => new()
    {
        AccountId = account.Id,
        Email = account.Profile.Email,
        FullName = AuthRules.FullName(account),
        Role = account.Role.ToString(),
        DepartmentRole = account is Staff staffAccount ? staffAccount.DepartmentRole.ToString() : null,
        CanManageRecruitment = account is Staff { CanManageRecruitment: true },
        OrganizationId = account switch
        {
            AdminCompany admin => admin.CompanyId,
            Staff staff => staff.CompanyId,
            AdminSchool admin => admin.SchoolId,
            Teacher teacher => teacher.SchoolId,
            Student student => student.SchoolId,
            _ => null
        },
        AccessToken = tokens.AccessToken,
        AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
        RefreshToken = tokens.RefreshToken,
        RefreshTokenExpiresAtUtc = tokens.RefreshTokenExpiresAtUtc
    };
}
