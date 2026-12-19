using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.ApplicationLayer.Models.Common;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record SubmitAccountAccessAppealCommand(SubmitAccountAccessAppealRequest Request)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;

public sealed record SubmitRestrictedAccountAccessAppealCommand(
    SubmitRestrictedAccountAccessAppealRequest Request)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;

public sealed record GetAccountAccessAppealQuery(Guid AppealId)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;

public sealed record GetRestrictedAccountAccessAppealQuery(
    Guid AppealId, AccountAccessAppealCredentialRequest Request)
    : IRequest<ServiceResult<AccountAccessAppealResponse>>;

public sealed record ListAccountAccessAppealsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<AccountAccessAppealResponse>>>;

public sealed record DecideAccountAccessAppealCommand(
    Guid AppealId,
    DecideAccountAccessAppealRequest Request) : IRequest<ServiceResult>;

public sealed partial class AccountAccessAppealHandlers :
    IRequestHandler<SubmitAccountAccessAppealCommand, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<SubmitRestrictedAccountAccessAppealCommand, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<GetAccountAccessAppealQuery, ServiceResult<AccountAccessAppealResponse>>,
    IRequestHandler<GetRestrictedAccountAccessAppealQuery, ServiceResult<AccountAccessAppealResponse>>,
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
