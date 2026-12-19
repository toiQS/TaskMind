using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.ApplicationLayer.Models.Common;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record SubmitAccountAccessAppealCommand(SubmitAccountAccessAppealRequest Request)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;

public sealed record GetAccountAccessAppealQuery(Guid AppealId)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;

public sealed record ListAccountAccessAppealsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AccountAccessAppealResponse>>>;

public sealed record DecideAccountAccessAppealCommand(
    Guid AppealId,
    DecideAccountAccessAppealRequest Request) : IRequest<ServiceResult>;

public sealed class AccountAccessAppealHandlers :
    IRequestHandler<SubmitAccountAccessAppealCommand, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<GetAccountAccessAppealQuery, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<ListAccountAccessAppealsQuery, ServiceResult<PageResult<AccountAccessAppealResponse>>>,
    IRequestHandler<DecideAccountAccessAppealCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public AccountAccessAppealHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        SubmitAccountAccessAppealCommand command, CancellationToken ct)
    {
        var accountId = _session.GetUserId();
        if (accountId is null || accountId == Guid.Empty)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized();

        var account = await _db.Accounts
            .Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == accountId, ct);
        if (account is null)
            return ServiceResult<AccountAccessAppealResponse>.NotFound("Không tìm thấy tài khoản.");
        if (await _db.AccountAccessAppeals.AnyAsync(item =>
                item.AccountId == account.Id &&
                item.AppealStatus == AccountAccessAppealStatus.Pending, ct))
            return ServiceResult<AccountAccessAppealResponse>.Conflict(
                "Tài khoản đã có kháng nghị đang chờ xử lý.");

        var appealResult = AccountAccessAppeal.Submit(account, command.Request.Reason);
        if (!appealResult.IsSuccess || appealResult.Data is null)
            return ServiceResult<AccountAccessAppealResponse>.Failure(appealResult.Message);

        var audit = AuditLog.Record(
            account.Id, "AccountAccessAppealSubmitted", nameof(AccountAccessAppeal), appealResult.Data.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<AccountAccessAppealResponse>.Error(audit.Message);

        _db.AccountAccessAppeals.Add(appealResult.Data);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<AccountAccessAppealResponse>.Success(ToResponse(appealResult.Data));
    }

    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        GetAccountAccessAppealQuery query, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is null)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized();

        var appeal = await _db.AccountAccessAppeals.AsNoTracking()
            .Include(item => item.Account)
                .ThenInclude(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == query.AppealId, ct);
        if (appeal is null)
            return ServiceResult<AccountAccessAppealResponse>.NotFound("Không tìm thấy kháng nghị.");

        var isSystemAdmin = account is Admin
        {
            IsVerified: true,
            Status: EntityStatus.Active
        };
        if (!isSystemAdmin && appeal.AccountId != account.Id)
            return ServiceResult<AccountAccessAppealResponse>.Forbidden();

        return ServiceResult<AccountAccessAppealResponse>.Success(ToResponse(appeal));
    }

    public async Task<ServiceResult<PageResult<AccountAccessAppealResponse>>> Handle(
        ListAccountAccessAppealsQuery query, CancellationToken ct)
    {
        if (!OrganizationRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<PageResult<AccountAccessAppealResponse>>.Failure(
                "Page phải từ 1 trở lên và PageSize phải từ 1 đến 100.");

        var admin = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null)
            return ServiceResult<PageResult<AccountAccessAppealResponse>>.Forbidden();

        AccountAccessAppealStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<AccountAccessAppealStatus>(query.Status, true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
                return ServiceResult<PageResult<AccountAccessAppealResponse>>.Failure(
                    "Trạng thái kháng nghị không hợp lệ.");
            status = parsedStatus;
        }

        var appeals = _db.AccountAccessAppeals.AsNoTracking()
            .Include(item => item.Account)
                .ThenInclude(item => item.Profile)
            .AsQueryable();
        if (status.HasValue)
            appeals = appeals.Where(item => item.AppealStatus == status.Value);

        var total = await appeals.CountAsync(ct);
        var items = await appeals
            .OrderBy(item => item.AppealStatus == AccountAccessAppealStatus.Pending ? 0 : 1)
            .ThenByDescending(item => item.SubmittedAtUtc)
            .Skip(skip)
            .Take(query.PageSize)
            .ToArrayAsync(ct);
        return ServiceResult<PageResult<AccountAccessAppealResponse>>.Success(
            new PageResult<AccountAccessAppealResponse>(
                items.Select(ToResponse).ToArray(), query.Page, query.PageSize, total));
    }

    public async Task<ServiceResult> Handle(DecideAccountAccessAppealCommand command, CancellationToken ct)
    {
        var admin = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null)
            return ServiceResult.Forbidden();
        if (!Enum.TryParse<AccountAccessAppealStatus>(command.Request.Decision, true, out var decision) ||
            decision is not (AccountAccessAppealStatus.Accepted or AccountAccessAppealStatus.Rejected))
            return ServiceResult.Failure("Quyết định chỉ nhận Accepted hoặc Rejected.");

        var appeal = await _db.AccountAccessAppeals
            .SingleOrDefaultAsync(item => item.Id == command.AppealId, ct);
        if (appeal is null)
            return ServiceResult.NotFound("Không tìm thấy kháng nghị.");
        var account = await _db.Accounts.SingleOrDefaultAsync(
            item => item.Id == appeal.AccountId, ct);
        if (account is null)
            return ServiceResult.Error("Không tìm thấy tài khoản liên kết với kháng nghị.");

        var decidedAtUtc = DateTimeOffset.UtcNow;
        var result = appeal.Decide(admin, account, decision, command.Request.Reason, decidedAtUtc);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);

        var audit = AuditLog.Record(
            admin.Id,
            decision == AccountAccessAppealStatus.Accepted
                ? "AccountAccessAppealAccepted"
                : "AccountAccessAppealRejected",
            nameof(AccountAccessAppeal),
            appeal.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult.Error(audit.Message);

        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(
            decision == AccountAccessAppealStatus.Accepted
                ? "Đã chấp nhận kháng nghị và khôi phục quyền truy cập."
                : "Đã từ chối kháng nghị; trạng thái tài khoản được giữ nguyên.");
    }

    private static AccountAccessAppealResponse ToResponse(AccountAccessAppeal appeal)
    {
        var account = appeal.Account;
        var displayName = GetDisplayName(account.Profile);
        return new AccountAccessAppealResponse(
            appeal.Id,
            account.Id,
            displayName,
            account.Profile.Email,
            account.Id,
            displayName,
            account.Profile.Email,
            account.Role.ToString(),
            appeal.AccountStatusAtSubmission.ToString(),
            appeal.Reason,
            appeal.AppealStatus.ToString(),
            appeal.SubmittedAtUtc,
            appeal.DecisionReason,
            appeal.DecidedAtUtc,
            appeal.DecidedByAdminId);
    }

    private static string GetDisplayName(Profile profile)
    {
        var fullName = $"{profile.FirstName} {profile.LastName}".Trim();
        return string.IsNullOrWhiteSpace(fullName) ? profile.NickName : fullName;
    }
}
