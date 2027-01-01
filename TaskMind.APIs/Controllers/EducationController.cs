using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Provides school, teacher and student endpoints for classes, courses, schedules and
///     evaluations.
/// <para>VI: Cung cấp API cho trường học, giáo viên và học viên về lớp, khóa học, thời khóa
///     biểu và đánh giá.</para>
/// </summary>
public sealed class EducationController : ApiScaffoldControllerBase
{
    public EducationController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Returns the school's public and editable information card.
    /// <para>VI: Trả về thông tin công khai và có thể chỉnh sửa của trường học.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/information")]
    [EndpointSummary("Get school information / Lấy thông tin trường học")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> GetSchoolInformation(
        Guid schoolId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetSchoolQuery(schoolId), cancellationToken);
        var data = result.Data;
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            data is null ? null : new OrganizationResult(data.Id, data.Name, "School", data.Email, data.Phone, "Active")));
    }

    /// <summary>
    ///     Updates school contact and descriptive information.
    /// <para>VI: Cập nhật thông tin liên hệ và mô tả của trường học.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/information")]
    [EndpointSummary("Update school information / Cập nhật thông tin trường học")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> UpdateSchoolInformation(
        Guid schoolId, [FromBody] OrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdateSchoolCommand(schoolId,
            new OrganizationUpdateDto(request.Name, string.Empty, request.Email, request.Phone,
                new OrganizationAddressDto(request.Address, string.Empty, string.Empty))), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
        return await GetSchoolInformation(schoolId, cancellationToken);
    }

    /// <summary>
    ///     Lists academic departments managed by the school.
    /// <para>VI: Liệt kê các khoa hoặc bộ môn do trường quản lý.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/departments")]
    [EndpointSummary("List school departments / Liệt kê khoa bộ môn")]
    public async Task<ActionResult<ApiResult<PageResult<TaskMind.ApplicationLayer.Models.Education.SchoolDepartmentResult>>>> ListDepartments(
        Guid schoolId, CancellationToken cancellationToken) =>
        await Execute(new ListSchoolDepartmentsQuery(schoolId), result => result, cancellationToken);

    /// <summary>
    ///     Creates a school department used to organize courses and staff.
    /// <para>VI: Tạo khoa hoặc bộ môn để tổ chức khóa học và nhân sự.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/departments")]
    [EndpointSummary("Create school department / Tạo khoa bộ môn")]
    public async Task<ActionResult<ApiResult<TaskMind.ApplicationLayer.Models.Education.SchoolDepartmentResult>>> CreateDepartment(
        Guid schoolId, [FromBody] AdminCategoryRequest request, CancellationToken cancellationToken) =>
        await Execute(new CreateSchoolDepartmentCommand(schoolId, request), result => result, cancellationToken);

    /// <summary>
    ///     Returns school management records and the latest administrative changes.
    /// <para>VI: Trả về hồ sơ quản lý trường và các thay đổi quản trị gần đây.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/management")]
    [EndpointSummary("Get school management records / Lấy hồ sơ quản lý trường")]
    public async Task<ActionResult<ApiResult<PageResult<AuditLogItemDto>>>> GetSchoolManagement(
        Guid schoolId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListSchoolManagementAuditQuery(schoolId, page, pageSize),
            result => new PageResult<AuditLogItemDto>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Lists classes and enrollment counts for a school.
    /// <para>VI: Liệt kê lớp học và số lượng học viên đã ghi danh của trường.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/classes")]
    [EndpointSummary("List school classes / Liệt kê lớp học")]
    public async Task<ActionResult<ApiResult<PageResult<ClassResult>>>> ListClasses(
        Guid schoolId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListSchoolClassesQuery(schoolId, page, pageSize), result => result, cancellationToken);

    /// <summary>
    ///     Creates a class and optionally assigns its teacher.
    /// <para>VI: Tạo lớp học và tùy chọn phân công giáo viên phụ trách.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/classes")]
    [EndpointSummary("Create school class / Tạo lớp học")]
    public async Task<ActionResult<ApiResult<ClassResult>>> CreateClass(
        Guid schoolId, [FromBody] ClassRequest request, CancellationToken cancellationToken) =>
        await Execute(new CreateSchoolClassCommand(schoolId, request), result => result, cancellationToken);

    /// <summary>
    ///     Updates class metadata or its assigned teacher.
    /// <para>VI: Cập nhật thông tin lớp hoặc giáo viên được phân công.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/classes/{classId:guid}")]
    [EndpointSummary("Update school class / Cập nhật lớp học")]
    public async Task<ActionResult<ApiResult<ClassResult>>> UpdateClass(
        Guid schoolId, Guid classId, [FromBody] ClassRequest request, CancellationToken cancellationToken) =>
        await Execute(new UpdateSchoolClassCommand(schoolId, classId, request), result => result, cancellationToken);

    /// <summary>
    ///     Lists school courses and their assigned teachers.
    /// <para>VI: Liệt kê khóa học của trường và giáo viên phụ trách.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/courses")]
    [EndpointSummary("List school courses / Liệt kê khóa học của trường")]
    public async Task<ActionResult<ApiResult<PageResult<CourseResult>>>> ListCourses(
        Guid schoolId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListCoursesQuery(schoolId, page, pageSize),
            result => new PageResult<CourseResult>(
                result.Items.Select(item => new CourseResult(item.Id, item.Name, item.Id.ToString(),
                    item.TeacherId.ToString(), item.Status)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Creates a course in the selected school.
    /// <para>VI: Tạo khóa học trong trường được chọn.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/courses")]
    [EndpointSummary("Create school course / Tạo khóa học")]
    public async Task<ActionResult<ApiResult<CourseResult>>> CreateCourse(
        Guid schoolId, [FromBody] TaskMind.ApplicationLayer.Models.Education.CourseRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateCourseCommand(schoolId, request.Name, request.TeacherId ?? Guid.Empty), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<CourseResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new CourseResult(result.Data, request.Name, request.Code,
                request.TeacherId?.ToString() ?? string.Empty, "Active") : null));
    }

    /// <summary>
    ///     Returns course details including teacher and enrollment information.
    /// <para>VI: Trả về thông tin khóa học, gồm giáo viên và dữ liệu ghi danh.</para>
    /// </summary>
    [HttpGet("courses/{courseId:guid}")]
    [EndpointSummary("Get course / Lấy khóa học")]
    public async Task<ActionResult<ApiResult<CourseResult>>> GetCourse(
        Guid courseId,
        CancellationToken cancellationToken) =>
        await Execute(new GetCourseQuery(courseId),
            result => new CourseResult(result.Id, result.Name, result.Id.ToString(),
                result.TeacherId.ToString(), result.Status), cancellationToken);

    /// <summary>
    ///     Updates the name, code or description of a course.
    /// <para>VI: Cập nhật tên, mã hoặc mô tả khóa học.</para>
    /// </summary>
    [HttpPatch("courses/{courseId:guid}")]
    [EndpointSummary("Update course / Cập nhật khóa học")]
    public async Task<ActionResult<ApiResult<CourseResult>>> UpdateCourse(
        Guid courseId, [FromBody] TaskMind.ApplicationLayer.Models.Education.CourseRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdateCourseCommand(courseId, request.Name), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<CourseResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
        return await GetCourse(courseId, cancellationToken);
    }

    /// <summary>
    ///     Assigns a teacher to a course.
    /// <para>VI: Phân công giáo viên cho khóa học.</para>
    /// </summary>
    [HttpPut("courses/{courseId:guid}/teacher")]
    [EndpointSummary("Assign course teacher / Phân công giáo viên")]
    public async Task<ActionResult<ApiResult<OperationResult>>> AssignTeacher(
        Guid courseId, [FromBody] CourseTeacherRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new AssignCourseTeacherCommand(courseId, request.TeacherId),
            (success, message) => new OperationResult(courseId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Adds a student to the course roster.
    /// <para>VI: Thêm học viên vào danh sách khóa học.</para>
    /// </summary>
    [HttpPost("courses/{courseId:guid}/students")]
    [EndpointSummary("Enroll student in course / Ghi danh học viên vào khóa học")]
    public async Task<ActionResult<ApiResult<OperationResult>>> EnrollStudent(
        Guid courseId, [FromBody] StudentEnrollmentRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new AddCourseStudentCommand(courseId, request.StudentId),
            (success, message) => new OperationResult(request.StudentId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Removes a student from a course roster.
    /// <para>VI: Xóa học viên khỏi danh sách khóa học.</para>
    /// </summary>
    [HttpDelete("courses/{courseId:guid}/students/{studentId:guid}")]
    [EndpointSummary("Remove student from course / Xóa học viên khỏi khóa học")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RemoveStudent(
        Guid courseId, Guid studentId,
        CancellationToken cancellationToken) =>
        await Execute(new RemoveCourseStudentCommand(courseId, studentId),
            (success, message) => new OperationResult(studentId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Lists course offerings and available registration windows for a school.
    /// <para>VI: Liệt kê các đợt mở khóa học và thời gian đăng ký của trường.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/course-offerings")]
    [EndpointSummary("List course offerings / Liệt kê đợt mở khóa học")]
    public async Task<ActionResult<ApiResult<PageResult<CourseOfferingResult>>>> ListCourseOfferings(
        Guid schoolId,
        CancellationToken cancellationToken) =>
        await Execute(new ListCourseOfferingsQuery(schoolId),
            result => new PageResult<CourseOfferingResult>(
                result.Items.Select(item =>
                {
                    var today = DateTimeOffset.UtcNow.Date;
                    var start = TimeOnly.TryParse(item.StartTime, out var startTime)
                        ? new DateTimeOffset(today.Add(startTime.ToTimeSpan()), TimeSpan.Zero)
                        : new DateTimeOffset(today, TimeSpan.Zero);
                    var end = TimeOnly.TryParse(item.EndTime, out var endTime)
                        ? new DateTimeOffset(today.Add(endTime.ToTimeSpan()), TimeSpan.Zero)
                        : start;
                    return new CourseOfferingResult(item.Id, item.CourseId, item.CourseName,
                        item.ScheduleDays, start, end, item.Capacity, item.IsRegistrationOpen);
                }).ToArray(),
                1, result.Items.Count, result.Items.Count), cancellationToken);

    /// <summary>
    ///     Creates a scheduled offering of a course for a school term.
    /// <para>VI: Tạo đợt mở khóa học theo lịch của học kỳ.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/course-offerings")]
    [EndpointSummary("Create course offering / Tạo đợt mở khóa học")]
    public async Task<ActionResult<ApiResult<CourseOfferingResult>>> CreateCourseOffering(
        Guid schoolId, [FromBody] TaskMind.ApplicationLayer.Models.Education.CourseOfferingRequest request,
        CancellationToken cancellationToken)
    {
        var featureRequest = new TaskMind.ApplicationLayer.Features.Courses.CourseOfferingRequest(
            request.CourseId, Guid.Empty, request.Term,
            request.StartsAt.ToString("HH:mm"), request.EndsAt.ToString("HH:mm"),
            string.Empty, request.Capacity);
        var result = await Mediator.Send(new CreateCourseOfferingCommand(schoolId, featureRequest), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<CourseOfferingResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new CourseOfferingResult(result.Data, request.CourseId, string.Empty,
                request.Term, request.StartsAt, request.EndsAt, request.Capacity, false) : null));
    }

    /// <summary>
    ///     Updates an offering's term dates, capacity or schedule.
    /// <para>VI: Cập nhật ngày học kỳ, sức chứa hoặc lịch của đợt mở khóa học.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/course-offerings/{offeringId:guid}")]
    [EndpointSummary("Update course offering / Cập nhật đợt mở khóa học")]
    public async Task<ActionResult<ApiResult<CourseOfferingResult>>> UpdateCourseOffering(
        Guid schoolId, Guid offeringId, [FromBody] TaskMind.ApplicationLayer.Models.Education.CourseOfferingRequest request,
        CancellationToken cancellationToken)
    {
        var featureRequest = new UpdateCourseOfferingRequest(request.Term,
            request.StartsAt.ToString("HH:mm"), request.EndsAt.ToString("HH:mm"), string.Empty, request.Capacity);
        var result = await Mediator.Send(new UpdateCourseOfferingCommand(schoolId, offeringId, featureRequest), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<CourseOfferingResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new CourseOfferingResult(offeringId, request.CourseId, string.Empty,
                request.Term, request.StartsAt, request.EndsAt, request.Capacity, false) : null));
    }

    /// <summary>
    ///     Opens or closes registration for a course offering.
    /// <para>VI: Mở hoặc đóng đăng ký cho một đợt khóa học.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Set course registration / Đặt trạng thái đăng ký khóa học")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SetCourseRegistration(
        Guid schoolId, Guid offeringId, [FromBody] CourseRegistrationRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new SetCourseOfferingRegistrationCommand(schoolId, offeringId, request.IsOpen),
            (success, message) => new OperationResult(offeringId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Registers the current student in an offering that accepts enrollment.
    /// <para>VI: Ghi danh học viên hiện tại vào đợt khóa học đang nhận đăng ký.</para>
    /// </summary>
    [HttpPost("course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Register for course offering / Đăng ký đợt khóa học")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RegisterForCourse(
        Guid offeringId,
        CancellationToken cancellationToken) =>
        await Execute(new RegisterCourseOfferingCommand(offeringId),
            (success, message) => new OperationResult(offeringId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Withdraws the current student from a course offering.
    /// <para>VI: Rút học viên hiện tại khỏi đợt khóa học.</para>
    /// </summary>
    [HttpDelete("course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Withdraw from course offering / Rút khỏi đợt khóa học")]
    public async Task<ActionResult<ApiResult<OperationResult>>> WithdrawFromCourse(
        Guid offeringId,
        CancellationToken cancellationToken) =>
        await Execute(new WithdrawCourseOfferingCommand(offeringId),
            (success, message) => new OperationResult(offeringId, success ? "success" : "failed", message), cancellationToken);

    /// <summary>
    ///     Returns school, teacher or student schedule entries within an optional date range.
    /// <para>VI: Trả về lịch của trường, giáo viên hoặc học viên trong khoảng ngày tùy chọn.</para>
    /// </summary>
    [HttpGet("me/schedule")]
    [EndpointSummary("Get my schedule / Lấy lịch của tôi")]
    public async Task<ActionResult<ApiResult<PageResult<ScheduleEntryResult>>>> GetMySchedule(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken cancellationToken) =>
        await Execute(new GetMyScheduleQuery(from, to), result => result, cancellationToken);

    /// <summary>
    ///     Creates or updates a schedule entry such as a class session, appointment or
    ///     interview.
    /// <para>VI: Tạo hoặc cập nhật sự kiện lịch như buổi học, cuộc hẹn hoặc phỏng vấn.</para>
    /// </summary>
    [HttpPost("me/schedule")]
    [EndpointSummary("Create schedule entry / Tạo sự kiện lịch")]
    public async Task<ActionResult<ApiResult<ScheduleEntryResult>>> CreateScheduleEntry(
        [FromBody] ScheduleEntryRequest request, CancellationToken cancellationToken) =>
        await Execute(new CreateScheduleEntryCommand(request), result => result, cancellationToken);

    /// <summary>
    ///     Lists teacher evaluations for students.
    /// <para>VI: Liệt kê đánh giá của giáo viên dành cho học viên.</para>
    /// </summary>
    [HttpGet("students/{studentId:guid}/evaluations")]
    [EndpointSummary("List student evaluations / Liệt kê đánh giá học viên")]
    public async Task<ActionResult<ApiResult<PageResult<StudentEvaluationResult>>>> ListStudentEvaluations(
        Guid studentId, CancellationToken cancellationToken) =>
        await Execute(new ListStudentEvaluationsQuery(studentId), result => result, cancellationToken);

    /// <summary>
    ///     Records a teacher's score and feedback for a student.
    /// <para>VI: Ghi nhận điểm số và phản hồi của giáo viên cho học viên.</para>
    /// </summary>
    [HttpPost("students/{studentId:guid}/evaluations")]
    [EndpointSummary("Evaluate student / Đánh giá học viên")]
    public async Task<ActionResult<ApiResult<StudentEvaluationResult>>> EvaluateStudent(
        Guid studentId, [FromBody] StudentEvaluationRequest request, CancellationToken cancellationToken) =>
        await Execute(new EvaluateStudentCommand(studentId, request), result => result, cancellationToken);

    /// <summary>
    ///     Imports students, subjects or schedule rows from a validated upload reference.
    /// <para>VI: Nhập học viên, môn học hoặc lịch học từ tệp đã tải lên và xác thực.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/imports")]
    [EndpointSummary("Import school data / Nhập dữ liệu trường học")]
    // TODO: Connect the configured external storage resolver before reading upload references.
    public ActionResult<ApiResult<ImportResult>> ImportSchoolData(Guid schoolId, [FromBody] ImportRequest request) =>
        NotImplemented<ImportResult>(nameof(ImportSchoolData));

    /// <summary>
    ///     Lists project topics opened by a school for teacher and student teams.
    /// <para>VI: Liệt kê chủ đề dự án do trường mở cho nhóm giáo viên và học viên.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/project-topics")]
    [EndpointSummary("List school project topics / Liệt kê chủ đề dự án")]
    public async Task<ActionResult<ApiResult<PageResult<ProjectTopicResult>>>> ListProjectTopics(
        Guid schoolId, CancellationToken cancellationToken) =>
        await Execute(new ListSchoolProjectTopicsQuery(schoolId),
            result => new PageResult<ProjectTopicResult>(
                result.Items.Select(item => new ProjectTopicResult(
                    item.Id, item.Title, item.Description, item.DueDate, item.IsOpen)).ToArray(),
                1, result.Items.Count, result.Items.Count), cancellationToken);

    /// <summary>
    ///     Creates a project topic with a description, deadline and enrollment state.
    /// <para>VI: Tạo chủ đề dự án cùng mô tả, hạn chót và trạng thái nhận đăng ký.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/project-topics")]
    [EndpointSummary("Create school project topic / Tạo chủ đề dự án")]
    public async Task<ActionResult<ApiResult<ProjectTopicResult>>> CreateProjectTopic(
        Guid schoolId, [FromBody] CreateSchoolProjectTopicRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new CreateSchoolProjectTopicCommand(schoolId, request),
            id => new ProjectTopicResult(id, request.Title, request.Description,
                request.DueDate, true), cancellationToken);

    /// <summary>
    ///     Opens or closes a project topic so teams can submit or update proposals.
    /// <para>VI: Mở hoặc đóng chủ đề để các nhóm gửi hay cập nhật đề xuất.</para>
    /// </summary>
    [HttpPatch("project-topics/{topicId:guid}")]
    [EndpointSummary("Update project topic / Cập nhật chủ đề dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> UpdateProjectTopic(
        Guid topicId, [FromBody] SetSchoolProjectTopicOpenRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new SetSchoolProjectTopicOpenCommand(topicId, request.IsOpen),
            (success, message) => new OperationResult(topicId,
                request.IsOpen ? "Open" : "Closed", message), cancellationToken);

    /// <summary>
    ///     Submits a project team for a teacher's review under a school topic.
    /// <para>VI: Gửi nhóm dự án để giáo viên xem xét trong một chủ đề của trường.</para>
    /// </summary>
    [HttpPost("project-topics/{topicId:guid}/teams")]
    [EndpointSummary("Submit project team / Gửi nhóm dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SubmitProjectTeam(
        Guid topicId, [FromBody] SubmitSchoolProjectTeamRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new SubmitSchoolProjectTeamCommand(topicId, request),
            id => new OperationResult(id, "Submitted", "Đã gửi nhóm cho giảng viên duyệt."), cancellationToken);

    /// <summary>
    ///     Records a teacher's review decision for a submitted project team.
    /// <para>VI: Ghi nhận quyết định đánh giá của giáo viên đối với nhóm dự án đã gửi.</para>
    /// </summary>
    [HttpPatch("project-topics/{topicId:guid}/teams/{teamId:guid}/review")]
    [EndpointSummary("Review project team / Đánh giá nhóm dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ReviewProjectTeam(
        Guid topicId, Guid teamId, [FromBody] NominationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new ReviewSchoolProjectTeamCommand(topicId, teamId,
                new ReviewSchoolProjectTeamRequest(request.Decision, request.Note)),
            (success, message) => new OperationResult(teamId, success ? "success" : "failed", message),
            cancellationToken);
}
