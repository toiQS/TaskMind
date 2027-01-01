using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Education;

public sealed class EducationAssessmentHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<CreateSchoolExamCommand, ServiceResult<SchoolExamResult>>,
    IRequestHandler<SubmitSchoolExamCommand, ServiceResult>,
    IRequestHandler<GradeSchoolSubmissionCommand, ServiceResult>,
    IRequestHandler<FinishClassRoomCommand, ServiceResult>,
    IRequestHandler<SetSchoolProjectDeadlineCommand, ServiceResult>,
    IRequestHandler<SubmitSchoolProjectCommand, ServiceResult>,
    IRequestHandler<GradeSchoolProjectCommand, ServiceResult>
{
    public async Task<ServiceResult<SchoolExamResult>> Handle(CreateSchoolExamCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<SchoolExamResult>.Unauthorized();
        var room = await LoadClassRoom(command.ClassRoomId, ct);
        if (room is null) return ServiceResult<SchoolExamResult>.NotFound("Không tìm thấy lớp học phần.");
        var request = command.Request;
        var result = room.CreateExam(userId, request.Name, request.Weight,
            request.DueAtUtc.UtcDateTime, request.LocalPath, request.StoragePath);
        if (!result.IsSuccess)
            return EducationSupport.Map(result, exam => new SchoolExamResult(exam.Id, exam.ClassRoomId,
                exam.Name, exam.Weight, EducationSupport.ToOffset(exam.DueAtUtc)));
        await db.SaveChangesAsync(ct);
        var created = result.Data!;
        return ServiceResult<SchoolExamResult>.Success(new(created.Id, created.ClassRoomId, created.Name,
            created.Weight, EducationSupport.ToOffset(created.DueAtUtc)));
    }

    public async Task<ServiceResult> Handle(SubmitSchoolExamCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var room = await LoadClassRoom(command.ClassRoomId, ct);
        if (room is null) return ServiceResult.NotFound("Không tìm thấy lớp học phần.");
        var request = command.Request;
        var result = room.Submit(userId, command.ExamId, request.LocalPath,
            request.StoragePath, DateTime.UtcNow);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(GradeSchoolSubmissionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var roomId = await db.StorageSubmits.Where(s => s.Id == command.SubmissionId)
            .Join(db.StorageExams, submit => submit.ExamId, exam => exam.Id,
                (submit, exam) => (Guid?)exam.ClassRoomId)
            .SingleOrDefaultAsync(ct);
        if (roomId is null) return ServiceResult.NotFound("Không tìm thấy bài nộp.");
        var room = await LoadClassRoom(roomId.Value, ct);
        if (room is null) return ServiceResult.NotFound("Không tìm thấy lớp học phần.");
        var result = room.GradeSubmit(userId, command.SubmissionId, command.Point);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(FinishClassRoomCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var room = await LoadClassRoom(command.ClassRoomId, ct);
        if (room is null) return ServiceResult.NotFound("Không tìm thấy lớp học phần.");
        var result = room.Finish(userId, DateTime.UtcNow);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(SetSchoolProjectDeadlineCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var room = await LoadClassRoom(command.ClassRoomId, ct);
        if (room is null) return ServiceResult.NotFound("Không tìm thấy lớp học phần.");
        var result = room.SetProjectDeadline(userId, command.DueAtUtc.UtcDateTime);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(SubmitSchoolProjectCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var room = await LoadClassRoom(command.ClassRoomId, ct);
        if (room is null) return ServiceResult.NotFound("Không tìm thấy lớp học phần.");
        var result = room.SubmitProject(userId, command.Request.SourcePath, DateTime.UtcNow);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(GradeSchoolProjectCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var room = await LoadClassRoom(command.ClassRoomId, ct);
        if (room is null) return ServiceResult.NotFound("Không tìm thấy lớp học phần.");
        var result = room.GradeProject(userId, command.ProjectId, command.Point);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    private Task<ClassRoom?> LoadClassRoom(Guid id, CancellationToken ct) =>
        db.ClassRooms
            .Include(r => r.Subject).ThenInclude(s => s.SchoolDepartment).ThenInclude(d => d.School)
                .ThenInclude(s => s.Members)
            .Include(r => r.Subject).ThenInclude(s => s.Skill).ThenInclude(s => s.ParentSkill)
            .Include(r => r.Subject).ThenInclude(s => s.Prerequisites).ThenInclude(p => p.RequiredSubject)
            .Include(r => r.Lecturer).ThenInclude(m => m.SchoolMember)
            .Include(r => r.Students).ThenInclude(m => m.ClassManagementMember).ThenInclude(m => m.SchoolMember)
            .Include(r => r.Students).ThenInclude(m => m.ClassManagementMember).ThenInclude(m => m.Transcript)
                .ThenInclude(t => t.SubTables).ThenInclude(t => t.Rows)
            .Include(r => r.Exams)
            .Include(r => r.Submits)
            .Include(r => r.Projects).ThenInclude(p => p.Project)
            .AsSplitQuery()
            .SingleOrDefaultAsync(r => r.Id == id, ct);
}
