using System.Net;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public enum AccountAction { Block, Unblock, Delete }
public enum OrganizationAction { Approve, Reject, Suspend, Reactivate }

public sealed record ListAdminAccountsQuery(string? Role, string? Status, string? Search, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AdminAccountResult>>>;
public sealed record GetAdminAccountQuery(Guid AccountId) : IRequest<ServiceResult<AdminAccountDetailResult>>;
public sealed record ChangeAccountCommand(Guid AccountId, AccountAction Action) : IRequest<ServiceResult>;
public sealed record CreateSystemAdminCommand(string Email, string Password, string CitizenId)
    : IRequest<ServiceResult<AdminAccountResult>>;
public sealed record ListAdminOrganizationsQuery(string Type, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<OrganizationManagementResult>>>;
public sealed record ChangeCompanyCommand(Guid CompanyId, OrganizationAction Action) : IRequest<ServiceResult>;
public sealed record ChangeSchoolCommand(Guid SchoolId, OrganizationAction Action) : IRequest<ServiceResult>;
public sealed record ForceTransferOwnershipCommand(Guid CompanyId, Guid NewOwnerUserId, string Reason)
    : IRequest<ServiceResult>;

public sealed class AdminAccountHandlers(
    IApplicationDbContext db, ICurrentSessionProvider session, IAuthenticationTokenService tokens,
    IEmailSender emails, ILogger<AdminAccountHandlers> logger) :
    IRequestHandler<ListAdminAccountsQuery, ServiceResult<PageResult<AdminAccountResult>>>,
    IRequestHandler<GetAdminAccountQuery, ServiceResult<AdminAccountDetailResult>>,
    IRequestHandler<ChangeAccountCommand, ServiceResult>,
    IRequestHandler<CreateSystemAdminCommand, ServiceResult<AdminAccountResult>>,
    IRequestHandler<ListAdminOrganizationsQuery, ServiceResult<PageResult<OrganizationManagementResult>>>,
    IRequestHandler<ChangeCompanyCommand, ServiceResult>,
    IRequestHandler<ChangeSchoolCommand, ServiceResult>,
    IRequestHandler<ForceTransferOwnershipCommand, ServiceResult>
{
    private static AdminAccountResult Map(Account a)
    {
        var name = $"{a.Profile.LastName} {a.Profile.FirstName}".Trim();
        return new(a.Id, a.Profile.Email, name.Length > 0 ? name : a.Profile.NickName,
            a is Admin ? "Admin" : "User", a.Status.ToString());
    }

    public Task<ServiceResult<PageResult<AdminAccountResult>>> Handle(ListAdminAccountsQuery q,
        CancellationToken ct) => db.Read(session, () =>
    {
        var source = db.Accounts.AsNoTracking();
        if (string.Equals(q.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            source = source.Where(a => a is Admin);
        else if (string.Equals(q.Role, "User", StringComparison.OrdinalIgnoreCase))
            source = source.Where(a => a is User);
        if (Enum.TryParse<EntityStatus>(q.Status, true, out var status))
            source = source.Where(a => a.Status == status);
        if (q.Search?.Trim().ToLower() is { Length: > 0 } text)
            source = source.Where(a => a.Profile.Email.ToLower().Contains(text) ||
                (a.Profile.LastName + " " + a.Profile.FirstName).ToLower().Contains(text) ||
                a.Profile.NickName.ToLower().Contains(text));
        return source.OrderByDescending(a => a.CreateAt).ToPage(q.Page, q.PageSize, Map, ct);
    }, ct);

    public Task<ServiceResult<AdminAccountDetailResult>> Handle(GetAdminAccountQuery q, CancellationToken ct) =>
        db.Read(session, async () =>
        {
            var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(a => a.Id == q.AccountId, ct);
            if (account is null) return ServiceResult<AdminAccountDetailResult>.NotFound("Không tìm thấy tài khoản.");

            var profile = account.Profile;
            var displayName = $"{profile.LastName} {profile.FirstName}".Trim();
            var address = profile.Address;
            return ServiceResult<AdminAccountDetailResult>.Success(new(
                account.Id,
                profile.Email,
                displayName.Length > 0 ? displayName : profile.NickName,
                profile.NickName,
                profile.PhoneNumber,
                profile.ImageUrl,
                profile.Bio,
                address?.Street,
                address?.City,
                address?.Country,
                account is Admin ? "Admin" : "User",
                account.Status.ToString(),
                account.IsVerified,
                AdminSupport.Utc(account.CreateAt),
                AdminSupport.Utc(account.UpdateAt)));
        }, ct);

    // Domain chỉ cho phép khóa/xóa User, không áp dụng lên Admin khác.
    public Task<ServiceResult> Handle(ChangeAccountCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == c.AccountId, ct);
            if (user is null) return AdminSupport.Missing();
            return c.Action switch
            {
                AccountAction.Block => admin.BlockUser(user),
                AccountAction.Unblock => admin.UnblockUser(user),
                _ => admin.DeleteUser(user)
            };
        }, ct);

    public async Task<ServiceResult<AdminAccountResult>> Handle(CreateSystemAdminCommand c, CancellationToken ct)
    {
        var email = AuthRules.NormalizeEmail(c.Email);
        var token = tokens.CreateOpaqueToken();
        var result = await db.WriteData<AdminAccountResult>(session, async admin =>
        {
            if (!AuthRules.IsValidEmail(email) || !AuthRules.IsValidPassword(c.Password))
                return ServiceResult<AdminAccountResult>.Failure("Email hoặc mật khẩu không hợp lệ.");
            if (await db.Accounts.AnyAsync(a => a.Profile.Email.ToLower() == email, ct))
                return ServiceResult<AdminAccountResult>.Conflict("Email đã được sử dụng.");

            var created = admin.CreateAdmin(c.CitizenId?.Trim() ?? string.Empty, email,
                BCrypt.Net.BCrypt.HashPassword(c.Password, workFactor: 12));
            if (!created.IsSuccess)
                return AdminSupport.Fail<AdminAccountResult>(created.Status, created.Message);
            var issued = created.Data!.Security.IssueEmailVerificationToken(
                tokens.HashToken(token), DateTime.UtcNow.AddHours(24));
            if (!issued.IsSuccess)
                return AdminSupport.Fail<AdminAccountResult>(issued.Status, issued.Message);
            db.Admins.Add(created.Data);
            return ServiceResult<AdminAccountResult>.Success(Map(created.Data));
        }, ct);
        if (!result.IsSuccess) return result;

        var body = EmailTemplate.Build(new EmailContent
        {
            Title = "Xác minh tài khoản quản trị TaskMind",
            BodyHtml = $"<p>Mã xác minh:</p><p style=\"word-break:break-all\"><strong>{WebUtility.HtmlEncode(token)}</strong></p>",
            Note = "Mã có hiệu lực trong 24 giờ."
        });
        if (!await emails.SendAsync(email, "Xác minh tài khoản quản trị TaskMind", body, ct))
            logger.LogError("Không gửi được email xác minh cho admin {AccountId}.", result.Data!.Id);
        return result;
    }

    public Task<ServiceResult<PageResult<OrganizationManagementResult>>> Handle(ListAdminOrganizationsQuery q,
        CancellationToken ct) => db.Read(session, () =>
    {
        var filtered = Enum.TryParse<EntityStatus>(q.Status, true, out var status);
        if (string.Equals(q.Type, "School", StringComparison.OrdinalIgnoreCase))
            return db.Schools.AsNoTracking().Where(s => !filtered || s.Status == status)
                .OrderByDescending(s => s.CreateAt).ToPage(q.Page, q.PageSize,
                    s => new OrganizationManagementResult(s.Id, s.SchoolName, "School", s.Status.ToString(),
                        AdminSupport.Utc(s.UpdateAt)), ct);
        return db.Companies.AsNoTracking().Where(c => !filtered || c.Status == status)
            .OrderByDescending(c => c.CreateAt).ToPage(q.Page, q.PageSize,
                c => new OrganizationManagementResult(c.Id, c.CompanyName, "Company", c.Status.ToString(),
                    AdminSupport.Utc(c.UpdateAt)), ct);
    }, ct);

    // Company.SyncChats cần đủ Members, Departments, Projects và Chats.
    private Task<Company?> LoadCompany(Guid id, CancellationToken ct) => db.Companies
        .Include(c => c.Members)
        .Include(c => c.Departments).ThenInclude(d => d.Members)
        .Include(c => c.Projects).ThenInclude(p => p.Members)
        .Include(c => c.Projects).ThenInclude(p => p.Project)
        .Include(c => c.Chats).ThenInclude(c => c.Members)
        .AsSplitQuery().SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task<ServiceResult> Handle(ChangeCompanyCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            if (await LoadCompany(c.CompanyId, ct) is not { } company) return AdminSupport.Missing();
            return c.Action switch
            {
                OrganizationAction.Approve => admin.ApproveCompany(company),
                OrganizationAction.Reject => admin.RejectCompany(company),
                OrganizationAction.Suspend => admin.SuspendCompany(company),
                _ => admin.ReactivateCompany(company)
            };
        }, ct);

    public Task<ServiceResult> Handle(ForceTransferOwnershipCommand c, CancellationToken ct) =>
        db.Write(session, async admin => await LoadCompany(c.CompanyId, ct) is { } company
            ? admin.ForceTransferOwnership(company, c.NewOwnerUserId, c.Reason)
            : AdminSupport.Missing(), ct);

    public Task<ServiceResult> Handle(ChangeSchoolCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var school = await db.Schools
                .Include(s => s.Members)
                .Include(s => s.Departments).ThenInclude(d => d.Members)
                .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Projects)
                .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Students)
                    .ThenInclude(m => m.ClassManagementMember).ThenInclude(m => m.SchoolMember)
                .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Lecturer)
                    .ThenInclude(l => l.SchoolMember)
                .Include(s => s.Chats).ThenInclude(x => x.Members)
                .AsSplitQuery().SingleOrDefaultAsync(s => s.Id == c.SchoolId, ct);
            if (school is null) return AdminSupport.Missing();
            return c.Action switch
            {
                OrganizationAction.Approve => admin.ApproveSchool(school),
                OrganizationAction.Reject => admin.RejectSchool(school),
                OrganizationAction.Suspend => admin.SuspendSchool(school),
                _ => admin.ReactivateSchool(school)
            };
        }, ct);
}
