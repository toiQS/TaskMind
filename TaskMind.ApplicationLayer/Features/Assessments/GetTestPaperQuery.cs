using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed record GetTestPaperQuery(Guid TestPaperId) : IRequest<ServiceResult<TestPaperDto>>;

public sealed class GetTestPaperHandler : IRequestHandler<GetTestPaperQuery, ServiceResult<TestPaperDto>>
{
    private readonly IApplicationDbContext _dbContext;

    public GetTestPaperHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<TestPaperDto>> Handle(
        GetTestPaperQuery query,
        CancellationToken cancellationToken)
    {
        var paper = await _dbContext.TestPapers.AsNoTracking().Include(item => item.Questions)
            .SingleOrDefaultAsync(
                item => item.Id == query.TestPaperId && item.Status == EntityStatus.Active,
                cancellationToken);
        if (paper is null)
            return ServiceResult<TestPaperDto>.NotFound("Không tìm thấy bài kiểm tra.");

        if (!await AssessmentAuthorization.IsOwnerActiveAsync(
                _dbContext, paper.OwnerType, paper.OwnerId, cancellationToken))
            return ServiceResult<TestPaperDto>.NotFound("Không tìm thấy bài kiểm tra.");

        return ServiceResult<TestPaperDto>.Success(AssessmentMappings.ToDto(paper));
    }
}
