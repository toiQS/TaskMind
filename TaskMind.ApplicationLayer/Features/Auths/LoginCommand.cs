using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record LoginCommand(string Email, string Password)
    : IRequest<ServiceResult<LoginStepDto>>;

public sealed record SelectLoginRoleCommand(string SelectionToken, string Role)
    : IRequest<ServiceResult<LoginResultDto>>;

public sealed class LoginHandler :
    IRequestHandler<LoginCommand, ServiceResult<LoginStepDto>>,
    IRequestHandler<SelectLoginRoleCommand, ServiceResult<LoginResultDto>>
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

    public async Task<ServiceResult<LoginStepDto>> Handle(
        LoginCommand command, CancellationToken cancellationToken)
    {
        if (!AuthRules.IsValidEmail(command.Email) || string.IsNullOrWhiteSpace(command.Password))
            return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);

        var candidates = await AccountEmailQueries.FindByEmailAsync(
            _dbContext, command.Email, cancellationToken);
        var matchingAccounts = candidates
            .Where(account => AuthRules.PasswordMatches(command.Password, account.Security.PasswordHash))
            .ToList();
        if (matchingAccounts.Count == 0)
            return ServiceResult<LoginStepDto>.Unauthorized(InvalidCredentialsMessage);

        var userIds = matchingAccounts.Select(GetUserId).Distinct().ToArray();
        if (userIds.Length != 1)
            return ServiceResult<LoginStepDto>.Failure(
                "Thông tin đăng nhập khớp với nhiều tài khoản độc lập. Vui lòng liên hệ quản trị viên.");

        var userId = userIds[0];
        var eligibleAccounts = new List<Account>();
        foreach (var account in matchingAccounts)
        {
            if (await IsEligibleAsync(account, cancellationToken))
                eligibleAccounts.Add(account);
        }

        if (eligibleAccounts.Count == 0)
        {
            var failure = await GetEligibilityFailureAsync(matchingAccounts[0], cancellationToken)
                ?? "Tài khoản không đủ điều kiện đăng nhập.";
            return ServiceResult<LoginStepDto>.Forbidden(failure);
        }

        var roleGroups = eligibleAccounts.GroupBy(account => account.Role).ToArray();
        if (roleGroups.Any(group => group.Count() > 1))
            return ServiceResult<LoginStepDto>.Failure(
                "Có nhiều tài khoản đang hoạt động cùng vai trò. Vui lòng liên hệ quản trị viên.");

        if (roleGroups.Length == 1)
        {
            var authentication = await AuthenticateAsync(
                roleGroups[0].Single(), cancellationToken);
            if (!authentication.IsSuccess || authentication.Data is null)
                return ServiceResult<LoginStepDto>.Error(authentication.Message);

            return ServiceResult<LoginStepDto>.Success(new LoginStepDto
            {
                UserId = userId,
                Authentication = authentication.Data
            }, "Đăng nhập thành công.");
        }

        var roles = roleGroups.Select(group => group.Key).ToArray();
        return ServiceResult<LoginStepDto>.Success(new LoginStepDto
        {
            UserId = userId,
            RequiresRoleSelection = true,
            AvailableRoles = roles.Select(role => role.ToString()).ToArray(),
            SelectionToken = _selectionTokenService.Create(userId, roles)
        }, "Thông tin đã xác thực. Hãy chọn vai trò để tiếp tục.");
    }

    public async Task<ServiceResult<LoginResultDto>> Handle(
        SelectLoginRoleCommand command, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<AccountRole>(command.Role, ignoreCase: true, out var role) ||
            !Enum.IsDefined(role) || role == AccountRole.None ||
            !_selectionTokenService.TryValidate(command.SelectionToken, out var selection) ||
            !selection.Roles.Contains(role))
            return ServiceResult<LoginResultDto>.Unauthorized(
                "Phiên chọn vai trò không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.");

        var account = await FindAccountForRoleAsync(selection.UserId, role, cancellationToken);
        if (account is null)
            return ServiceResult<LoginResultDto>.Unauthorized(
                "Tài khoản không còn khả dụng với vai trò đã chọn. Vui lòng đăng nhập lại.");

        var eligibilityFailure = await GetEligibilityFailureAsync(account, cancellationToken);
        if (eligibilityFailure is not null)
            return ServiceResult<LoginResultDto>.Forbidden(eligibilityFailure);

        return await AuthenticateAsync(account, cancellationToken);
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
        AccessToken = tokens.AccessToken,
        AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
        RefreshToken = tokens.RefreshToken,
        RefreshTokenExpiresAtUtc = tokens.RefreshTokenExpiresAtUtc
    };
}
