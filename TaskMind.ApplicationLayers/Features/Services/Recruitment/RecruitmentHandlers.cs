using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Recruitment;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;
using DomainRecruitment = TaskMind.DomainLayers.Entities.Recruitment;

namespace TaskMind.ApplicationLayers.Features.Services.Recruitment;

public sealed class RecruitmentHandlers(
    IApplicationDbContext db,
    ICurrentSessionProvider session) :
    IRequestHandler<ListOpenJobPostingsQuery, ServiceResult<PageResult<RecruitmentJobPostingResult>>>,
    IRequestHandler<ListCompanyJobPostingsQuery, ServiceResult<PageResult<RecruitmentJobPostingResult>>>,
    IRequestHandler<GetJobPostingQuery, ServiceResult<RecruitmentJobPostingResult>>,
    IRequestHandler<CreateJobPostingCommand, ServiceResult<RecruitmentJobPostingResult>>,
    IRequestHandler<PublishJobPostingCommand, ServiceResult>,
    IRequestHandler<CloseJobPostingCommand, ServiceResult>,
    IRequestHandler<CancelJobPostingCommand, ServiceResult>,
    IRequestHandler<AddJobSkillRequirementCommand, ServiceResult>,
    IRequestHandler<AddInterviewCriterionCommand, ServiceResult>,
    IRequestHandler<ApplyToJobCommand, ServiceResult<RecruitmentApplicationResult>>,
    IRequestHandler<ListMyJobApplicationsQuery, ServiceResult<PageResult<RecruitmentApplicationResult>>>,
    IRequestHandler<ListJobApplicationsQuery, ServiceResult<PageResult<RecruitmentApplicationResult>>>,
    IRequestHandler<ListCompanyJobApplicationsQuery, ServiceResult<PageResult<RecruitmentApplicationResult>>>,
    IRequestHandler<InviteToInterviewCommand, ServiceResult>,
    IRequestHandler<CancelInterviewCommand, ServiceResult>,
    IRequestHandler<RecordInterviewResultCommand, ServiceResult>,
    IRequestHandler<RejectJobApplicationCommand, ServiceResult>,
    IRequestHandler<OfferJobCommand, ServiceResult>,
    IRequestHandler<ConfirmInterviewCommand, ServiceResult>,
    IRequestHandler<DeclineInterviewCommand, ServiceResult>,
    IRequestHandler<RespondToJobOfferCommand, ServiceResult>,
    IRequestHandler<WithdrawJobApplicationCommand, ServiceResult>,
    IRequestHandler<CompleteJobHiringCommand, ServiceResult>
{
    public async Task<ServiceResult<PageResult<RecruitmentJobPostingResult>>> Handle(
        ListOpenJobPostingsQuery query, CancellationToken ct)
    {
        if (!ValidPage(query.Page, query.PageSize))
            return ServiceResult<PageResult<RecruitmentJobPostingResult>>.Failure("Phân trang không hợp lệ.");

        var postings = db.JobPostings.AsNoTracking()
            .Where(posting => posting.Progress == JobPostingStatus.Open);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            postings = postings.Where(posting =>
                posting.Title.Contains(search) || posting.Description.Contains(search));
        }

        var total = await postings.CountAsync(ct);
        var items = await postings.OrderByDescending(posting => posting.CreateAt)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Include(posting => posting.SkillRequirements)
            .Include(posting => posting.Criteria)
            .AsSplitQuery().ToListAsync(ct);
        return Page(items.Select(ToPostingResult).ToArray(), query.Page, query.PageSize, total);
    }

    public async Task<ServiceResult<PageResult<RecruitmentJobPostingResult>>> Handle(
        ListCompanyJobPostingsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<RecruitmentJobPostingResult>>.Unauthorized();
        if (!ValidPage(query.Page, query.PageSize))
            return ServiceResult<PageResult<RecruitmentJobPostingResult>>.Failure("Phân trang không hợp lệ.");
        if (!TryStatus<JobPostingStatus>(query.Status, out var status, out var invalidStatus))
            return ServiceResult<PageResult<RecruitmentJobPostingResult>>.Failure(invalidStatus);

        var company = await LoadCompanyAsync(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<RecruitmentJobPostingResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserRecruit(userId))
            return ServiceResult<PageResult<RecruitmentJobPostingResult>>.Forbidden();

        var postings = db.JobPostings.AsNoTracking().Where(posting => posting.CompanyId == query.CompanyId);
        if (status is { } filter)
            postings = postings.Where(posting => posting.Progress == filter);

        var total = await postings.CountAsync(ct);
        var items = await postings.OrderByDescending(posting => posting.CreateAt)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Include(posting => posting.SkillRequirements)
            .Include(posting => posting.Criteria)
            .AsSplitQuery().ToListAsync(ct);
        return Page(items.Select(ToPostingResult).ToArray(), query.Page, query.PageSize, total);
    }

    public async Task<ServiceResult<RecruitmentJobPostingResult>> Handle(
        GetJobPostingQuery query, CancellationToken ct)
    {
        var posting = await LoadPostingAsync(
            query.JobPostingId, ct, tracking: false, includeApplications: false);
        if (posting is null)
            return ServiceResult<RecruitmentJobPostingResult>.NotFound("Không tìm thấy tin tuyển dụng.");

        if (posting.Progress != JobPostingStatus.Open)
        {
            if (session.GetUserId() is not { } userId)
                return ServiceResult<RecruitmentJobPostingResult>.NotFound("Không tìm thấy tin tuyển dụng.");
            var company = await LoadCompanyAsync(posting.CompanyId, ct);
            if (company is null || !company.CanUserRecruit(userId))
                return ServiceResult<RecruitmentJobPostingResult>.NotFound("Không tìm thấy tin tuyển dụng.");
        }

        return ServiceResult<RecruitmentJobPostingResult>.Success(ToPostingResult(posting));
    }

    public async Task<ServiceResult<RecruitmentJobPostingResult>> Handle(
        CreateJobPostingCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<RecruitmentJobPostingResult>.Unauthorized();
        if (command.Request is null)
            return ServiceResult<RecruitmentJobPostingResult>.Failure("Thông tin tin tuyển dụng là bắt buộc.");

        Enum? position = null;
        var request = command.Request;
        if (request.PositionDepartment.HasValue != request.PositionCode.HasValue)
            return ServiceResult<RecruitmentJobPostingResult>.Failure(
                "Phòng ban và mã vị trí phải được gửi cùng nhau.");
        if (request.PositionDepartment is { } department)
        {
            if (!Enum.IsDefined(department) || department == DepartmentType.None)
                return ServiceResult<RecruitmentJobPostingResult>.Failure("Phòng ban tuyển dụng không hợp lệ.");
            position = DepartmentPositions.ToPosition(department, request.PositionCode!.Value);
            if (DepartmentPositions.DepartmentOf(position) != department)
                return ServiceResult<RecruitmentJobPostingResult>.Failure("Mã vị trí không hợp lệ.");
        }

        var company = await LoadCompanyAsync(command.CompanyId, ct);
        if (company is null)
            return ServiceResult<RecruitmentJobPostingResult>.NotFound("Không tìm thấy công ty.");
        var created = DomainRecruitment.CreatePosting(company, userId, request.Title, request.Description,
            request.EmploymentType, request.Openings, request.ClosesAtUtc, position);
        if (!created.IsSuccess || created.Data is null)
            return CopyFailure<RecruitmentJobPostingResult, JobPosting>(created);

        db.JobPostings.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<RecruitmentJobPostingResult>.Success(ToPostingResult(created.Data));
    }

    public async Task<ServiceResult> Handle(PublishJobPostingCommand command, CancellationToken ct)
    {
        return await ApplyCompanyPostingActionAsync(command.JobPostingId,
            (company, posting, actor) => DomainRecruitment.Publish(company, posting, actor), ct);
    }

    public async Task<ServiceResult> Handle(CloseJobPostingCommand command, CancellationToken ct)
    {
        return await ApplyCompanyPostingActionAsync(command.JobPostingId,
            (company, posting, actor) => DomainRecruitment.Close(company, posting, actor), ct);
    }

    public async Task<ServiceResult> Handle(CancelJobPostingCommand command, CancellationToken ct)
    {
        return await ApplyCompanyPostingActionAsync(command.JobPostingId,
            (company, posting, actor) => DomainRecruitment.Cancel(company, posting, actor), ct);
    }

    public async Task<ServiceResult> Handle(AddJobSkillRequirementCommand command, CancellationToken ct)
    {
        return await ApplyCompanyPostingActionAsync(command.JobPostingId, async (company, posting, actor) =>
        {
            if (command.Request is null)
                return ServiceResult.Failure("Thông tin yêu cầu kỹ năng là bắt buộc.");
            var skill = await db.Skills.SingleOrDefaultAsync(
                item => item.Id == command.Request.SkillId, ct);
            return skill is null
                ? ServiceResult.NotFound("Không tìm thấy kỹ năng.")
                : DomainRecruitment.AddSkillRequirement(company, posting, actor, skill,
                    command.Request.MinLevel, command.Request.IsMandatory, command.Request.UsedFor);
        }, ct);
    }

    public async Task<ServiceResult> Handle(AddInterviewCriterionCommand command, CancellationToken ct)
    {
        return await ApplyCompanyPostingActionAsync(command.JobPostingId, (company, posting, actor) =>
        {
            var request = command.Request;
            return request is null
                ? ServiceResult.Failure("Thông tin tiêu chí phỏng vấn là bắt buộc.")
                : DomainRecruitment.AddCriterion(company, posting, actor, request.Name, request.ScoringGuide,
                    request.MaxScore, request.PassScore);
        }, ct);
    }

    public async Task<ServiceResult<RecruitmentApplicationResult>> Handle(
        ApplyToJobCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<RecruitmentApplicationResult>.Unauthorized();
        var posting = await LoadPostingAsync(command.JobPostingId, ct);
        if (posting is null)
            return ServiceResult<RecruitmentApplicationResult>.NotFound("Không tìm thấy tin tuyển dụng.");
        var candidate = await db.Users.SingleOrDefaultAsync(user => user.Id == userId, ct);
        if (candidate is null)
            return ServiceResult<RecruitmentApplicationResult>.Forbidden();

        var applied = posting.Apply(candidate, command.CvFileId, DateTime.UtcNow);
        if (!applied.IsSuccess || applied.Data is null)
            return CopyFailure<RecruitmentApplicationResult, JobApplication>(applied);
        await db.SaveChangesAsync(ct);
        return ServiceResult<RecruitmentApplicationResult>.Success(ToApplicationResult(applied.Data));
    }

    public async Task<ServiceResult<PageResult<RecruitmentApplicationResult>>> Handle(
        ListMyJobApplicationsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Unauthorized();
        if (!ValidPage(query.Page, query.PageSize))
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Failure("Phân trang không hợp lệ.");

        var applications = db.JobApplications.AsNoTracking().Where(application => application.UserId == userId);
        var total = await applications.CountAsync(ct);
        var items = await applications.OrderByDescending(application => application.AppliedAtUtc)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Include(application => application.Interviews).ThenInclude(interview => interview.Slots)
            .Include(application => application.Interviews).ThenInclude(interview => interview.Scores)
            .AsSplitQuery().ToListAsync(ct);
        return Page(items.Select(ToApplicationResult).ToArray(), query.Page, query.PageSize, total);
    }

    public async Task<ServiceResult<PageResult<RecruitmentApplicationResult>>> Handle(
        ListJobApplicationsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Unauthorized();
        if (!ValidPage(query.Page, query.PageSize))
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Failure("Phân trang không hợp lệ.");
        if (!TryStatus<ApplicationStatus>(query.Status, out var status, out var invalidStatus))
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Failure(invalidStatus);

        var posting = await db.JobPostings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.JobPostingId, ct);
        if (posting is null)
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.NotFound("Không tìm thấy tin tuyển dụng.");
        var company = await LoadCompanyAsync(posting.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserRecruit(userId))
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Forbidden();

        var applications = db.JobApplications.AsNoTracking()
            .Where(application => application.JobPostingId == query.JobPostingId);
        if (status is { } filter)
            applications = applications.Where(application => application.Progress == filter);

        var total = await applications.CountAsync(ct);
        var items = await applications.OrderByDescending(application => application.AppliedAtUtc)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Include(application => application.Interviews).ThenInclude(interview => interview.Slots)
            .Include(application => application.Interviews).ThenInclude(interview => interview.Scores)
            .AsSplitQuery().ToListAsync(ct);
        return Page(items.Select(ToApplicationResult).ToArray(), query.Page, query.PageSize, total);
    }

    public async Task<ServiceResult<PageResult<RecruitmentApplicationResult>>> Handle(
        ListCompanyJobApplicationsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Unauthorized();
        if (!ValidPage(query.Page, query.PageSize))
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Failure("Phân trang không hợp lệ.");
        if (!TryStatus<ApplicationStatus>(query.Status, out var status, out var invalidStatus))
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Failure(invalidStatus);

        var company = await LoadCompanyAsync(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserRecruit(userId))
            return ServiceResult<PageResult<RecruitmentApplicationResult>>.Forbidden();

        var applications = db.JobApplications.AsNoTracking()
            .Where(application => db.JobPostings.Any(posting =>
                posting.Id == application.JobPostingId && posting.CompanyId == query.CompanyId));
        if (status is { } filter)
            applications = applications.Where(application => application.Progress == filter);

        var total = await applications.CountAsync(ct);
        var items = await applications.OrderByDescending(application => application.AppliedAtUtc)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Include(application => application.Interviews).ThenInclude(interview => interview.Slots)
            .Include(application => application.Interviews).ThenInclude(interview => interview.Scores)
            .AsSplitQuery().ToListAsync(ct);
        return Page(items.Select(ToApplicationResult).ToArray(), query.Page, query.PageSize, total);
    }

    public async Task<ServiceResult> Handle(InviteToInterviewCommand command, CancellationToken ct)
    {
        return await ApplyCompanyApplicationActionAsync(command.ApplicationId, (company, posting, actor) =>
        {
            var request = command.Request;
            return request is null
                ? ServiceResult.Failure("Thông tin phỏng vấn là bắt buộc.")
                : DomainRecruitment.InviteToInterview(company, posting, actor, command.ApplicationId,
                    request.InterviewerUserId, request.Mode, request.Location,
                    request.SlotsUtc ?? Array.Empty<DateTime>(),
                    request.DurationMinutes, DateTime.UtcNow);
        }, ct);
    }

    public async Task<ServiceResult> Handle(CancelInterviewCommand command, CancellationToken ct)
    {
        return await ApplyCompanyApplicationActionAsync(command.ApplicationId,
            (company, posting, actor) => DomainRecruitment.CancelInterview(company, posting, actor,
                command.ApplicationId, command.InterviewId), ct);
    }

    public async Task<ServiceResult> Handle(RecordInterviewResultCommand command, CancellationToken ct)
    {
        return await ApplyCompanyApplicationActionAsync(command.ApplicationId, (company, posting, actor) =>
        {
            var request = command.Request;
            return request is null
                ? ServiceResult.Failure("Kết quả phỏng vấn là bắt buộc.")
                : DomainRecruitment.RecordInterviewResult(company, posting, actor, command.ApplicationId,
                    command.InterviewId, request.Scores ?? Array.Empty<ScoreInput>(),
                    request.Note, DateTime.UtcNow);
        }, ct);
    }

    public async Task<ServiceResult> Handle(RejectJobApplicationCommand command, CancellationToken ct)
    {
        return await ApplyCompanyApplicationActionAsync(command.ApplicationId, (company, posting, actor) =>
        {
            var request = command.Request;
            return request is null
                ? ServiceResult.Failure("Lý do từ chối là bắt buộc.")
                : DomainRecruitment.Reject(company, posting, actor, command.ApplicationId,
                    request.FailedItemId, request.Explanation);
        }, ct);
    }

    public async Task<ServiceResult> Handle(OfferJobCommand command, CancellationToken ct)
    {
        return await ApplyCompanyApplicationActionAsync(command.ApplicationId, (company, posting, actor) =>
        {
            var request = command.Request;
            return request is null
                ? ServiceResult.Failure("Thông tin lời mời nhận việc là bắt buộc.")
                : DomainRecruitment.Offer(company, posting, actor, command.ApplicationId,
                    request.StartDateUtc, request.WorkingSchedule, DateTime.UtcNow);
        }, ct);
    }

    public async Task<ServiceResult> Handle(ConfirmInterviewCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult.Unauthorized();
        var posting = await LoadApplicationPostingAsync(command.ApplicationId, ct);
        if (posting is null)
            return ServiceResult.NotFound("Không tìm thấy hồ sơ ứng tuyển.");
        var interview = posting.Applications.FirstOrDefault(application => application.Id == command.ApplicationId)?
            .Interviews.FirstOrDefault(item => item.Id == command.InterviewId);
        if (interview is null)
            return ServiceResult.NotFound("Không tìm thấy lịch phỏng vấn.");
        if (command.Request is null)
            return ServiceResult.Failure("Khung giờ đã chọn là bắt buộc.");

        var busy = await db.Interviews.Where(item =>
                item.Progress == InterviewStatus.Confirmed &&
                (item.CandidateUserId == userId || item.InterviewerUserId == interview.InterviewerUserId))
            .ToListAsync(ct);
        var result = posting.ConfirmInterview(userId, command.ApplicationId, command.InterviewId,
            command.Request.SlotUtc, busy, DateTime.UtcNow);
        if (result.IsSuccess)
            await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(DeclineInterviewCommand command, CancellationToken ct)
    {
        return await ApplyCandidateApplicationActionAsync(command.ApplicationId,
            (posting, userId) => posting.DeclineInterview(userId, command.ApplicationId,
                command.InterviewId, command.Reason), ct);
    }

    public async Task<ServiceResult> Handle(RespondToJobOfferCommand command, CancellationToken ct)
    {
        return await ApplyCandidateApplicationActionAsync(command.ApplicationId,
            (posting, userId) => posting.RespondToOffer(userId, command.ApplicationId, command.Accept), ct);
    }

    public async Task<ServiceResult> Handle(WithdrawJobApplicationCommand command, CancellationToken ct)
    {
        return await ApplyCandidateApplicationActionAsync(command.ApplicationId,
            (posting, userId) => posting.Withdraw(userId, command.ApplicationId), ct);
    }

    public async Task<ServiceResult> Handle(CompleteJobHiringCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorUserId)
            return ServiceResult.Unauthorized();
        var posting = await LoadApplicationPostingAsync(command.ApplicationId, ct);
        if (posting is null)
            return ServiceResult.NotFound("Không tìm thấy hồ sơ ứng tuyển.");
        var company = await LoadCompanyForHiringAsync(posting.CompanyId, ct);
        if (company is null)
            return ServiceResult.NotFound("Không tìm thấy công ty.");
        var contract = await db.LaborContracts.SingleOrDefaultAsync(
            item => item.Id == command.LaborContractId, ct);
        if (contract is null)
            return ServiceResult.NotFound("Không tìm thấy hợp đồng lao động.");

        var result = DomainRecruitment.CompleteHiring(company, posting, actorUserId, contract);
        if (result.IsSuccess)
            await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<ServiceResult> ApplyCompanyPostingActionAsync(
        Guid postingId,
        Func<Company, JobPosting, Guid, ServiceResult> action,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorUserId)
            return ServiceResult.Unauthorized();
        var posting = await LoadPostingAsync(postingId, ct);
        if (posting is null)
            return ServiceResult.NotFound("Không tìm thấy tin tuyển dụng.");
        var company = await LoadCompanyAsync(posting.CompanyId, ct);
        if (company is null)
            return ServiceResult.NotFound("Không tìm thấy công ty.");

        var result = action(company, posting, actorUserId);
        if (result.IsSuccess)
            await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<ServiceResult> ApplyCompanyPostingActionAsync(
        Guid postingId,
        Func<Company, JobPosting, Guid, Task<ServiceResult>> action,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorUserId)
            return ServiceResult.Unauthorized();
        var posting = await LoadPostingAsync(postingId, ct);
        if (posting is null)
            return ServiceResult.NotFound("Không tìm thấy tin tuyển dụng.");
        var company = await LoadCompanyAsync(posting.CompanyId, ct);
        if (company is null)
            return ServiceResult.NotFound("Không tìm thấy công ty.");

        var result = await action(company, posting, actorUserId);
        if (result.IsSuccess)
            await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<ServiceResult> ApplyCompanyApplicationActionAsync(
        Guid applicationId,
        Func<Company, JobPosting, Guid, ServiceResult> action,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorUserId)
            return ServiceResult.Unauthorized();
        var posting = await LoadApplicationPostingAsync(applicationId, ct);
        if (posting is null)
            return ServiceResult.NotFound("Không tìm thấy hồ sơ ứng tuyển.");
        var company = await LoadCompanyAsync(posting.CompanyId, ct);
        if (company is null)
            return ServiceResult.NotFound("Không tìm thấy công ty.");

        var result = action(company, posting, actorUserId);
        if (result.IsSuccess)
            await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<ServiceResult> ApplyCandidateApplicationActionAsync(
        Guid applicationId,
        Func<JobPosting, Guid, ServiceResult> action,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult.Unauthorized();
        var posting = await LoadApplicationPostingAsync(applicationId, ct);
        if (posting is null)
            return ServiceResult.NotFound("Không tìm thấy hồ sơ ứng tuyển.");

        var result = action(posting, userId);
        if (result.IsSuccess)
            await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<JobPosting?> LoadApplicationPostingAsync(Guid applicationId, CancellationToken ct)
    {
        var postingId = await db.JobApplications.Where(application => application.Id == applicationId)
            .Select(application => application.JobPostingId)
            .SingleOrDefaultAsync(ct);
        return postingId == Guid.Empty ? null : await LoadPostingAsync(postingId, ct);
    }

    private Task<JobPosting?> LoadPostingAsync(
        Guid postingId,
        CancellationToken ct,
        bool tracking = true,
        bool includeApplications = true)
    {
        IQueryable<JobPosting> query = db.JobPostings;
        if (!tracking)
            query = query.AsNoTracking();
        query = query.Where(posting => posting.Id == postingId)
            .Include(posting => posting.SkillRequirements)
            .Include(posting => posting.Criteria)
            .AsSplitQuery();
        if (includeApplications)
        {
            query = query.Include(posting => posting.Applications)
                .ThenInclude(application => application.Interviews).ThenInclude(interview => interview.Slots)
                .Include(posting => posting.Applications)
                .ThenInclude(application => application.Interviews).ThenInclude(interview => interview.Scores);
        }
        return query.SingleOrDefaultAsync(ct);
    }

    private Task<Company?> LoadCompanyAsync(Guid companyId, CancellationToken ct) =>
        db.Companies.Include(company => company.Members)
            .Include(company => company.Departments).ThenInclude(department => department.Members)
            .SingleOrDefaultAsync(company => company.Id == companyId, ct);

    private Task<Company?> LoadCompanyForHiringAsync(Guid companyId, CancellationToken ct) =>
        db.Companies
            .Include(company => company.Members)
            .Include(company => company.Departments).ThenInclude(department => department.Members)
            .Include(company => company.Projects).ThenInclude(project => project.Members)
            .Include(company => company.Projects).ThenInclude(project => project.Project)
            .Include(company => company.Chats).ThenInclude(chat => chat.Members)
            .AsSplitQuery()
            .SingleOrDefaultAsync(company => company.Id == companyId, ct);

    private static ServiceResult<PageResult<T>> Page<T>(
        IReadOnlyList<T> items, int page, int pageSize, int totalCount) =>
        ServiceResult<PageResult<T>>.Success(new PageResult<T>(items, page, pageSize, totalCount));

    private static bool ValidPage(int page, int pageSize) => page > 0 && pageSize is > 0 and <= 100;

    private static bool TryStatus<TStatus>(string? value, out TStatus? status, out string error)
        where TStatus : struct, Enum
    {
        status = null;
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
            return true;
        if (!Enum.TryParse<TStatus>(value, true, out var parsed) || !Enum.IsDefined(parsed))
        {
            error = "Trạng thái không hợp lệ.";
            return false;
        }
        status = parsed;
        return true;
    }

    private static ServiceResult<TResponse> CopyFailure<TResponse, TSource>(
        ServiceResult<TSource> source) =>
        source.Status switch
        {
            ResultStatus.NotFound => ServiceResult<TResponse>.NotFound(source.Message),
            ResultStatus.Unauthorized => ServiceResult<TResponse>.Unauthorized(source.Message),
            ResultStatus.Forbidden => ServiceResult<TResponse>.Forbidden(source.Message),
            ResultStatus.Conflict => ServiceResult<TResponse>.Conflict(source.Message),
            ResultStatus.Error => ServiceResult<TResponse>.Error(source.Message),
            _ => ServiceResult<TResponse>.Failure(source.Message)
        };

    private static RecruitmentJobPostingResult ToPostingResult(JobPosting posting) => new(
        posting.Id,
        posting.CompanyId,
        posting.Title,
        posting.Description,
        posting.EmploymentType,
        posting.Openings,
        Utc(posting.ClosesAtUtc),
        posting.Progress,
        posting.Department,
        posting.PositionCode,
        posting.SkillRequirements.Select(requirement => new JobSkillRequirementResult(
            requirement.Id, requirement.SkillId, requirement.MinLevel,
            requirement.IsMandatory, requirement.UsedFor)).ToArray(),
        posting.Criteria.Select(criterion => new InterviewCriterionResult(
            criterion.Id, criterion.Name, criterion.ScoringGuide,
            criterion.MaxScore, criterion.PassScore)).ToArray());

    private static RecruitmentApplicationResult ToApplicationResult(JobApplication application) => new(
        application.Id,
        application.JobPostingId,
        application.UserId,
        application.CvFileId,
        Utc(application.AppliedAtUtc),
        application.Progress,
        application.StartDateUtc is { } start ? Utc(start) : null,
        application.WorkingSchedule,
        application.RejectReason,
        application.FailedItemId,
        application.Interviews.Select(interview => new RecruitmentInterviewResult(
            interview.Id,
            interview.CandidateUserId,
            interview.InterviewerUserId,
            interview.Mode,
            interview.Location,
            interview.DurationMinutes,
            interview.ScheduledAtUtc is { } scheduled ? Utc(scheduled) : null,
            interview.Progress,
            interview.Passed,
            interview.Note,
            interview.Slots.OrderBy(slot => slot.StartsAtUtc)
                .Select(slot => new InterviewSlotResult(Utc(slot.StartsAtUtc))).ToArray(),
            interview.Scores.Select(score => new CriterionScoreResult(
                score.CriterionId, score.Score, score.Evidence)).ToArray())).ToArray());

    private static DateTimeOffset Utc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
