using MediatR;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Education;

/// <summary>A school that the authenticated user belongs to.</summary>
public sealed record SchoolSummaryResult(Guid Id, string Name, string Field, SchoolRole Role);

/// <summary>School information visible to an active school member.</summary>
public sealed record SchoolInformationResult(
    Guid Id, string Name, string Field, string Email, string Phone, string Street, string City, string Country);

/// <summary>An active school membership and its linked user profile.</summary>
public sealed record SchoolMemberResult(
    Guid Id, Guid UserId, string Email, string FirstName, string LastName, string NickName,
    SchoolRole Role, EntityStatus UserStatus, DateTimeOffset JoinedAt);

/// <summary>A department and its education resources.</summary>
public sealed record EducationDepartmentResult(
    Guid Id, Guid SchoolId, string Name, bool IsInformationTechnology,
    int SubjectCount, int AdministrativeClassCount, int ClassRoomCount);

/// <summary>A subject associated with an approved skill.</summary>
public sealed record SchoolSubjectResult(
    Guid Id, Guid DepartmentId, string Name, string Description, Guid SkillId,
    string SkillName, SkillLevel TargetLevel, bool IsOpen,
    IReadOnlyList<Guid> PrerequisiteSubjectIds);

/// <summary>An administrative class and its assigned adviser.</summary>
public sealed record AdministrativeClassResult(
    Guid Id, Guid DepartmentId, string Name, int AcademicYear, Guid AdviserDepartmentMemberId,
    int StudentCount);

/// <summary>A department employee eligible to advise or teach.</summary>
public sealed record DepartmentStaffResult(Guid Id, Guid UserId, string Email, JobTitle Title);

/// <summary>A subject offering with its lecturer and enrolled student count.</summary>
public sealed record ClassRoomResult(
    Guid Id, Guid DepartmentId, Guid SubjectId, string SubjectName, string Name,
    int ProjectWeight, bool IsFinished, DateTimeOffset? ProjectDueAtUtc,
    Guid LecturerDepartmentMemberId, int StudentCount);

/// <summary>An exam configured for a class room.</summary>
public sealed record SchoolExamResult(
    Guid Id, Guid ClassRoomId, string Name, int Weight, DateTimeOffset DueAtUtc);

/// <summary>A student's exam submission.</summary>
public sealed record SchoolSubmissionResult(
    Guid Id, Guid ExamId, Guid StudentUserId, string StoragePath,
    DateTimeOffset SubmittedAtUtc, double? Point);

/// <summary>A transcript row representing one completed class room.</summary>
public sealed record TranscriptRowResult(
    Guid SubjectId, string SubjectName, Guid ClassRoomId, string ClassRoomName,
    double Point, RatingExam Rating, bool IsPassed, bool IsSkillApplied,
    IReadOnlyList<TranscriptAssessmentResult> Assessments);

/// <summary>An exam or project score recorded in a transcript.</summary>
public sealed record TranscriptAssessmentResult(
    string Name, double Point, int Weight, RatingExam Rating);

/// <summary>A student's transcript and passed-subject average.</summary>
public sealed record AcademicTranscriptResult(
    Guid StudentUserId, IReadOnlyList<TranscriptRowResult> Results, double? Average);

/// <summary>A project submission and grade for an IT class room.</summary>
public sealed record SchoolProjectResult(
    Guid Id, Guid StudentUserId, DateTimeOffset? SubmittedAtUtc, double? Point);

/// <summary>Outcome of a school management action.</summary>
public sealed record EducationOperationResult(Guid Id, string Status, string Message);

/// <summary>Payload for creating a department.</summary>
public sealed record CreateSchoolDepartmentRequest(string Name, bool IsInformationTechnology);

/// <summary>Payload for creating a subject.</summary>
public sealed record CreateSchoolSubjectRequest(
    string Name, string Description, Guid SkillId, SkillLevel TargetLevel);

