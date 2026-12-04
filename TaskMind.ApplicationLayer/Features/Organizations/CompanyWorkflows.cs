using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateStudentNominationRequest(
    Guid StudentId,
    Guid? TeacherId,
    Guid? TargetCompanyId,
    string Source,
    string TargetPosition,
    string Skills,
    string Achievement,
    bool StudentConsentConfirmed);
public sealed record ForwardStudentNominationRequest(Guid CompanyId);
public sealed record DecideStudentNominationRequest(string Status, string? Reason);
public sealed record StudentNominationDto(
    Guid Id,
    Guid SchoolId,
    string SchoolName,
    Guid StudentId,
    string StudentName,
    string StudentCode,
    Guid? TeacherId,
    Guid? TargetCompanyId,
    string? TargetCompanyName,
    string TargetPosition,
    string Skills,
    string Achievement,
    string Source,
    string Status,
    string DecisionReason,
    bool StudentConsentConfirmed,
    DateTimeOffset CreatedAtUtc);
public sealed record StudentNominationListDto(IReadOnlyCollection<StudentNominationDto> Items);

public sealed record CreateStudentNominationCommand(
    Guid SchoolId,
    CreateStudentNominationRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record ListSchoolStudentNominationsQuery(Guid SchoolId)
    : IRequest<ServiceResult<StudentNominationListDto>>;
public sealed record ListCompanyStudentNominationsQuery(Guid CompanyId)
    : IRequest<ServiceResult<StudentNominationListDto>>;
public sealed record ForwardStudentNominationCommand(
    Guid SchoolId,
    Guid NominationId,
    Guid CompanyId)
    : IRequest<ServiceResult>;
public sealed record DecideStudentNominationCommand(
    Guid CompanyId,
    Guid NominationId,
    DecideStudentNominationRequest Request)
    : IRequest<ServiceResult>;

public sealed record CreateCompanyCollaborationRequest(
    Guid? ProjectId,
    string Type,
    string Title,
    string Description);
public sealed record DecideCompanyCollaborationRequest(string Status, string? Reason = null);
public sealed record CompanyCollaborationRequestDto(
    Guid Id,
    Guid SenderCompanyId,
    string SenderCompanyName,
    Guid RecipientCompanyId,
    Guid? ProjectId,
    string Type,
    string Title,
    string Description,
    string Status,
    string DecisionReason,
    DateTimeOffset CreatedAtUtc);
public sealed record CompanyCollaborationRequestListDto(
    IReadOnlyCollection<CompanyCollaborationRequestDto> Items);
public sealed record CreateCompanyCollaborationRequestCommand(
    Guid RecipientCompanyId,
    CreateCompanyCollaborationRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record ListCompanyCollaborationRequestsQuery(Guid CompanyId)
    : IRequest<ServiceResult<CompanyCollaborationRequestListDto>>;
public sealed record DecideCompanyCollaborationRequestCommand(
    Guid CompanyId,
    Guid RequestId,
    DecideCompanyCollaborationRequest Request)
    : IRequest<ServiceResult>;

public sealed class StudentNominationHandlers :
    IRequestHandler<CreateStudentNominationCommand, ServiceResult<Guid>>,
    IRequestHandler<ListSchoolStudentNominationsQuery, ServiceResult<StudentNominationListDto>>,
    IRequestHandler<ListCompanyStudentNominationsQuery, ServiceResult<StudentNominationListDto>>,
    IRequestHandler<ForwardStudentNominationCommand, ServiceResult>,
    IRequestHandler<DecideStudentNominationCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public StudentNominationHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<Guid>> Handle(CreateStudentNominationCommand command, CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        var school = await _db.Schools.SingleOrDefaultAsync(item =>
            item.Id == command.SchoolId &&
            item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (school is null) return ServiceResult<Guid>.NotFound("Không tìm thấy cơ sở đào tạo.");

        if (!Enum.TryParse<StudentNominationSource>(command.Request.Source, true, out var source) ||
            !Enum.IsDefined(source))
            return ServiceResult<Guid>.Failure("Nguồn đề cử không hợp lệ.");
        var student = await _db.Students.Include(item => item.Profile).SingleOrDefaultAsync(item =>
            item.Id == command.Request.StudentId &&
            item.SchoolId == command.SchoolId &&
            item.IsActive && item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (student is null) return ServiceResult<Guid>.NotFound("Không tìm thấy học viên đang hoạt động.");

        Guid? teacherId = null;
        var initialStatus = StudentNominationStatus.AwaitingSchoolReview;
        var targetCompanyId = command.Request.TargetCompanyId;
        if (source == StudentNominationSource.Teacher)
        {
            teacherId = command.Request.TeacherId;
            if (actor is Teacher currentTeacher)
            {
                if (!currentTeacher.IsActive || currentTeacher.SchoolId != school.Id ||
                    (teacherId.HasValue && teacherId != currentTeacher.Id) ||
                    targetCompanyId.HasValue)
                    return ServiceResult<Guid>.Forbidden();
                teacherId = currentTeacher.Id;
                initialStatus = StudentNominationStatus.AwaitingSchoolReview;
                targetCompanyId = null;
            }
            else if (actor is not AdminSchool schoolAdmin ||
                     schoolAdmin.SchoolId != school.Id ||
                     !teacherId.HasValue ||
                     !targetCompanyId.HasValue)
            {
                return ServiceResult<Guid>.Forbidden();
            }
            if (!teacherId.HasValue || !await _db.Teachers.AnyAsync(item =>
                    item.Id == teacherId.Value &&
                    item.SchoolId == school.Id &&
                    item.IsActive &&
                    item.IsVerified &&
                    item.Status == EntityStatus.Active, ct))
                return ServiceResult<Guid>.Failure("Giảng viên đề cử không hợp lệ.");
            var studentIsAssignedToTeacher = await _db.Courses
                .Include(item => item.Students)
                .AnyAsync(item => item.SchoolId == school.Id &&
                                  item.TeacherId == teacherId.Value &&
                                  item.Students.Any(enrollment => enrollment.StudentId == student.Id), ct);
            if (!studentIsAssignedToTeacher)
                return ServiceResult<Guid>.Failure("Học viên chưa được phân công cho giảng viên đề cử.");
            if (actor is AdminSchool)
                initialStatus = StudentNominationStatus.Pending;
        }
        else
        {
            if (actor is Student currentStudent)
            {
                if (!currentStudent.IsActive || currentStudent.Id != student.Id)
                    return ServiceResult<Guid>.Forbidden();
            }
            else if (actor is not AdminSchool schoolAdmin || schoolAdmin.SchoolId != school.Id)
            {
                return ServiceResult<Guid>.Forbidden();
            }
            if (!targetCompanyId.HasValue)
                return ServiceResult<Guid>.Failure("Cần chọn doanh nghiệp nhận đề cử.");
            initialStatus = StudentNominationStatus.Pending;
        }

        if (!command.Request.StudentConsentConfirmed)
            return ServiceResult<Guid>.Failure("Cần xác nhận học viên đồng ý chia sẻ hồ sơ.");
        if (targetCompanyId.HasValue &&
            !await _db.Companies.AnyAsync(item =>
                item.Id == targetCompanyId.Value &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<Guid>.NotFound("Không tìm thấy doanh nghiệp đang hoạt động.");
        var position = command.Request.TargetPosition?.Trim() ?? string.Empty;
        if (await _db.StudentNominations.AnyAsync(item =>
                item.SchoolId == school.Id &&
                item.StudentId == student.Id &&
                item.TargetPosition.ToLower() == position.ToLower() &&
                item.TargetCompanyId == targetCompanyId &&
                item.WorkflowStatus != StudentNominationStatus.Rejected, ct))
            return ServiceResult<Guid>.Failure("Đã tồn tại đề cử còn hiệu lực cho học viên và vị trí này.");

        var creatorId = actor?.Id ?? Guid.Empty;
        var result = StudentNomination.Create(
            school.Id,
            student.Id,
            teacherId,
            targetCompanyId,
            creatorId,
            position,
            command.Request.Skills,
            command.Request.Achievement,
            source,
            initialStatus,
            command.Request.StudentConsentConfirmed);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.StudentNominations.Add(result.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã tạo đề cử học viên.");
    }

    public async Task<ServiceResult<StudentNominationListDto>> Handle(
        ListSchoolStudentNominationsQuery query,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (!await CanManageSchool(actor, query.SchoolId, ct))
            return ServiceResult<StudentNominationListDto>.Forbidden();
        var nominationQuery = _db.StudentNominations.AsNoTracking()
            .Where(item => item.SchoolId == query.SchoolId);
        if (actor is Teacher teacher)
            nominationQuery = nominationQuery.Where(item => item.TeacherId == teacher.Id);
        var nominations = await nominationQuery
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(ct);
        return await ToNominationList(nominations, ct);
    }

    public async Task<ServiceResult<StudentNominationListDto>> Handle(
        ListCompanyStudentNominationsQuery query,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin || admin.CompanyId != query.CompanyId ||
            !await _db.Companies.AnyAsync(item =>
                item.Id == query.CompanyId && item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<StudentNominationListDto>.Forbidden();
        var nominations = await _db.StudentNominations.AsNoTracking()
            .Where(item => item.TargetCompanyId == query.CompanyId &&
                           item.WorkflowStatus != StudentNominationStatus.AwaitingSchoolReview)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(ct);
        return await ToNominationList(nominations, ct);
    }

    public async Task<ServiceResult> Handle(ForwardStudentNominationCommand command, CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminSchool admin || admin.SchoolId != command.SchoolId)
            return ServiceResult.Forbidden();
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == command.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var nomination = await _db.StudentNominations.SingleOrDefaultAsync(item =>
            item.Id == command.NominationId && item.SchoolId == command.SchoolId, ct);
        if (nomination is null) return ServiceResult.NotFound("Không tìm thấy đề cử.");
        var company = await _db.Companies.SingleOrDefaultAsync(item =>
            item.Id == command.CompanyId &&
            item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy doanh nghiệp đang hoạt động.");
        if (await _db.StudentNominations.AnyAsync(item =>
                item.Id != nomination.Id &&
                item.SchoolId == nomination.SchoolId &&
                item.StudentId == nomination.StudentId &&
                item.TargetCompanyId == company.Id &&
                item.TargetPosition.ToLower() == nomination.TargetPosition.ToLower() &&
                item.WorkflowStatus != StudentNominationStatus.Rejected, ct))
            return ServiceResult.Failure("Đã tồn tại đề cử còn hiệu lực tới doanh nghiệp này.");
        var result = nomination.ForwardToCompany(company.Id);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã chuyển tiếp đề cử tới doanh nghiệp.");
    }

    public async Task<ServiceResult> Handle(DecideStudentNominationCommand command, CancellationToken ct)
    {
        if (!Enum.TryParse<StudentNominationStatus>(command.Request.Status, true, out var status) ||
            !Enum.IsDefined(status))
            return ServiceResult.Failure("Trạng thái xử lý đề cử không hợp lệ.");
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin || admin.CompanyId != command.CompanyId)
            return ServiceResult.Forbidden();
        if (!await _db.Companies.AnyAsync(item =>
                item.Id == command.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var nomination = await _db.StudentNominations.SingleOrDefaultAsync(item =>
            item.Id == command.NominationId &&
            item.TargetCompanyId == command.CompanyId, ct);
        if (nomination is null) return ServiceResult.NotFound("Không tìm thấy đề cử.");
        var result = nomination.Decide(status, command.Request.Reason);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(status == StudentNominationStatus.InterviewInvited
            ? "Đã mời học viên phỏng vấn."
            : "Đã từ chối đề cử.");
    }

    private async Task<ServiceResult<StudentNominationListDto>> ToNominationList(
        IReadOnlyCollection<StudentNomination> nominations,
        CancellationToken ct)
    {
        var studentIds = nominations.Select(item => item.StudentId).Distinct().ToArray();
        var schoolIds = nominations.Select(item => item.SchoolId).Distinct().ToArray();
        var companyIds = nominations.Where(item => item.TargetCompanyId.HasValue)
            .Select(item => item.TargetCompanyId!.Value).Distinct().ToArray();
        var students = await _db.Students.AsNoTracking().Include(item => item.Profile)
            .Where(item => studentIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, ct);
        var schools = await _db.Schools.AsNoTracking().Where(item => schoolIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var companies = await _db.Companies.AsNoTracking().Where(item => companyIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var dto = nominations.Select(item => new StudentNominationDto(
            item.Id,
            item.SchoolId,
            schools.TryGetValue(item.SchoolId, out var school) ? school.SchoolName : string.Empty,
            item.StudentId,
            students.TryGetValue(item.StudentId, out var student)
                ? $"{student.Profile.FirstName} {student.Profile.LastName}".Trim()
                : string.Empty,
            item.StudentId.ToString("N")[..8],
            item.TeacherId,
            item.TargetCompanyId,
            item.TargetCompanyId.HasValue && companies.TryGetValue(item.TargetCompanyId.Value, out var company)
                ? company.CompanyName
                : null,
            item.TargetPosition,
            item.Skills,
            item.Achievement,
            item.Source.ToString(),
            item.WorkflowStatus.ToString(),
            item.DecisionReason,
            item.StudentConsentConfirmed,
            item.CreatedAtUtc)).ToArray();
        return ServiceResult<StudentNominationListDto>.Success(new StudentNominationListDto(dto));
    }

    private async Task<Account?> CurrentAccount(CancellationToken ct)
    {
        var id = _session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    private async Task<bool> CanManageSchool(Account? account, Guid schoolId, CancellationToken ct) =>
        account switch
        {
            AdminSchool admin => admin.SchoolId == schoolId &&
                                 await _db.Schools.AnyAsync(item =>
                                     item.Id == schoolId && item.IsVerified &&
                                     item.Status == EntityStatus.Active, ct),
            Teacher teacher => teacher.IsActive && teacher.SchoolId == schoolId,
            _ => false
        };
}

public sealed class CompanyCollaborationRequestHandlers :
    IRequestHandler<CreateCompanyCollaborationRequestCommand, ServiceResult<Guid>>,
    IRequestHandler<ListCompanyCollaborationRequestsQuery, ServiceResult<CompanyCollaborationRequestListDto>>,
    IRequestHandler<DecideCompanyCollaborationRequestCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CompanyCollaborationRequestHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<Guid>> Handle(
        CreateCompanyCollaborationRequestCommand command,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany sender)
            return ServiceResult<Guid>.Forbidden();
        if (!await _db.Companies.AnyAsync(item =>
                item.Id == sender.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<Guid>.Forbidden();
        if (sender.CompanyId == command.RecipientCompanyId)
            return ServiceResult<Guid>.Failure("Không thể gửi yêu cầu hợp tác cho chính công ty.");
        var recipient = await _db.Companies.SingleOrDefaultAsync(item =>
            item.Id == command.RecipientCompanyId &&
            item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (recipient is null) return ServiceResult<Guid>.NotFound("Không tìm thấy công ty nhận yêu cầu.");
        if (!Enum.TryParse<CompanyCollaborationType>(command.Request.Type, true, out var type) ||
            !Enum.IsDefined(type))
            return ServiceResult<Guid>.Failure("Loại yêu cầu hợp tác không hợp lệ.");
        if (type == CompanyCollaborationType.ProjectInvitation)
        {
            if (!command.Request.ProjectId.HasValue ||
                !await _db.Projects.AnyAsync(item =>
                    item.Id == command.Request.ProjectId.Value &&
                    item.OwningEntityId == sender.CompanyId &&
                    item.SourceType == ProjectSourceType.Company &&
                    item.ProjectStatus == ProjectStatus.InProgress, ct))
                return ServiceResult<Guid>.Failure("Lời mời phải liên kết tới dự án đang thực hiện của công ty gửi.");
        }
        else if (command.Request.ProjectId.HasValue)
        {
            return ServiceResult<Guid>.Failure("Yêu cầu bên ngoài không được gắn với dự án nội bộ.");
        }

        var result = CompanyCollaborationRequest.Create(
            sender.CompanyId,
            recipient.Id,
            command.Request.ProjectId,
            type,
            command.Request.Title,
            command.Request.Description);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.CompanyCollaborationRequests.Add(result.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã gửi yêu cầu hợp tác.");
    }

    public async Task<ServiceResult<CompanyCollaborationRequestListDto>> Handle(
        ListCompanyCollaborationRequestsQuery query,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin && actor is not Staff)
            return ServiceResult<CompanyCollaborationRequestListDto>.Forbidden();
        if ((actor is AdminCompany companyAdmin && companyAdmin.CompanyId != query.CompanyId) ||
            (actor is Staff staff &&
             (!staff.IsActive || staff.CompanyId != query.CompanyId)))
            return ServiceResult<CompanyCollaborationRequestListDto>.Forbidden();
        var requests = await _db.CompanyCollaborationRequests.AsNoTracking()
            .Where(item => item.RecipientCompanyId == query.CompanyId)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(ct);
        var senderIds = requests.Select(item => item.SenderCompanyId).Distinct().ToArray();
        var senders = await _db.Companies.AsNoTracking().Where(item => senderIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var items = requests.Select(item => new CompanyCollaborationRequestDto(
            item.Id,
            item.SenderCompanyId,
            senders.TryGetValue(item.SenderCompanyId, out var senderCompany)
                ? senderCompany.CompanyName
                : string.Empty,
            item.RecipientCompanyId,
            item.ProjectId,
            item.Type.ToString(),
            item.Title,
            item.Description,
            item.WorkflowStatus.ToString(),
            item.DecisionReason,
            item.CreatedAtUtc)).ToArray();
        return ServiceResult<CompanyCollaborationRequestListDto>.Success(
            new CompanyCollaborationRequestListDto(items));
    }

    public async Task<ServiceResult> Handle(
        DecideCompanyCollaborationRequestCommand command,
        CancellationToken ct)
    {
        if (!Enum.TryParse<CompanyCollaborationStatus>(command.Request.Status, true, out var status) ||
            status is not (CompanyCollaborationStatus.Accepted or CompanyCollaborationStatus.Rejected))
            return ServiceResult.Failure("Quyết định yêu cầu hợp tác không hợp lệ.");
        var actor = await CurrentAccount(ct);
        if (actor is not AdminCompany admin || admin.CompanyId != command.CompanyId)
            return ServiceResult.Forbidden();
        if (!await _db.Companies.AnyAsync(item =>
                item.Id == command.CompanyId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var request = await _db.CompanyCollaborationRequests.SingleOrDefaultAsync(item =>
            item.Id == command.RequestId && item.RecipientCompanyId == command.CompanyId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu hợp tác.");
        var result = request.Decide(status, command.Request.Reason);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(status == CompanyCollaborationStatus.Accepted
            ? "Đã chấp nhận yêu cầu hợp tác."
            : "Đã từ chối yêu cầu hợp tác.");
    }

    private async Task<Account?> CurrentAccount(CancellationToken ct)
    {
        var id = _session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }
}
