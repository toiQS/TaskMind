using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Users;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed record ListPersonalExperiencesQuery(int Page = 1, int PageSize = 20)
    : IRequest<ServiceResult<PageResult<ExperienceResult>>>;

public sealed class ListPersonalExperiencesHandler
    : IRequestHandler<ListPersonalExperiencesQuery, ServiceResult<PageResult<ExperienceResult>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListPersonalExperiencesHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult<PageResult<ExperienceResult>>> Handle(
        ListPersonalExperiencesQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<PageResult<ExperienceResult>>.Failure("Page phải từ 1 và PageSize từ 1 đến 100.");

        var accountId = _sessionProvider.GetUserId();
        if (!accountId.HasValue)
            return ServiceResult<PageResult<ExperienceResult>>.Forbidden("Không xác định được tài khoản hiện tại.");

        var account = await _dbContext.Accounts
            .Include(item => item.Profile)
            .SingleOrDefaultAsync(item => item.Id == accountId.Value, cancellationToken);
        if (account is null)
            return ServiceResult<PageResult<ExperienceResult>>.Forbidden("Không xác định được tài khoản hiện tại.");

        var items = account.Profile.Education
            .Select(PersonalExperienceSupport.ToExperience)
            .OrderByDescending(item => item.StartedOn)
            .ToArray();
        var paged = items.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray();

        return ServiceResult<PageResult<ExperienceResult>>.Success(
            new PageResult<ExperienceResult>(paged, query.Page, query.PageSize, items.Length));
    }
}
