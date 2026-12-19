using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Common;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed partial class AccountAccessAppealHandlers
{
    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        GetAccountAccessAppealQuery query, CancellationToken ct)
    {
        var account = await OrganizationRules.GetCurrentAccount(_db, _session, ct);
        if (account is null)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized();

        var appeal = await _db.AccountAccessAppeals.AsNoTracking()
            .Include(item => item.Account)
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

    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        GetRestrictedAccountAccessAppealQuery query, CancellationToken ct)
    {
        const string invalidCredentials =
            "Thông tin xác thực không hợp lệ.";
        if (!AuthRules.IsValidEmail(query.Request.Email) ||
            string.IsNullOrWhiteSpace(query.Request.Password))
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized(invalidCredentials);

        var candidates = await AccountEmailQueries.FindByEmailAsync(
            _db, query.Request.Email, ct);
        var matching = candidates.Where(account =>
            AuthRules.PasswordMatches(query.Request.Password, account.Security.PasswordHash))
            .ToArray();
        if (matching.Length != 1)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized(invalidCredentials);

        var appeal = await _db.AccountAccessAppeals.AsNoTracking()
            .Include(item => item.Account)
            .SingleOrDefaultAsync(item =>
                item.Id == query.AppealId && item.AccountId == matching[0].Id, ct);
        return appeal is null
            ? ServiceResult<AccountAccessAppealResponse>.NotFound("Không tìm thấy kháng nghị.")
            : ServiceResult<AccountAccessAppealResponse>.Success(ToResponse(appeal));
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
}
