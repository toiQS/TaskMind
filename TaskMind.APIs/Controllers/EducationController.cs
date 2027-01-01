using MediatR;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayers.Features.Services.Education;

namespace TaskMind.APIs.Controllers;

/// <summary>School departments, subjects, classes, exams and transcripts.</summary>
public sealed class EducationController(IMediator mediator) : ApiScaffoldControllerBase(mediator)
{
    /// <summary>Lists the schools to which the current user belongs.</summary>
    [HttpGet("me/schools")]
    [EndpointSummary("List my schools")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<SchoolSummaryResult>>>> ListMySchools(
        CancellationToken cancellationToken)
    {
        return await Execute(new ListMySchoolsQuery(), result => result, cancellationToken);
    }

    /// <summary>Returns school information for an active school member.</summary>
    [HttpGet("schools/{schoolId:guid}/information")]
    [EndpointSummary("Get school information")]
    public async Task<ActionResult<ApiResult<SchoolInformationResult>>> GetSchoolInformation(
        Guid schoolId, CancellationToken cancellationToken)
    {
        return await Execute(new GetSchoolInformationQuery(schoolId), result => result, cancellationToken);
    }

    /// <summary>Lists departments in a school.</summary>
    [HttpGet("schools/{schoolId:guid}/departments")]
    [EndpointSummary("List school departments")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<EducationDepartmentResult>>>> ListDepartments(
        Guid schoolId, CancellationToken cancellationToken)
    {
        return await Execute(new ListSchoolDepartmentsQuery(schoolId), result => result, cancellationToken);
    }

    /// <summary>Creates a department in a school.</summary>
    [HttpPost("schools/{schoolId:guid}/departments")]
    [EndpointSummary("Create school department")]
    public async Task<ActionResult<ApiResult<EducationDepartmentResult>>> CreateDepartment(
        Guid schoolId, [FromBody] CreateSchoolDepartmentRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new CreateSchoolDepartmentCommand(schoolId, request), result => result, cancellationToken);
    }

    /// <summary>Lists school members and their linked user profiles for school administrators.</summary>
    [HttpGet("schools/{schoolId:guid}/members")]
    [EndpointSummary("List school members")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<SchoolMemberResult>>>> ListSchoolMembers(
        Guid schoolId, CancellationToken cancellationToken)
    {
        return await Execute(new ListSchoolMembersQuery(schoolId), result => result, cancellationToken);
    }

    /// <summary>Adds a school member. Only a school administrator can manage membership.</summary>
    [HttpPost("schools/{schoolId:guid}/members")]
    [EndpointSummary("Add school member")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> AddSchoolMember(
        Guid schoolId, [FromBody] AddSchoolMemberRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new AddSchoolMemberCommand(schoolId, request),
            (success, message) => new EducationOperationResult(request.UserId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Removes a school member, subject to outstanding class responsibilities.</summary>
    [HttpDelete("schools/{schoolId:guid}/members/{userId:guid}")]
    [EndpointSummary("Remove school member")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> RemoveSchoolMember(
        Guid schoolId, Guid userId, CancellationToken cancellationToken)
    {
        return await Execute(new RemoveSchoolMemberCommand(schoolId, userId),
            (success, message) => new EducationOperationResult(userId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Lists active department staff.</summary>
    [HttpGet("departments/{departmentId:guid}/staff")]
    [EndpointSummary("List department staff")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<DepartmentStaffResult>>>> ListDepartmentStaff(
        Guid departmentId, CancellationToken cancellationToken)
    {
        return await Execute(new ListDepartmentStaffQuery(departmentId), result => result, cancellationToken);
    }

    /// <summary>Adds a school employee to a department.</summary>
    [HttpPost("departments/{departmentId:guid}/staff")]
    [EndpointSummary("Add department staff")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> AddDepartmentStaff(
        Guid departmentId, [FromBody] AddDepartmentStaffRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new AddDepartmentStaffCommand(departmentId, request),
            (success, message) => new EducationOperationResult(request.UserId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Lists subjects and their prerequisites in a department.</summary>
    [HttpGet("departments/{departmentId:guid}/subjects")]
    [EndpointSummary("List department subjects")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<SchoolSubjectResult>>>> ListSubjects(
        Guid departmentId, CancellationToken cancellationToken)
    {
        return await Execute(new ListDepartmentSubjectsQuery(departmentId), result => result, cancellationToken);
    }

    /// <summary>Creates a subject linked to an approved skill.</summary>
    [HttpPost("departments/{departmentId:guid}/subjects")]
    [EndpointSummary("Create subject")]
    public async Task<ActionResult<ApiResult<SchoolSubjectResult>>> CreateSubject(
        Guid departmentId, [FromBody] CreateSchoolSubjectRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new CreateSchoolSubjectCommand(departmentId, request), result => result, cancellationToken);
    }

    /// <summary>Opens or closes student enrollment for a subject.</summary>
    [HttpPatch("departments/{departmentId:guid}/subjects/{subjectId:guid}/availability")]
    [EndpointSummary("Set subject availability")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> SetSubjectAvailability(
        Guid departmentId, Guid subjectId, [FromBody] SetSubjectOpenRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new SetSchoolSubjectOpenCommand(departmentId, subjectId, request.IsOpen),
            (success, message) => new EducationOperationResult(subjectId,
                request.IsOpen ? "open" : "closed", message), cancellationToken);
    }

    /// <summary>Adds a prerequisite to a subject.</summary>
    [HttpPost("departments/{departmentId:guid}/subjects/{subjectId:guid}/prerequisites")]
    [EndpointSummary("Add subject prerequisite")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> AddSubjectPrerequisite(
        Guid departmentId, Guid subjectId, [FromBody] SubjectPrerequisiteRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new AddSubjectPrerequisiteCommand(departmentId, subjectId, request.RequiredSubjectId),
            (success, message) => new EducationOperationResult(subjectId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Removes a prerequisite from a subject.</summary>
    [HttpDelete("departments/{departmentId:guid}/subjects/{subjectId:guid}/prerequisites/{requiredSubjectId:guid}")]
    [EndpointSummary("Remove subject prerequisite")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> RemoveSubjectPrerequisite(
        Guid departmentId, Guid subjectId, Guid requiredSubjectId, CancellationToken cancellationToken)
    {
        return await Execute(new RemoveSubjectPrerequisiteCommand(departmentId, subjectId, requiredSubjectId),
            (success, message) => new EducationOperationResult(subjectId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Lists administrative classes within a department.</summary>
    [HttpGet("departments/{departmentId:guid}/administrative-classes")]
    [EndpointSummary("List administrative classes")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<AdministrativeClassResult>>>> ListAdministrativeClasses(
        Guid departmentId, CancellationToken cancellationToken)
    {
        return await Execute(new ListAdministrativeClassesQuery(departmentId), result => result, cancellationToken);
    }

    /// <summary>Creates an administrative class with its adviser.</summary>
    [HttpPost("departments/{departmentId:guid}/administrative-classes")]
    [EndpointSummary("Create administrative class")]
    public async Task<ActionResult<ApiResult<AdministrativeClassResult>>> CreateAdministrativeClass(
        Guid departmentId, [FromBody] CreateAdministrativeClassRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new CreateAdministrativeClassCommand(departmentId, request), result => result, cancellationToken);
    }

    /// <summary>Adds a school student to an administrative class and creates their transcript.</summary>
    [HttpPost("departments/{departmentId:guid}/administrative-classes/{classId:guid}/students")]
    [EndpointSummary("Add administrative class student")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> AddAdministrativeClassStudent(
        Guid departmentId, Guid classId, [FromBody] AddAdministrativeClassStudentRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new AddAdministrativeClassStudentCommand(departmentId, classId, request.StudentUserId),
            (success, message) => new EducationOperationResult(request.StudentUserId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Changes an administrative class adviser.</summary>
    [HttpPut("departments/{departmentId:guid}/administrative-classes/{classId:guid}/adviser")]
    [EndpointSummary("Change class adviser")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> ChangeAdministrativeClassAdviser(
        Guid departmentId, Guid classId, [FromBody] ChangeDepartmentAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new ChangeAdministrativeClassAdviserCommand(departmentId, classId, request.DepartmentMemberId),
            (success, message) => new EducationOperationResult(classId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Lists subject class rooms within a department.</summary>
    [HttpGet("departments/{departmentId:guid}/class-rooms")]
    [EndpointSummary("List class rooms")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<ClassRoomResult>>>> ListClassRooms(
        Guid departmentId, CancellationToken cancellationToken)
    {
        return await Execute(new ListDepartmentClassRoomsQuery(departmentId), result => result, cancellationToken);
    }

    /// <summary>Opens a class room for an available subject.</summary>
    [HttpPost("departments/{departmentId:guid}/class-rooms")]
    [EndpointSummary("Open class room")]
    public async Task<ActionResult<ApiResult<ClassRoomResult>>> CreateClassRoom(
        Guid departmentId, [FromBody] CreateClassRoomRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new CreateClassRoomCommand(departmentId, request), result => result, cancellationToken);
    }

    /// <summary>Enrolls an administrative-class student in a subject class room.</summary>
    [HttpPost("departments/{departmentId:guid}/class-rooms/{classRoomId:guid}/students")]
    [EndpointSummary("Enroll class room student")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> EnrollClassRoomStudent(
        Guid departmentId, Guid classRoomId, [FromBody] EnrollClassRoomStudentRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new EnrollClassRoomStudentCommand(departmentId, classRoomId, request.StudentUserId),
            (success, message) => new EducationOperationResult(request.StudentUserId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Changes a class room lecturer.</summary>
    [HttpPut("departments/{departmentId:guid}/class-rooms/{classRoomId:guid}/lecturer")]
    [EndpointSummary("Change class room lecturer")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> ChangeClassRoomLecturer(
        Guid departmentId, Guid classRoomId, [FromBody] ChangeDepartmentAssignmentRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new ChangeClassRoomLecturerCommand(departmentId, classRoomId, request.DepartmentMemberId),
            (success, message) => new EducationOperationResult(classRoomId,
                success ? "success" : "failed", message), cancellationToken);
    }

    /// <summary>Lists class room exams to enrolled students and school staff.</summary>
    [HttpGet("class-rooms/{classRoomId:guid}/exams")]
    [EndpointSummary("List class room exams")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<SchoolExamResult>>>> ListClassRoomExams(
        Guid classRoomId, CancellationToken cancellationToken)
    {
        return await Execute(new ListClassRoomExamsQuery(classRoomId), result => result, cancellationToken);
    }

    /// <summary>Creates an exam for a class room.</summary>
    [HttpPost("class-rooms/{classRoomId:guid}/exams")]
    [EndpointSummary("Create class room exam")]
    public async Task<ActionResult<ApiResult<SchoolExamResult>>> CreateExam(
        Guid classRoomId, [FromBody] CreateSchoolExamRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new CreateSchoolExamCommand(classRoomId, request), result => result, cancellationToken);
    }

    /// <summary>Submits or replaces the current student's exam submission.</summary>
    [HttpPost("class-rooms/{classRoomId:guid}/exams/{examId:guid}/submission")]
    [EndpointSummary("Submit exam")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> SubmitExam(
        Guid classRoomId, Guid examId, [FromBody] SubmitSchoolExamRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new SubmitSchoolExamCommand(classRoomId, examId, request),
            (success, message) => new EducationOperationResult(examId,
                success ? "submitted" : "failed", message), cancellationToken);
    }

    /// <summary>Lists exam submissions for its lecturer or a school administrator.</summary>
    [HttpGet("class-rooms/{classRoomId:guid}/exams/{examId:guid}/submissions")]
    [EndpointSummary("List exam submissions")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<SchoolSubmissionResult>>>> ListSubmissions(
        Guid classRoomId, Guid examId, CancellationToken cancellationToken)
    {
        return await Execute(new ListClassRoomSubmissionsQuery(classRoomId, examId), result => result, cancellationToken);
    }

    /// <summary>Grades a submission. The domain restricts grading to the assigned lecturer.</summary>
    [HttpPatch("submissions/{submissionId:guid}/grade")]
    [EndpointSummary("Grade exam submission")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> GradeSubmission(
        Guid submissionId, [FromBody] GradeSchoolSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new GradeSchoolSubmissionCommand(submissionId, request.Point),
            (success, message) => new EducationOperationResult(submissionId,
                success ? "graded" : "failed", message), cancellationToken);
    }

    /// <summary>Finishes a class room and records its weighted grades on student transcripts.</summary>
    [HttpPost("class-rooms/{classRoomId:guid}/finish")]
    [EndpointSummary("Finish class room")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> FinishClassRoom(
        Guid classRoomId, CancellationToken cancellationToken)
    {
        return await Execute(new FinishClassRoomCommand(classRoomId),
            (success, message) => new EducationOperationResult(classRoomId,
                success ? "finished" : "failed", message), cancellationToken);
    }

    /// <summary>Sets the project submission deadline for an IT class room.</summary>
    [HttpPut("class-rooms/{classRoomId:guid}/project-deadline")]
    [EndpointSummary("Set project deadline")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> SetProjectDeadline(
        Guid classRoomId, [FromBody] SetSchoolProjectDeadlineRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new SetSchoolProjectDeadlineCommand(classRoomId, request.DueAtUtc),
            (success, message) => new EducationOperationResult(classRoomId,
                success ? "updated" : "failed", message), cancellationToken);
    }

    /// <summary>Submits project source for the current student.</summary>
    [HttpPost("class-rooms/{classRoomId:guid}/project-submission")]
    [EndpointSummary("Submit class project")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> SubmitProject(
        Guid classRoomId, [FromBody] SubmitSchoolProjectRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new SubmitSchoolProjectCommand(classRoomId, request),
            (success, message) => new EducationOperationResult(classRoomId,
                success ? "submitted" : "failed", message), cancellationToken);
    }

    /// <summary>Lists class project submissions for its lecturer or a school administrator.</summary>
    [HttpGet("class-rooms/{classRoomId:guid}/projects")]
    [EndpointSummary("List class project submissions")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<SchoolProjectResult>>>> ListProjects(
        Guid classRoomId, CancellationToken cancellationToken)
    {
        return await Execute(new ListClassRoomProjectsQuery(classRoomId), result => result, cancellationToken);
    }

    /// <summary>Grades a submitted class project.</summary>
    [HttpPatch("class-rooms/{classRoomId:guid}/projects/{projectId:guid}/grade")]
    [EndpointSummary("Grade class project")]
    public async Task<ActionResult<ApiResult<EducationOperationResult>>> GradeProject(
        Guid classRoomId, Guid projectId, [FromBody] GradeSchoolProjectRequest request,
        CancellationToken cancellationToken)
    {
        return await Execute(new GradeSchoolProjectCommand(classRoomId, projectId, request.Point),
            (success, message) => new EducationOperationResult(projectId,
                success ? "graded" : "failed", message), cancellationToken);
    }

    /// <summary>Returns the current user's academic transcripts.</summary>
    [HttpGet("me/transcripts")]
    [EndpointSummary("Get my transcripts")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<AcademicTranscriptResult>>>> GetMyTranscripts(
        CancellationToken cancellationToken)
    {
        return await Execute(new GetMyAcademicTranscriptQuery(), result => result, cancellationToken);
    }

    /// <summary>Returns a student's transcript to that student, a school administrator or their adviser.</summary>
    [HttpGet("students/{studentUserId:guid}/transcripts")]
    [EndpointSummary("Get student transcript")]
    public async Task<ActionResult<ApiResult<IReadOnlyList<AcademicTranscriptResult>>>> GetStudentTranscripts(
        Guid studentUserId, CancellationToken cancellationToken)
    {
        return await Execute(new GetStudentAcademicTranscriptQuery(studentUserId), result => result, cancellationToken);
    }
}