/// <summary>Payload for changing a subject's enrollment state.</summary>
public sealed record SetSubjectOpenRequest(bool IsOpen);

/// <summary>Payload naming a prerequisite subject.</summary>
public sealed record SubjectPrerequisiteRequest(Guid RequiredSubjectId);

/// <summary>Payload for opening an administrative class.</summary>
public sealed record CreateAdministrativeClassRequest(
    string Name, int AcademicYear, Guid AdviserDepartmentMemberId);

/// <summary>Payload for adding a school member to an administrative class.</summary>
public sealed record AddAdministrativeClassStudentRequest(Guid StudentUserId);

/// <summary>Payload for opening a subject class room.</summary>
public sealed record CreateClassRoomRequest(
    Guid SubjectId, string Name, Guid LecturerDepartmentMemberId, int ProjectWeight);

/// <summary>Payload for enrolling a student in a class room.</summary>
public sealed record EnrollClassRoomStudentRequest(Guid StudentUserId);

/// <summary>Payload for assigning a different adviser or lecturer.</summary>
public sealed record ChangeDepartmentAssignmentRequest(Guid DepartmentMemberId);

/// <summary>Payload for adding a member to a school.</summary>
public sealed record AddSchoolMemberRequest(Guid UserId, SchoolRole Role);

/// <summary>Payload for adding a staff member to a department.</summary>
public sealed record AddDepartmentStaffRequest(Guid UserId, JobTitle Title);

/// <summary>Payload for creating an exam and linking its stored file.</summary>
public sealed record CreateSchoolExamRequest(
    string Name, int Weight, DateTimeOffset DueAtUtc, string LocalPath, string StoragePath);

/// <summary>Payload for submitting an exam file.</summary>
public sealed record SubmitSchoolExamRequest(string LocalPath, string StoragePath);

/// <summary>Payload for grading an exam submission.</summary>
public sealed record GradeSchoolSubmissionRequest(double Point);

/// <summary>Payload for setting the class project submission deadline.</summary>
public sealed record SetSchoolProjectDeadlineRequest(DateTimeOffset DueAtUtc);

/// <summary>Payload for submitting project source.</summary>
public sealed record SubmitSchoolProjectRequest(string SourcePath);

/// <summary>Payload for grading a submitted project.</summary>
public sealed record GradeSchoolProjectRequest(double Point);

public sealed record ListMySchoolsQuery : IRequest<ServiceResult<IReadOnlyList<SchoolSummaryResult>>>;
public sealed record GetSchoolInformationQuery(Guid SchoolId) : IRequest<ServiceResult<SchoolInformationResult>>;
public sealed record ListSchoolMembersQuery(Guid SchoolId) : IRequest<ServiceResult<IReadOnlyList<SchoolMemberResult>>>;
public sealed record ListSchoolDepartmentsQuery(Guid SchoolId) : IRequest<ServiceResult<IReadOnlyList<EducationDepartmentResult>>>;
public sealed record ListDepartmentStaffQuery(Guid DepartmentId) : IRequest<ServiceResult<IReadOnlyList<DepartmentStaffResult>>>;
public sealed record ListDepartmentSubjectsQuery(Guid DepartmentId) : IRequest<ServiceResult<IReadOnlyList<SchoolSubjectResult>>>;
public sealed record ListAdministrativeClassesQuery(Guid DepartmentId) : IRequest<ServiceResult<IReadOnlyList<AdministrativeClassResult>>>;
public sealed record ListDepartmentClassRoomsQuery(Guid DepartmentId) : IRequest<ServiceResult<IReadOnlyList<ClassRoomResult>>>;
public sealed record ListClassRoomExamsQuery(Guid ClassRoomId) : IRequest<ServiceResult<IReadOnlyList<SchoolExamResult>>>;
public sealed record ListClassRoomSubmissionsQuery(Guid ClassRoomId, Guid ExamId) : IRequest<ServiceResult<IReadOnlyList<SchoolSubmissionResult>>>;
public sealed record GetMyAcademicTranscriptQuery : IRequest<ServiceResult<IReadOnlyList<AcademicTranscriptResult>>>;
public sealed record GetStudentAcademicTranscriptQuery(Guid StudentUserId) : IRequest<ServiceResult<IReadOnlyList<AcademicTranscriptResult>>>;
public sealed record ListClassRoomProjectsQuery(Guid ClassRoomId) : IRequest<ServiceResult<IReadOnlyList<SchoolProjectResult>>>;

