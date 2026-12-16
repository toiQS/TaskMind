using Microsoft.AspNetCore.Mvc;
using MediatR;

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
    public ActionResult<ApiResult<OrganizationResult>> GetSchoolInformation(Guid schoolId) =>
        NotImplemented<OrganizationResult>(nameof(GetSchoolInformation));

    /// <summary>
    ///     Updates school contact and descriptive information.
    /// <para>VI: Cập nhật thông tin liên hệ và mô tả của trường học.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/information")]
    [EndpointSummary("Update school information / Cập nhật thông tin trường học")]
    public ActionResult<ApiResult<OrganizationResult>> UpdateSchoolInformation(
        Guid schoolId, [FromBody] OrganizationRequest request) =>
        NotImplemented<OrganizationResult>(nameof(UpdateSchoolInformation));

    /// <summary>
    ///     Lists academic departments managed by the school.
    /// <para>VI: Liệt kê các khoa hoặc bộ môn do trường quản lý.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/departments")]
    [EndpointSummary("List school departments / Liệt kê khoa bộ môn")]
    public ActionResult<ApiResult<PageResult<AdminCategoryResult>>> ListDepartments(Guid schoolId) =>
        NotImplemented<PageResult<AdminCategoryResult>>(nameof(ListDepartments));

    /// <summary>
    ///     Creates a school department used to organize courses and staff.
    /// <para>VI: Tạo khoa hoặc bộ môn để tổ chức khóa học và nhân sự.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/departments")]
    [EndpointSummary("Create school department / Tạo khoa bộ môn")]
    public ActionResult<ApiResult<AdminCategoryResult>> CreateDepartment(
        Guid schoolId, [FromBody] AdminCategoryRequest request) =>
        NotImplemented<AdminCategoryResult>(nameof(CreateDepartment));

    /// <summary>
    ///     Returns school management records and the latest administrative changes.
    /// <para>VI: Trả về hồ sơ quản lý trường và các thay đổi quản trị gần đây.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/management")]
    [EndpointSummary("Get school management records / Lấy hồ sơ quản lý trường")]
    public ActionResult<ApiResult<PageResult<OrganizationManagementResult>>> GetSchoolManagement(Guid schoolId) =>
        NotImplemented<PageResult<OrganizationManagementResult>>(nameof(GetSchoolManagement));

    /// <summary>
    ///     Lists classes and enrollment counts for a school.
    /// <para>VI: Liệt kê lớp học và số lượng học viên đã ghi danh của trường.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/classes")]
    [EndpointSummary("List school classes / Liệt kê lớp học")]
    public ActionResult<ApiResult<PageResult<ClassResult>>> ListClasses(
        Guid schoolId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        NotImplemented<PageResult<ClassResult>>(nameof(ListClasses));

    /// <summary>
    ///     Creates a class and optionally assigns its teacher.
    /// <para>VI: Tạo lớp học và tùy chọn phân công giáo viên phụ trách.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/classes")]
    [EndpointSummary("Create school class / Tạo lớp học")]
    public ActionResult<ApiResult<ClassResult>> CreateClass(Guid schoolId, [FromBody] ClassRequest request) =>
        NotImplemented<ClassResult>(nameof(CreateClass));

    /// <summary>
    ///     Updates class metadata or its assigned teacher.
    /// <para>VI: Cập nhật thông tin lớp hoặc giáo viên được phân công.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/classes/{classId:guid}")]
    [EndpointSummary("Update school class / Cập nhật lớp học")]
    public ActionResult<ApiResult<ClassResult>> UpdateClass(Guid schoolId, Guid classId, [FromBody] ClassRequest request) =>
        NotImplemented<ClassResult>(nameof(UpdateClass));

    /// <summary>
    ///     Lists school courses and their assigned teachers.
    /// <para>VI: Liệt kê khóa học của trường và giáo viên phụ trách.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/courses")]
    [EndpointSummary("List school courses / Liệt kê khóa học của trường")]
    public ActionResult<ApiResult<PageResult<CourseResult>>> ListCourses(
        Guid schoolId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        NotImplemented<PageResult<CourseResult>>(nameof(ListCourses));

    /// <summary>
    ///     Creates a course in the selected school.
    /// <para>VI: Tạo khóa học trong trường được chọn.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/courses")]
    [EndpointSummary("Create school course / Tạo khóa học")]
    public ActionResult<ApiResult<CourseResult>> CreateCourse(Guid schoolId, [FromBody] CourseRequest request) =>
        NotImplemented<CourseResult>(nameof(CreateCourse));

    /// <summary>
    ///     Returns course details including teacher and enrollment information.
    /// <para>VI: Trả về thông tin khóa học, gồm giáo viên và dữ liệu ghi danh.</para>
    /// </summary>
    [HttpGet("courses/{courseId:guid}")]
    [EndpointSummary("Get course / Lấy khóa học")]
    public ActionResult<ApiResult<CourseResult>> GetCourse(Guid courseId) =>
        NotImplemented<CourseResult>(nameof(GetCourse));

    /// <summary>
    ///     Updates the name, code or description of a course.
    /// <para>VI: Cập nhật tên, mã hoặc mô tả khóa học.</para>
    /// </summary>
    [HttpPatch("courses/{courseId:guid}")]
    [EndpointSummary("Update course / Cập nhật khóa học")]
    public ActionResult<ApiResult<CourseResult>> UpdateCourse(Guid courseId, [FromBody] CourseRequest request) =>
        NotImplemented<CourseResult>(nameof(UpdateCourse));

    /// <summary>
    ///     Assigns a teacher to a course.
    /// <para>VI: Phân công giáo viên cho khóa học.</para>
    /// </summary>
    [HttpPut("courses/{courseId:guid}/teacher")]
    [EndpointSummary("Assign course teacher / Phân công giáo viên")]
    public ActionResult<ApiResult<OperationResult>> AssignTeacher(Guid courseId, [FromBody] CourseTeacherRequest request) =>
        NotImplemented<OperationResult>(nameof(AssignTeacher));

    /// <summary>
    ///     Adds a student to the course roster.
    /// <para>VI: Thêm học viên vào danh sách khóa học.</para>
    /// </summary>
    [HttpPost("courses/{courseId:guid}/students")]
    [EndpointSummary("Enroll student in course / Ghi danh học viên vào khóa học")]
    public ActionResult<ApiResult<OperationResult>> EnrollStudent(Guid courseId, [FromBody] StudentEnrollmentRequest request) =>
        NotImplemented<OperationResult>(nameof(EnrollStudent));

    /// <summary>
    ///     Removes a student from a course roster.
    /// <para>VI: Xóa học viên khỏi danh sách khóa học.</para>
    /// </summary>
    [HttpDelete("courses/{courseId:guid}/students/{studentId:guid}")]
    [EndpointSummary("Remove student from course / Xóa học viên khỏi khóa học")]
    public ActionResult<ApiResult<OperationResult>> RemoveStudent(Guid courseId, Guid studentId) =>
        NotImplemented<OperationResult>(nameof(RemoveStudent));

    /// <summary>
    ///     Lists course offerings and available registration windows for a school.
    /// <para>VI: Liệt kê các đợt mở khóa học và thời gian đăng ký của trường.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/course-offerings")]
    [EndpointSummary("List course offerings / Liệt kê đợt mở khóa học")]
    public ActionResult<ApiResult<PageResult<CourseOfferingResult>>> ListCourseOfferings(Guid schoolId) =>
        NotImplemented<PageResult<CourseOfferingResult>>(nameof(ListCourseOfferings));

    /// <summary>
    ///     Creates a scheduled offering of a course for a school term.
    /// <para>VI: Tạo đợt mở khóa học theo lịch của học kỳ.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/course-offerings")]
    [EndpointSummary("Create course offering / Tạo đợt mở khóa học")]
    public ActionResult<ApiResult<CourseOfferingResult>> CreateCourseOffering(Guid schoolId, [FromBody] CourseOfferingRequest request) =>
        NotImplemented<CourseOfferingResult>(nameof(CreateCourseOffering));

    /// <summary>
    ///     Updates an offering's term dates, capacity or schedule.
    /// <para>VI: Cập nhật ngày học kỳ, sức chứa hoặc lịch của đợt mở khóa học.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/course-offerings/{offeringId:guid}")]
    [EndpointSummary("Update course offering / Cập nhật đợt mở khóa học")]
    public ActionResult<ApiResult<CourseOfferingResult>> UpdateCourseOffering(
        Guid schoolId, Guid offeringId, [FromBody] CourseOfferingRequest request) =>
        NotImplemented<CourseOfferingResult>(nameof(UpdateCourseOffering));

    /// <summary>
    ///     Opens or closes registration for a course offering.
    /// <para>VI: Mở hoặc đóng đăng ký cho một đợt khóa học.</para>
    /// </summary>
    [HttpPatch("schools/{schoolId:guid}/course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Set course registration / Đặt trạng thái đăng ký khóa học")]
    public ActionResult<ApiResult<OperationResult>> SetCourseRegistration(
        Guid schoolId, Guid offeringId, [FromBody] CourseRegistrationRequest request) =>
        NotImplemented<OperationResult>(nameof(SetCourseRegistration));

    /// <summary>
    ///     Registers the current student in an offering that accepts enrollment.
    /// <para>VI: Ghi danh học viên hiện tại vào đợt khóa học đang nhận đăng ký.</para>
    /// </summary>
    [HttpPost("course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Register for course offering / Đăng ký đợt khóa học")]
    public ActionResult<ApiResult<OperationResult>> RegisterForCourse(Guid offeringId) =>
        NotImplemented<OperationResult>(nameof(RegisterForCourse));

    /// <summary>
    ///     Withdraws the current student from a course offering.
    /// <para>VI: Rút học viên hiện tại khỏi đợt khóa học.</para>
    /// </summary>
    [HttpDelete("course-offerings/{offeringId:guid}/registration")]
    [EndpointSummary("Withdraw from course offering / Rút khỏi đợt khóa học")]
    public ActionResult<ApiResult<OperationResult>> WithdrawFromCourse(Guid offeringId) =>
        NotImplemented<OperationResult>(nameof(WithdrawFromCourse));

    /// <summary>
    ///     Returns school, teacher or student schedule entries within an optional date range.
    /// <para>VI: Trả về lịch của trường, giáo viên hoặc học viên trong khoảng ngày tùy chọn.</para>
    /// </summary>
    [HttpGet("me/schedule")]
    [EndpointSummary("Get my schedule / Lấy lịch của tôi")]
    public ActionResult<ApiResult<PageResult<ScheduleEntryResult>>> GetMySchedule(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to) =>
        NotImplemented<PageResult<ScheduleEntryResult>>(nameof(GetMySchedule));

    /// <summary>
    ///     Creates or updates a schedule entry such as a class session, appointment or
    ///     interview.
    /// <para>VI: Tạo hoặc cập nhật sự kiện lịch như buổi học, cuộc hẹn hoặc phỏng vấn.</para>
    /// </summary>
    [HttpPost("me/schedule")]
    [EndpointSummary("Create schedule entry / Tạo sự kiện lịch")]
    public ActionResult<ApiResult<ScheduleEntryResult>> CreateScheduleEntry([FromBody] ScheduleEntryRequest request) =>
        NotImplemented<ScheduleEntryResult>(nameof(CreateScheduleEntry));

    /// <summary>
    ///     Lists teacher evaluations for students.
    /// <para>VI: Liệt kê đánh giá của giáo viên dành cho học viên.</para>
    /// </summary>
    [HttpGet("students/{studentId:guid}/evaluations")]
    [EndpointSummary("List student evaluations / Liệt kê đánh giá học viên")]
    public ActionResult<ApiResult<PageResult<StudentEvaluationResult>>> ListStudentEvaluations(Guid studentId) =>
        NotImplemented<PageResult<StudentEvaluationResult>>(nameof(ListStudentEvaluations));

    /// <summary>
    ///     Records a teacher's score and feedback for a student.
    /// <para>VI: Ghi nhận điểm số và phản hồi của giáo viên cho học viên.</para>
    /// </summary>
    [HttpPost("students/{studentId:guid}/evaluations")]
    [EndpointSummary("Evaluate student / Đánh giá học viên")]
    public ActionResult<ApiResult<StudentEvaluationResult>> EvaluateStudent(
        Guid studentId, [FromBody] StudentEvaluationRequest request) =>
        NotImplemented<StudentEvaluationResult>(nameof(EvaluateStudent));

    /// <summary>
    ///     Imports students, subjects or schedule rows from a validated upload reference.
    /// <para>VI: Nhập học viên, môn học hoặc lịch học từ tệp đã tải lên và xác thực.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/imports")]
    [EndpointSummary("Import school data / Nhập dữ liệu trường học")]
    public ActionResult<ApiResult<ImportResult>> ImportSchoolData(Guid schoolId, [FromBody] ImportRequest request) =>
        NotImplemented<ImportResult>(nameof(ImportSchoolData));

    /// <summary>
    ///     Lists project topics opened by a school for teacher and student teams.
    /// <para>VI: Liệt kê chủ đề dự án do trường mở cho nhóm giáo viên và học viên.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/project-topics")]
    [EndpointSummary("List school project topics / Liệt kê chủ đề dự án")]
    public ActionResult<ApiResult<PageResult<ProjectTopicResult>>> ListProjectTopics(Guid schoolId) =>
        NotImplemented<PageResult<ProjectTopicResult>>(nameof(ListProjectTopics));

    /// <summary>
    ///     Creates a project topic with a description, deadline and enrollment state.
    /// <para>VI: Tạo chủ đề dự án cùng mô tả, hạn chót và trạng thái nhận đăng ký.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/project-topics")]
    [EndpointSummary("Create school project topic / Tạo chủ đề dự án")]
    public ActionResult<ApiResult<ProjectTopicResult>> CreateProjectTopic(Guid schoolId, [FromBody] ProjectTopicRequest request) =>
        NotImplemented<ProjectTopicResult>(nameof(CreateProjectTopic));

    /// <summary>
    ///     Opens or closes a project topic so teams can submit or update proposals.
    /// <para>VI: Mở hoặc đóng chủ đề để các nhóm gửi hay cập nhật đề xuất.</para>
    /// </summary>
    [HttpPatch("project-topics/{topicId:guid}")]
    [EndpointSummary("Update project topic / Cập nhật chủ đề dự án")]
    public ActionResult<ApiResult<ProjectTopicResult>> UpdateProjectTopic(Guid topicId, [FromBody] ProjectTopicRequest request) =>
        NotImplemented<ProjectTopicResult>(nameof(UpdateProjectTopic));

    /// <summary>
    ///     Submits a project team for a teacher's review under a school topic.
    /// <para>VI: Gửi nhóm dự án để giáo viên xem xét trong một chủ đề của trường.</para>
    /// </summary>
    [HttpPost("project-topics/{topicId:guid}/teams")]
    [EndpointSummary("Submit project team / Gửi nhóm dự án")]
    public ActionResult<ApiResult<OperationResult>> SubmitProjectTeam(Guid topicId, [FromBody] ProjectMemberRequest request) =>
        NotImplemented<OperationResult>(nameof(SubmitProjectTeam));

    /// <summary>
    ///     Records a teacher's review decision for a submitted project team.
    /// <para>VI: Ghi nhận quyết định đánh giá của giáo viên đối với nhóm dự án đã gửi.</para>
    /// </summary>
    [HttpPatch("project-topics/{topicId:guid}/teams/{teamId:guid}/review")]
    [EndpointSummary("Review project team / Đánh giá nhóm dự án")]
    public ActionResult<ApiResult<OperationResult>> ReviewProjectTeam(
        Guid topicId, Guid teamId, [FromBody] NominationDecisionRequest request) =>
        NotImplemented<OperationResult>(nameof(ReviewProjectTeam));
}
