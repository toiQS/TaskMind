using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Handles the workflow to list the signed-in user's job applications.</summary>
public sealed class ListMyJobApplicationsHandler :
    IRequestHandler<ListMyJobApplicationsQuery, ServiceResult<PersonalJobApplicationsDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListMyJobApplicationsHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to list the signed-in user's job applications.</summary>
    public async Task<ServiceResult<PersonalJobApplicationsDto>> Handle(
        ListMyJobApplicationsQuery query,
        CancellationToken cancellationToken)
    {
        if (!PersonalQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PersonalJobApplicationsDto>.Failure(error);

        ApplicationStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse(query.Status.Trim(), ignoreCase: true, out ApplicationStatus parsed) ||
                !Enum.IsDefined(parsed) ||
                !string.Equals(Enum.GetName(parsed), query.Status.Trim(), StringComparison.OrdinalIgnoreCase))
                return ServiceResult<PersonalJobApplicationsDto>.Failure("Status hồ sơ ứng tuyển không hợp lệ.");
            status = parsed;
        }

        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<PersonalJobApplicationsDto>.Forbidden(accountResult.Message);

        var applications = _dbContext.JobApplications.AsNoTracking()
            .Where(item => item.UserId == accountResult.Data.UserId);
        if (status.HasValue)
            applications = applications.Where(item => item.ApplicationStatus == status.Value);

        var totalCount = await applications.CountAsync(cancellationToken);
        var rows = await (
                from application in applications
                join posting in _dbContext.JobPostings.AsNoTracking()
                    on application.JobPostingId equals posting.Id
                join company in _dbContext.Companies.AsNoTracking()
                    on posting.CompanyId equals company.Id
                orderby application.AppliedAtUtc descending, application.Id
                select new PersonalJobApplicationDto
                {
                    Id = application.Id,
                    JobPostingId = posting.Id,
                    CompanyId = company.Id,
                    CompanyName = company.CompanyName,
                    JobTitle = posting.Title,
                    Status = application.ApplicationStatus.ToString(),
                    AppliedAtUtc = application.AppliedAtUtc
                })
            .Skip(skip)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return ServiceResult<PersonalJobApplicationsDto>.Success(new PersonalJobApplicationsDto
        {
            Items = rows,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        });
    }
}
