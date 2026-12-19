using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Requests a page of papers the signed-in account may manage.</summary>
public sealed record ListManagedTestPapersQuery(
    int Page = 1,
    int PageSize = 20) : IRequest<ServiceResult<PagedAssessmentDto<TestPaperDto>>>;

/// <summary>Lists papers for the caller's organization, or all active-owner papers for Admin.</summary>
public sealed class ListManagedTestPapersHandler :
    IRequestHandler<ListManagedTestPapersQuery, ServiceResult<PagedAssessmentDto<TestPaperDto>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListManagedTestPapersHandler(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult<PagedAssessmentDto<TestPaperDto>>> Handle(
        ListManagedTestPapersQuery query,
        CancellationToken cancellationToken)
    {
        if (!AssessmentQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Failure(error);

        var account = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!account.IsSuccess || account.Data is null)
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Forbidden(account.Message);

        IQueryable<TestPaper> papers = _dbContext.TestPapers.AsNoTracking()
            .Where(paper => paper.Status == EntityStatus.Active);

        switch (account.Data.Account)
        {
            case Admin admin:
                papers = papers.Where(paper =>
                    (paper.OwnerType == TestOwnerType.Company &&
                     _dbContext.Companies.Any(company =>
                         company.Id == paper.OwnerId &&
                         company.IsVerified &&
                         company.Status == EntityStatus.Active)) ||
                    (paper.OwnerType == TestOwnerType.School &&
                     _dbContext.Schools.Any(school =>
                         school.Id == paper.OwnerId &&
                         school.IsVerified &&
                         school.Status == EntityStatus.Active)) ||
                    (paper.OwnerType == TestOwnerType.Platform &&
                     paper.OwnerId == admin.Id));
                break;
            case Teacher teacher when teacher.IsActive:
                papers = papers.Where(paper =>
                    paper.OwnerType == TestOwnerType.School &&
                    paper.OwnerId == teacher.SchoolId);
                break;
            case AdminSchool adminSchool:
                papers = papers.Where(paper =>
                    paper.OwnerType == TestOwnerType.School &&
                    paper.OwnerId == adminSchool.SchoolId);
                break;
            case AdminCompany adminCompany:
                papers = papers.Where(paper =>
                    paper.OwnerType == TestOwnerType.Company &&
                    paper.OwnerId == adminCompany.CompanyId);
                break;
            default:
                return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Forbidden(
                    "Tài khoản này không có quyền quản lý ngân hàng bài kiểm tra.");
        }

        papers = papers.Where(paper =>
            (paper.OwnerType == TestOwnerType.Company &&
             _dbContext.Companies.Any(company =>
                 company.Id == paper.OwnerId &&
                 company.IsVerified &&
                 company.Status == EntityStatus.Active)) ||
            (paper.OwnerType == TestOwnerType.School &&
             _dbContext.Schools.Any(school =>
                 school.Id == paper.OwnerId &&
                 school.IsVerified &&
                 school.Status == EntityStatus.Active)) ||
            (paper.OwnerType == TestOwnerType.Platform &&
             _dbContext.Admins.Any(admin =>
                 admin.Id == paper.OwnerId &&
                 admin.IsVerified &&
                 admin.Status == EntityStatus.Active)));

        var totalCount = await papers.CountAsync(cancellationToken);
        var items = await papers
            .OrderBy(paper => paper.Title)
            .ThenBy(paper => paper.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(paper => new TestPaperDto
            {
                Id = paper.Id,
                OwnerType = paper.OwnerType.ToString(),
                OwnerId = paper.OwnerId,
                Title = paper.Title,
                Description = paper.Description,
                Category = paper.Category,
                DurationMinutes = paper.DurationMinutes,
                DueAtUtc = paper.DueAtUtc,
                QuestionCount = paper.Questions.Count,
                Status = paper.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Success(
            new PagedAssessmentDto<TestPaperDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            });
    }
}
