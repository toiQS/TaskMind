using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Auths;

public sealed partial class LoginHandler
{
    private const string InvalidCredentialsMessage = "Email hoặc mật khẩu không chính xác.";
    private readonly IApplicationDbContext _dbContext;
    private readonly IAuthenticationTokenService _tokenService;
    private readonly ILoginSelectionTokenService _selectionTokenService;
    private readonly ILogger<LoginHandler> _logger;

    public LoginHandler(
        IApplicationDbContext dbContext,
        IAuthenticationTokenService tokenService,
        ILoginSelectionTokenService selectionTokenService,
        ILogger<LoginHandler> logger)
    {
        _dbContext = dbContext;
        _tokenService = tokenService;
        _selectionTokenService = selectionTokenService;
        _logger = logger;
    }

    private static string? GetEligibilityFailure(Account account)
    {
        if (account.Status == EntityStatus.Active && account.IsVerified) return null;
        return account.Status switch
        {
            EntityStatus.Blocked => "Tài khoản đã bị khóa.",
            EntityStatus.Paused => "Tài khoản đang bị tạm dừng.",
            EntityStatus.Deleted => "Tài khoản đã bị xóa.",
            _ when !account.IsVerified => "Vui lòng xác minh email trước khi đăng nhập.",
            _ => "Tài khoản không ở trạng thái hoạt động."
        };
    }

    /// <summary>Admin chỉ có không gian Admin; User có Personal và các tổ chức đang tham gia.</summary>
    private async Task<List<LoginWorkspace>> GetWorkspacesAsync(
        Account account, CancellationToken cancellationToken)
    {
        if (account is Admin) return [new LoginWorkspace(WorkspaceKind.Admin)];

        var companyIds = await _dbContext.CompanyMembers
            .Where(m => m.UserId == account.Id && m.Status == EntityStatus.Active &&
                        m.Company.Status == EntityStatus.Active)
            .Select(m => m.CompanyId)
            .ToListAsync(cancellationToken);
        var schoolIds = await _dbContext.SchoolMembers
            .Where(m => m.UserId == account.Id && m.Status == EntityStatus.Active &&
                        m.School.Status == EntityStatus.Active && m.School.IsVerified)
            .Select(m => m.SchoolId)
            .ToListAsync(cancellationToken);

        return
        [
            new LoginWorkspace(WorkspaceKind.Personal),
            .. companyIds.Select(id => new LoginWorkspace(WorkspaceKind.Company, id)),
            .. schoolIds.Select(id => new LoginWorkspace(WorkspaceKind.School, id))
        ];
    }

    private async Task<(string? Position, bool CanRecruit)> GetMembershipAsync(
        Guid userId, LoginWorkspace workspace, CancellationToken cancellationToken)
    {
        if (workspace.Kind == WorkspaceKind.School)
        {
            var role = await _dbContext.SchoolMembers
                .Where(m => m.UserId == userId && m.SchoolId == workspace.OrganizationId &&
                            m.Status == EntityStatus.Active)
                .Select(m => m.Role)
                .FirstOrDefaultAsync(cancellationToken);
            return (role.ToString(), false);
        }

        if (workspace.Kind != WorkspaceKind.Company) return (null, false);

        var company = await _dbContext.Companies
            .AsNoTracking()
            .Include(c => c.Members)
            .Include(c => c.Departments).ThenInclude(d => d.Members)
            .AsSplitQuery()
            .SingleAsync(c => c.Id == workspace.OrganizationId, cancellationToken);
        var member = company.Members.First(m => m.UserId == userId && m.Status == EntityStatus.Active);
        var placement = company.Departments
            .SelectMany(d => d.Members, (d, m) => (d.Type, Member: m))
            .FirstOrDefault(x => x.Member.CompanyMemberId == member.Id && x.Member.Status == EntityStatus.Active);

        var position = member.Type == CompanyType.Owner || placement.Member is null
            ? member.Type.ToString()
            : DepartmentPositions.ToPosition(placement.Type, placement.Member.PositionCode).ToString();
        return (position, company.CanUserRecruit(userId));
    }

    private async Task<ServiceResult<LoginResultDto>> AuthenticateAsync(
        Account account, LoginWorkspace workspace, CancellationToken cancellationToken)
    {
        var (position, canRecruit) = await GetMembershipAsync(account.Id, workspace, cancellationToken);
        var tokens = _tokenService.CreateTokenPair(account.Id, account.Profile.Email, workspace);
        var issued = account.IssueRefreshToken(
            _tokenService.HashToken(tokens.RefreshToken),
            tokens.RefreshTokenExpiresAtUtc.UtcDateTime);
        if (!issued.IsSuccess)
        {
            _logger.LogError("Không cấp được refresh token cho {AccountId}: {Reason}", account.Id, issued.Message);
            return ServiceResult<LoginResultDto>.Error("Không thể tạo phiên đăng nhập.");
        }

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Xung đột khi tạo phiên cho {AccountId}.", account.Id);
            return ServiceResult<LoginResultDto>.Error("Phiên đăng nhập vừa được cập nhật. Vui lòng thử lại.");
        }

        var fullName = $"{account.Profile.LastName} {account.Profile.FirstName}".Trim();
        return ServiceResult<LoginResultDto>.Success(new LoginResultDto
        {
            AccountId = account.Id,
            Email = account.Profile.Email,
            FullName = fullName.Length > 0 ? fullName : account.Profile.NickName,
            Role = workspace.Kind.ToString(),
            DepartmentRole = position,
            CanManageRecruitment = canRecruit,
            OrganizationId = workspace.OrganizationId,
            AccessToken = tokens.AccessToken,
            AccessTokenExpiresAtUtc = tokens.AccessTokenExpiresAtUtc,
            RefreshToken = tokens.RefreshToken,
            RefreshTokenExpiresAtUtc = tokens.RefreshTokenExpiresAtUtc
        }, "Đăng nhập thành công.");
    }
}