public sealed record CreateSchoolDepartmentCommand(Guid SchoolId, CreateSchoolDepartmentRequest Request) : IRequest<ServiceResult<EducationDepartmentResult>>;
public sealed record AddSchoolMemberCommand(Guid SchoolId, AddSchoolMemberRequest Request) : IRequest<ServiceResult>;
public sealed record RemoveSchoolMemberCommand(Guid SchoolId, Guid UserId) : IRequest<ServiceResult>;
public sealed record AddDepartmentStaffCommand(Guid DepartmentId, AddDepartmentStaffRequest Request) : IRequest<ServiceResult>;
public sealed record CreateSchoolSubjectCommand(Guid DepartmentId, CreateSchoolSubjectRequest Request) : IRequest<ServiceResult<SchoolSubjectResult>>;
public sealed record SetSchoolSubjectOpenCommand(Guid DepartmentId, Guid SubjectId, bool IsOpen) : IRequest<ServiceResult>;
public sealed record AddSubjectPrerequisiteCommand(Guid DepartmentId, Guid SubjectId, Guid RequiredSubjectId) : IRequest<ServiceResult>;
public sealed record RemoveSubjectPrerequisiteCommand(Guid DepartmentId, Guid SubjectId, Guid RequiredSubjectId) : IRequest<ServiceResult>;
public sealed record CreateAdministrativeClassCommand(Guid DepartmentId, CreateAdministrativeClassRequest Request) : IRequest<ServiceResult<AdministrativeClassResult>>;
public sealed record AddAdministrativeClassStudentCommand(Guid DepartmentId, Guid ClassId, Guid StudentUserId) : IRequest<ServiceResult>;
public sealed record ChangeAdministrativeClassAdviserCommand(Guid DepartmentId, Guid ClassId, Guid DepartmentMemberId) : IRequest<ServiceResult>;
public sealed record CreateClassRoomCommand(Guid DepartmentId, CreateClassRoomRequest Request) : IRequest<ServiceResult<ClassRoomResult>>;
public sealed record EnrollClassRoomStudentCommand(Guid DepartmentId, Guid ClassRoomId, Guid StudentUserId) : IRequest<ServiceResult>;
public sealed record ChangeClassRoomLecturerCommand(Guid DepartmentId, Guid ClassRoomId, Guid DepartmentMemberId) : IRequest<ServiceResult>;
public sealed record CreateSchoolExamCommand(Guid ClassRoomId, CreateSchoolExamRequest Request) : IRequest<ServiceResult<SchoolExamResult>>;
public sealed record SubmitSchoolExamCommand(Guid ClassRoomId, Guid ExamId, SubmitSchoolExamRequest Request) : IRequest<ServiceResult>;
public sealed record GradeSchoolSubmissionCommand(Guid SubmissionId, double Point) : IRequest<ServiceResult>;
public sealed record FinishClassRoomCommand(Guid ClassRoomId) : IRequest<ServiceResult>;
public sealed record SetSchoolProjectDeadlineCommand(Guid ClassRoomId, DateTimeOffset DueAtUtc) : IRequest<ServiceResult>;
public sealed record SubmitSchoolProjectCommand(Guid ClassRoomId, SubmitSchoolProjectRequest Request) : IRequest<ServiceResult>;
public sealed record GradeSchoolProjectCommand(Guid ClassRoomId, Guid ProjectId, double Point) : IRequest<ServiceResult>;
