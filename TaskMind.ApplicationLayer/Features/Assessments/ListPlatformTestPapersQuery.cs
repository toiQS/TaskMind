using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record ListPlatformTestPapersQuery(
    string? Status, int Page = 1, int PageSize = 20)
    : IRequest<ServiceResult<PagedAssessmentDto<TestPaperDto>>>;

public sealed class ListPlatformTestPapersHandler :
    IRequestHandler<ListPlatformTestPapersQuery, ServiceResult<PagedAssessmentDto<TestPaperDto>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListPlatformTestPapersHandler(
        IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult<PagedAssessmentDto<TestPaperDto>>> Handle(
        ListPlatformTestPapersQuery query, CancellationToken ct)
    {
        if (!AssessmentQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Failure(error);
        var admin = await AssessmentAccountResolver.ResolveAsync(_dbContext, _sessionProvider, ct);
        if (!admin.IsSuccess || admin.Data?.Account is not Admin)
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Forbidden(
                "Chỉ quản trị viên hệ thống được xem danh sách bài đánh giá toàn nền tảng.");

        EntityStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<EntityStatus>(query.Status, true, out var parsed) ||
                !Enum.IsDefined(parsed))
                return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Failure(
                    "Trạng thái bài đánh giá không hợp lệ.");
            status = parsed;
        }

        var papers = _dbContext.TestPapers.AsNoTracking().Where(paper =>
            paper.OwnerType == TestOwnerType.Platform &&
            _dbContext.Admins.Any(owner =>
                owner.Id == paper.OwnerId &&
                owner.IsVerified &&
                owner.Status == EntityStatus.Active));
        if (status.HasValue)
            papers = papers.Where(paper => paper.Status == status.Value);

        var total = await papers.CountAsync(ct);
        var items = await papers.OrderBy(item => item.Title).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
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
            }).ToArrayAsync(ct);
        return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Success(
            new PagedAssessmentDto<TestPaperDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = total
            });
    }
}
