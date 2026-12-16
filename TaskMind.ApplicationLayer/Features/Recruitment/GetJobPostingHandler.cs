using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to retrieve a job posting.</summary>
public sealed class GetJobPostingHandler : IRequestHandler<GetJobPostingQuery, ServiceResult<JobPostingDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public GetJobPostingHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to retrieve a job posting.</summary>
    public async Task<ServiceResult<JobPostingDto>> Handle(GetJobPostingQuery query, CancellationToken ct)
    {
        var posting = await _db.JobPostings.AsNoTracking()
            .Include(item => item.RequiredSkills)
            .SingleOrDefaultAsync(item => item.Id == query.JobPostingId, ct);
        if (posting is null)
            return ServiceResult<JobPostingDto>.NotFound("Không tìm thấy tin tuyển dụng.");
        var isOwner = await RecruitmentRules.IsCompanyAdmin(_db, _session, posting.CompanyId, ct);
        var companyName = await _db.Companies.AsNoTracking()
            .Where(company =>
                company.Id == posting.CompanyId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active)
            .Select(company => company.CompanyName)
            .SingleOrDefaultAsync(ct);
        if (!isOwner && (companyName is null || posting.PostingStatus != JobPostingStatus.Open))
            return ServiceResult<JobPostingDto>.NotFound("Không tìm thấy tin tuyển dụng.");
        return ServiceResult<JobPostingDto>.Success(new JobPostingDto(
            posting.Id,
            posting.CompanyId,
            companyName ?? string.Empty,
            posting.Title,
            posting.RequiredSkillIds.ToArray(),
            posting.PostingStatus.ToString(),
            posting.CreateAt,
            posting.Description,
            posting.Location,
            posting.EmploymentType,
            posting.Position,
            posting.WorkingTime,
            posting.SalaryMin,
            posting.SalaryMax,
            posting.Benefits,
            posting.Requirements));
    }
}
