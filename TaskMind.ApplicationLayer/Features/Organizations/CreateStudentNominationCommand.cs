using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to create a student nomination.</summary>
public sealed record CreateStudentNominationCommand(
    Guid SchoolId,
    CreateStudentNominationRequest Request)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles student nomination workflows.</summary>
public sealed partial class StudentNominationHandlers : IRequestHandler<CreateStudentNominationCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to create a student nomination.</summary>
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
}
