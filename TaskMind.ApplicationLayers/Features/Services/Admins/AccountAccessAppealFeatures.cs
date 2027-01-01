using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Auths;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record SubmitRestrictedAccountAccessAppealCommand(
    SubmitRestrictedAccountAccessAppealRequest Request)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;
public sealed record GetRestrictedAccountAccessAppealQuery(
    Guid AppealId, AccountAccessAppealCredentialRequest Credentials)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;
public sealed record SubmitAccountAccessAppealCommand(SubmitAccountAccessAppealRequest Request)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;
public sealed record GetAccountAccessAppealQuery(Guid AppealId)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;
public sealed record ListAccountAccessAppealsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AccountAccessAppealResponse>>>;
public sealed record DecideAccountAccessAppealCommand(
    Guid AppealId, DecideAccountAccessAppealRequest Request) : IRequest<ServiceResult>;

public sealed class AccountAccessAppealHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<SubmitRestrictedAccountAccessAppealCommand, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<GetRestrictedAccountAccessAppealQuery, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<SubmitAccountAccessAppealCommand, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<GetAccountAccessAppealQuery, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<ListAccountAccessAppealsQuery, ServiceResult<PageResult<AccountAccessAppealResponse>>>,
    IRequestHandler<DecideAccountAccessAppealCommand, ServiceResult>
{
    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        SubmitRestrictedAccountAccessAppealCommand command, CancellationToken ct)
    {
        var email = AuthRules.NormalizeEmail(command.Request.Email);
        if (!AuthRules.IsValidEmail(email) || string.IsNullOrWhiteSpace(command.Request.Password))
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized("Email hoặc mật khẩu không chính xác.");
        var user = await db.Users.SingleOrDefaultAsync(
            item => item.Profile.Email.ToLower() == email, ct);
        if (user is null || !AuthRules.PasswordMatches(command.Request.Password, user.Security.PasswordHash))
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized("Email hoặc mật khẩu không chính xác.");
        return await CreateAppeal(user, command.Request.Reason, ct);
    }

    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        GetRestrictedAccountAccessAppealQuery query, CancellationToken ct)
    {
        var email = AuthRules.NormalizeEmail(query.Credentials.Email);
        if (!AuthRules.IsValidEmail(email) || string.IsNullOrWhiteSpace(query.Credentials.Password))
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized("Email hoặc mật khẩu không chính xác.");
        var appeal = await db.AccountAccessAppeals.SingleOrDefaultAsync(item => item.Id == query.AppealId, ct);
        if (appeal is null)
            return ServiceResult<AccountAccessAppealResponse>.NotFound("Không tìm thấy kháng nghị.");
        var user = await db.Users.SingleOrDefaultAsync(item =>
            item.Id == appeal.SubjectAccountId && item.Profile.Email.ToLower() == email, ct);
        if (user is null || !AuthRules.PasswordMatches(query.Credentials.Password, user.Security.PasswordHash))
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized("Thông tin xác thực không chính xác.");
        return ServiceResult<AccountAccessAppealResponse>.Success(Map(appeal, user));
    }

    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        SubmitAccountAccessAppealCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized();
        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == userId, ct);
        if (user is null) return ServiceResult<AccountAccessAppealResponse>.NotFound("Không tìm thấy tài khoản.");
        return await CreateAppeal(user, command.Request.Reason, ct);
    }

    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        GetAccountAccessAppealQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized();
        var appeal = await db.AccountAccessAppeals.SingleOrDefaultAsync(item => item.Id == query.AppealId, ct);
        if (appeal is null)
            return ServiceResult<AccountAccessAppealResponse>.NotFound("Không tìm thấy kháng nghị.");
        if (appeal.RequesterAccountId != userId && session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult<AccountAccessAppealResponse>.Forbidden("Bạn không có quyền xem kháng nghị này.");
        var user = await db.Users.SingleOrDefaultAsync(item => item.Id == appeal.SubjectAccountId, ct);
        return user is null
            ? ServiceResult<AccountAccessAppealResponse>.Conflict("Tài khoản của kháng nghị không còn tồn tại.")
            : ServiceResult<AccountAccessAppealResponse>.Success(Map(appeal, user));
    }

    public async Task<ServiceResult<PageResult<AccountAccessAppealResponse>>> Handle(
        ListAccountAccessAppealsQuery query, CancellationToken ct)
    {
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult<PageResult<AccountAccessAppealResponse>>.Forbidden("Chỉ quản trị viên được xem kháng nghị.");
        if (session.GetUserId() is null)
            return ServiceResult<PageResult<AccountAccessAppealResponse>>.Unauthorized();
        var source = db.AccountAccessAppeals.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<AccountAccessAppealStatus>(query.Status, true, out var status) ||
                !Enum.IsDefined(status))
                return ServiceResult<PageResult<AccountAccessAppealResponse>>.Failure("Trạng thái kháng nghị không hợp lệ.");
            source = source.Where(item => item.Progress == status);
        }

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var rows = await source.OrderByDescending(item => item.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var subjectIds = rows.Select(item => item.SubjectAccountId).ToArray();
        var users = await db.Users.AsNoTracking().Where(item => subjectIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        if (rows.Any(item => !users.ContainsKey(item.SubjectAccountId)))
            return ServiceResult<PageResult<AccountAccessAppealResponse>>.Conflict(
                "Một hoặc nhiều tài khoản của kháng nghị không còn tồn tại.");
        return ServiceResult<PageResult<AccountAccessAppealResponse>>.Success(new(
            rows.Select(item => Map(item, users[item.SubjectAccountId])).ToArray(), page, size, total));
    }

    public async Task<ServiceResult> Handle(DecideAccountAccessAppealCommand command, CancellationToken ct)
    {
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult.Forbidden("Chỉ quản trị viên được xử lý kháng nghị.");
        if (session.GetUserId() is not { } adminId) return ServiceResult.Unauthorized();
        var approve = command.Request.Decision.Trim().Equals("approve", StringComparison.OrdinalIgnoreCase);
        if (!approve && !command.Request.Decision.Trim().Equals("reject", StringComparison.OrdinalIgnoreCase))
            return ServiceResult.Failure("Quyết định phải là approve hoặc reject.");

        var appeal = await db.AccountAccessAppeals.SingleOrDefaultAsync(item => item.Id == command.AppealId, ct);
        if (appeal is null) return ServiceResult.NotFound("Không tìm thấy kháng nghị.");
        if (appeal.Progress != AccountAccessAppealStatus.Pending)
            return ServiceResult.Conflict("Kháng nghị đã được xử lý.");
        if (approve)
        {
            var user = await db.Users.SingleOrDefaultAsync(item => item.Id == appeal.SubjectAccountId, ct);
            if (user is null) return ServiceResult.Conflict("Tài khoản không còn tồn tại.");
            var unblocked = user.Unblock();
            if (!unblocked.IsSuccess) return unblocked;
        }

        var result = appeal.Decide(adminId, approve, command.Request.Reason, DateTime.UtcNow);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<ServiceResult<AccountAccessAppealResponse>> CreateAppeal(
        User user, string reason, CancellationToken ct)
    {
        if (user.Status != EntityStatus.Blocked)
            return ServiceResult<AccountAccessAppealResponse>.Forbidden("Chỉ tài khoản đang bị khóa mới có thể gửi kháng nghị.");
        if (await db.AccountAccessAppeals.AnyAsync(item =>
                item.SubjectAccountId == user.Id && item.Progress == AccountAccessAppealStatus.Pending, ct))
            return ServiceResult<AccountAccessAppealResponse>.Conflict("Đã có kháng nghị đang chờ xử lý.");
        var created = AccountAccessAppeal.Create(user, user.Id, reason);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<AccountAccessAppealResponse>.Failure(created.Message);
        db.AccountAccessAppeals.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<AccountAccessAppealResponse>.Success(Map(created.Data, user), "Đã gửi kháng nghị.");
    }

    private static AccountAccessAppealResponse Map(AccountAccessAppeal appeal, User user)
    {
        var profile = user.Profile;
        var displayName = $"{profile.LastName} {profile.FirstName}".Trim();
        if (displayName.Length == 0) displayName = profile.NickName;
        return new AccountAccessAppealResponse(
            appeal.Id,
            appeal.RequesterAccountId,
            displayName,
            profile.Email,
            appeal.SubjectAccountId,
            displayName,
            profile.Email,
            nameof(User),
            appeal.AccountStatusAtSubmission.ToString(),
            appeal.Reason,
            appeal.Progress.ToString(),
            new DateTimeOffset(DateTime.SpecifyKind(appeal.CreateAt, DateTimeKind.Utc)),
            appeal.DecisionReason,
            appeal.DecidedAtUtc is { } decided
                ? new DateTimeOffset(DateTime.SpecifyKind(decided, DateTimeKind.Utc))
                : null,
            appeal.DecidedByAdminId);
    }
}
