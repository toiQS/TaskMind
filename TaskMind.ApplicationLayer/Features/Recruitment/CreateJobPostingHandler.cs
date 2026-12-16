using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to create a company job posting.</summary>
public sealed class CreateJobPostingHandler
    : IRequestHandler<CreateJobPostingCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CreateJobPostingHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to create a company job posting.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateJobPostingCommand command, CancellationToken ct)
    {
        var company = await RecruitmentRules.GetRecruitingCompany(_db, _session, command.CompanyId, ct);
        if (company is null)
            return ServiceResult<Guid>.Forbidden("Chỉ quản trị viên đang hoạt động của công ty mới có thể tạo tin tuyển dụng.");
        if (!await RecruitmentRules.SkillIdsExist(_db, command.Request.RequiredSkillIds, ct))
            return ServiceResult<Guid>.Failure("Một hoặc nhiều kỹ năng không tồn tại hoặc chưa được duyệt.");
        var created = JobPosting.Create(
            company.Id,
            new JobPostingDetails(
                command.Request.Title,
                command.Request.Description,
                command.Request.Location,
                command.Request.EmploymentType,
                command.Request.Position,
                command.Request.WorkingTime,
                command.Request.SalaryMin,
                command.Request.SalaryMax,
                command.Request.Benefits,
                command.Request.Requirements),
            command.Request.RequiredSkillIds);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        _db.JobPostings.Add(created.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã tạo tin tuyển dụng ở trạng thái nháp.");
    }
}
