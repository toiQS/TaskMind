using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Exposes company, school, membership and collaboration operations consumed by
///     organization workspaces.
/// <para>VI: Cung cấp các API công ty, trường học, thành viên và hợp tác cho các không gian tổ
///     chức.</para>
/// </summary>
public sealed class OrganizationsController : ApiScaffoldControllerBase
{
    public OrganizationsController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Accepts a company registration request for later administrative review.
    /// <para>VI: Tiếp nhận yêu cầu đăng ký công ty để quản trị viên xét duyệt.</para>
    /// </summary>
    [HttpPost("company-registration-requests")]
    [AllowAnonymous]
    [EndpointSummary("Request company registration / Gửi yêu cầu đăng ký công ty")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> RequestCompanyRegistration(
        [FromBody] OrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new RequestCompanyRegistrationCommand(
            new CompanyRegistrationDto(request.Name, "", request.Description, request.Email, request.Phone,
                new OrganizationAddressDto(request.Address, "", ""))), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new OrganizationResult(result.Data, request.Name, "Company", request.Email, request.Phone, "Pending") : null));
    }

    /// <summary>
    ///     Accepts a school registration request for later administrative review.
    /// <para>VI: Tiếp nhận yêu cầu đăng ký trường học để quản trị viên xét duyệt.</para>
    /// </summary>
    [HttpPost("school-registration-requests")]
    [AllowAnonymous]
    [EndpointSummary("Request school registration / Gửi yêu cầu đăng ký trường học")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> RequestSchoolRegistration(
        [FromBody] OrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new RequestSchoolRegistrationCommand(
            new SchoolRegistrationDto(request.Name, request.Description, request.Email, request.Phone,
                new OrganizationAddressDto(request.Address, "", ""))), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new OrganizationResult(result.Data, request.Name, "School", request.Email, request.Phone, "Pending") : null));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/company-registration-requests")]
    [EndpointSummary("List company registration requests / Liệt kê yêu cầu đăng ký công ty")]
    /// <summary>
    ///     Lists company applications for administrators to approve or reject.
    /// <para>VI: Liệt kê hồ sơ đăng ký công ty để quản trị viên phê duyệt hoặc từ chối.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<OrganizationResult>>>> ListCompanyRegistrationRequests(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListCompanyRegistrationRequestsQuery(status, page, pageSize),
            result => new PageResult<OrganizationResult>(
                result.Items.Select(item => new OrganizationResult(item.Id, item.Name, "Company",
                    item.Email, item.Phone, item.Status)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/school-registration-requests")]
    [EndpointSummary("List school registration requests / Liệt kê yêu cầu đăng ký trường học")]
    /// <summary>
    ///     Lists school applications for administrators to approve or reject.
    /// <para>VI: Liệt kê hồ sơ đăng ký trường học để quản trị viên phê duyệt hoặc từ chối.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<OrganizationResult>>>> ListSchoolRegistrationRequests(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListSchoolRegistrationRequestsQuery(status, page, pageSize),
            result => new PageResult<OrganizationResult>(
                result.Items.Select(item => new OrganizationResult(item.Id, item.Name, "School",
                    item.Email, item.Phone, item.Status)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/company-registration-requests/{requestId:guid}/approve")]
    [EndpointSummary("Approve company registration / Phê duyệt đăng ký công ty")]
    /// <summary>
    ///     Approves a company registration and provisions its organization workspace.
    /// <para>VI: Phê duyệt đăng ký công ty và khởi tạo không gian làm việc của tổ chức.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveCompanyRegistration(
        Guid requestId,
        CancellationToken cancellationToken) =>
        await Execute(new ApproveCompanyRegistrationCommand(requestId),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/company-registration-requests/{requestId:guid}/reject")]
    [EndpointSummary("Reject company registration / Từ chối đăng ký công ty")]
    /// <summary>
    ///     Rejects a company registration and records the reason for the applicant.
    /// <para>VI: Từ chối đăng ký công ty và lưu lý do để thông báo cho người nộp.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectCompanyRegistration(
        Guid requestId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new RejectCompanyRegistrationCommand(requestId, request.Reason),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/school-registration-requests/{requestId:guid}/approve")]
    [EndpointSummary("Approve school registration / Phê duyệt đăng ký trường học")]
    /// <summary>
    ///     Approves a school registration and provisions its organization workspace.
    /// <para>VI: Phê duyệt đăng ký trường học và khởi tạo không gian làm việc của tổ chức.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveSchoolRegistration(
        Guid requestId,
        CancellationToken cancellationToken) =>
        await Execute(new ApproveSchoolRegistrationCommand(requestId),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/school-registration-requests/{requestId:guid}/reject")]
    [EndpointSummary("Reject school registration / Từ chối đăng ký trường học")]
    /// <summary>
    ///     Rejects a school registration and records the reason for the applicant.
    /// <para>VI: Từ chối đăng ký trường học và lưu lý do để thông báo cho người nộp.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectSchoolRegistration(
        Guid requestId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new RejectSchoolRegistrationCommand(requestId, request.Reason),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpGet("companies/{companyId:guid}")]
    [EndpointSummary("Get company / Lấy thông tin công ty")]
    [AllowAnonymous]
    /// <summary>
    ///     Returns the public company profile used by company, recruitment and review screens.
    /// <para>VI: Trả về hồ sơ công khai của công ty cho màn hình công ty, tuyển dụng và đánh
    ///     giá.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OrganizationResult>>> GetCompany(
        Guid companyId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetCompanyQuery(companyId), cancellationToken);
        var data = result.Data;
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            data is null ? null : new OrganizationResult(data.Id, data.Name, "Company", data.Email, data.Phone, "Active")));
    }

    [HttpPatch("companies/{companyId:guid}")]
    [EndpointSummary("Update company / Cập nhật công ty")]
    /// <summary>
    ///     Updates the company name, contact details, address and description.
    /// <para>VI: Cập nhật tên, liên hệ, địa chỉ và mô tả công ty.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OrganizationResult>>> UpdateCompany(
        Guid companyId, [FromBody] OrganizationRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdateCompanyCommand(companyId,
            new OrganizationUpdateDto(request.Name, request.Description, request.Email, request.Phone,
                new OrganizationAddressDto(request.Address, string.Empty, string.Empty))), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
        return await GetCompany(companyId, cancellationToken);
    }

    [HttpPost("companies/{companyId:guid}/suspension")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Suspend company / Tạm ngưng công ty")]
    /// <summary>
    ///     Suspends a company workspace and prevents member access until reactivated.
    /// <para>VI: Tạm ngưng không gian công ty và chặn thành viên truy cập cho đến khi được
    ///     kích hoạt lại.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> SuspendCompany(
        Guid companyId, CancellationToken cancellationToken) =>
        await Execute(new SuspendCompanyCommand(companyId),
            (success, message) => new OperationResult(companyId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpPost("companies/{companyId:guid}/reactivation")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Reactivate company / Kích hoạt lại công ty")]
    /// <summary>
    ///     Reactivates a suspended company workspace.
    /// <para>VI: Kích hoạt lại không gian công ty đang bị tạm ngưng.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> ReactivateCompany(
        Guid companyId,
        CancellationToken cancellationToken) =>
        await Execute(new ReactivateCompanyCommand(companyId),
            (success, message) => new OperationResult(companyId, success ? "success" : "failed", message), cancellationToken);

    [HttpPost("companies/{companyId:guid}/membership-changes")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Change company membership / Đổi gói thành viên công ty")]
    /// <summary>
    ///     Assigns a service package or membership tier to the company.
    /// <para>VI: Gán gói dịch vụ hoặc cấp thành viên cho công ty.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> ChangeCompanyMembership(
        Guid companyId, [FromBody] ServicePackageRequest request, CancellationToken cancellationToken) =>
        await Execute(new ChangeCompanyMembershipCommand(companyId, request.Name),
            (success, message) => new OperationResult(companyId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpGet("schools/{schoolId:guid}")]
    [EndpointSummary("Get school / Lấy thông tin trường học")]
    [AllowAnonymous]
    /// <summary>
    ///     Returns the public school profile used by education and review screens.
    /// <para>VI: Trả về hồ sơ công khai của trường học cho màn hình giáo dục và đánh giá.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OrganizationResult>>> GetSchool(
        Guid schoolId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetSchoolQuery(schoolId), cancellationToken);
        var data = result.Data;
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            data is null ? null : new OrganizationResult(data.Id, data.Name, "School", data.Email, data.Phone, "Active")));
    }

    [HttpPatch("schools/{schoolId:guid}")]
    [EndpointSummary("Update school / Cập nhật trường học")]
    /// <summary>
    ///     Updates school contact details and organization description.
    /// <para>VI: Cập nhật thông tin liên hệ và mô tả của trường học.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OrganizationResult>>> UpdateSchool(
        Guid schoolId, [FromBody] OrganizationRequest request, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdateSchoolCommand(schoolId,
            new OrganizationUpdateDto(request.Name, request.Description, request.Email, request.Phone,
                new OrganizationAddressDto(request.Address, string.Empty, string.Empty))), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
        return await GetSchool(schoolId, cancellationToken);
    }

    [HttpPost("schools/{schoolId:guid}/suspension")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Suspend school / Tạm ngưng trường học")]
    /// <summary>
    ///     Suspends a school workspace and prevents member access until reactivated.
    /// <para>VI: Tạm ngưng không gian trường học và chặn thành viên truy cập cho đến khi được
    ///     kích hoạt lại.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> SuspendSchool(
        Guid schoolId, CancellationToken cancellationToken) =>
        await Execute(new SuspendSchoolCommand(schoolId),
            (success, message) => new OperationResult(schoolId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpPost("schools/{schoolId:guid}/reactivation")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Reactivate school / Kích hoạt lại trường học")]
    /// <summary>
    ///     Reactivates a suspended school workspace.
    /// <para>VI: Kích hoạt lại không gian trường học đang bị tạm ngưng.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> ReactivateSchool(
        Guid schoolId,
        CancellationToken cancellationToken) =>
        await Execute(new ReactivateSchoolCommand(schoolId),
            (success, message) => new OperationResult(schoolId, success ? "success" : "failed", message), cancellationToken);

    [HttpPost("schools/{schoolId:guid}/membership-changes")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Change school membership / Đổi gói thành viên trường học")]
    /// <summary>
    ///     Assigns a service package or membership tier to the school.
    /// <para>VI: Gán gói dịch vụ hoặc cấp thành viên cho trường học.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> ChangeSchoolMembership(
        Guid schoolId, [FromBody] ServicePackageRequest request, CancellationToken cancellationToken) =>
        await Execute(new ChangeSchoolMembershipCommand(schoolId, request.Name),
            (success, message) => new OperationResult(schoolId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpPost("companies/{companyId:guid}/staff-invitations")]
    [EndpointSummary("Invite company staff / Mời nhân viên công ty")]
    /// <summary>
    ///     Sends an invitation email and creates a pending staff membership.
    /// <para>VI: Gửi email mời và tạo trạng thái thành viên nhân viên đang chờ xác nhận.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> InviteStaff(
        Guid companyId, [FromBody] OrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new InviteOrganizationMemberCommand(companyId, request.Email,
            OrganizationMemberType.Staff), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OperationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new OperationResult(result.Data, "success", result.Message) : null));
    }

    [HttpPost("schools/{schoolId:guid}/teacher-invitations")]
    [EndpointSummary("Invite school teacher / Mời giáo viên")]
    /// <summary>
    ///     Sends a teacher invitation and creates a pending school membership.
    /// <para>VI: Gửi lời mời giáo viên và tạo trạng thái thành viên trường học đang chờ xác
    ///     nhận.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> InviteTeacher(
        Guid schoolId, [FromBody] OrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new InviteOrganizationMemberCommand(schoolId, request.Email,
            OrganizationMemberType.Teacher), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OperationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new OperationResult(result.Data, "success", result.Message) : null));
    }

    [HttpPost("schools/{schoolId:guid}/student-enrollments")]
    [EndpointSummary("Enroll school student / Ghi danh học viên")]
    /// <summary>
    ///     Enrolls a student in a school using the supplied email and membership data.
    /// <para>VI: Ghi danh học viên vào trường bằng email và thông tin thành viên được cung
    ///     cấp.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> EnrollStudent(
        Guid schoolId, [FromBody] OrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new InviteOrganizationMemberCommand(schoolId, request.Email,
            OrganizationMemberType.Student), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OperationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new OperationResult(result.Data, "success", result.Message) : null));
    }

    [HttpPost("invitations/{invitationToken}/accept")]
    [AllowAnonymous]
    [EndpointSummary("Accept organization invitation / Chấp nhận lời mời tổ chức")]
    /// <summary>
    ///     Validates an invitation token and activates the invited organization membership.
    /// <para>VI: Xác thực token lời mời và kích hoạt tư cách thành viên tổ chức được mời.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> AcceptInvitation(
        string invitationToken, CancellationToken cancellationToken) =>
        await Execute(new AcceptOrganizationInvitationCommand(invitationToken),
            memberId => new OperationResult(memberId, "success", "Đã chấp nhận lời mời."), cancellationToken);

    [HttpGet("companies/{companyId:guid}/staff")]
    [EndpointSummary("List company staff / Liệt kê nhân viên công ty")]
    /// <summary>
    ///     Returns a paged staff directory filtered by membership status.
    /// <para>VI: Trả về danh sách nhân viên phân trang, có lọc theo trạng thái thành viên.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<OrganizationMemberResult>>>> ListStaff(
        Guid companyId, [FromQuery] string? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        await Execute(new ListCompanyStaffQuery(companyId, status, page, pageSize),
            result => new PageResult<OrganizationMemberResult>(
                result.Items.Select(item => new OrganizationMemberResult(item.AccountId,
                    string.Join(" ", item.FirstName, item.LastName).Trim(), item.Email,
                    "Staff", item.IsActive ? "Active" : "Inactive", item.DepartmentRole)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    [HttpPatch("companies/{companyId:guid}/staff/{staffId:guid}/department-role")]
    [EndpointSummary("Assign staff department role / Phân công bộ phận nhân sự")]
    /// <summary>
    ///     Assigns an active company staff member to a department. Only that company's administrator may assign roles.
    /// <para>VI: Phân công nhân sự đang hoạt động vào một bộ phận; chỉ quản trị viên công ty đó được phép.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> AssignStaffDepartmentRole(
        Guid companyId, Guid staffId, [FromBody] StaffDepartmentRoleRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new AssignStaffDepartmentRoleCommand(companyId, staffId, request.DepartmentRole),
            (success, message) => new OperationResult(staffId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpPatch("companies/{companyId:guid}/staff/{staffId:guid}/recruitment-permission")]
    [EndpointSummary("Set staff recruitment permission / Cập nhật quyền tuyển dụng của nhân viên")]
    /// <summary>
    ///     Enables or disables a staff member's access to recruitment management.
    /// <para>VI: Bật hoặc tắt quyền quản lý tuyển dụng của một nhân viên.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> SetStaffRecruitmentPermission(
        Guid companyId, Guid staffId, [FromBody] OrganizationPermissionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new SetStaffRecruitmentPermissionCommand(companyId, staffId, request.CanManageRecruitment),
            (success, message) => new OperationResult(staffId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpGet("me/recruitment-access")]
    [EndpointSummary("Get my recruitment access / Lấy quyền tuyển dụng của tôi")]
    /// <summary>
    ///     Returns recruitment permissions for the currently authenticated organization member.
    /// <para>VI: Trả về quyền tuyển dụng của thành viên tổ chức đang đăng nhập.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<RecruitmentAccessDto>>> GetRecruitmentAccess(
        CancellationToken cancellationToken) =>
        await Execute(new GetRecruitmentAccessQuery(), result => result, cancellationToken);

    [HttpGet("schools/{schoolId:guid}/teachers")]
    [EndpointSummary("List school teachers / Liệt kê giáo viên")]
    /// <summary>
    ///     Returns a paged teacher directory for school administration.
    /// <para>VI: Trả về danh sách giáo viên phân trang để trường quản lý.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<OrganizationMemberResult>>>> ListTeachers(
        Guid schoolId, [FromQuery] string? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        await Execute(new ListSchoolMembersQuery(schoolId, "Teacher", status, page, pageSize),
            result => new PageResult<OrganizationMemberResult>(
                result.Items.Select(item => new OrganizationMemberResult(item.AccountId,
                    string.Join(" ", item.FirstName, item.LastName).Trim(), item.Email,
                    "Teacher", item.IsActive ? "Active" : "Inactive")).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    [HttpGet("schools/{schoolId:guid}/students")]
    [EndpointSummary("List school students / Liệt kê học viên")]
    /// <summary>
    ///     Returns a paged student directory for school administration.
    /// <para>VI: Trả về danh sách học viên phân trang để trường quản lý.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<OrganizationMemberResult>>>> ListStudents(
        Guid schoolId, [FromQuery] string? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        await Execute(new ListSchoolMembersQuery(schoolId, "Student", status, page, pageSize),
            result => new PageResult<OrganizationMemberResult>(
                result.Items.Select(item => new OrganizationMemberResult(item.AccountId,
                    string.Join(" ", item.FirstName, item.LastName).Trim(), item.Email,
                    "Student", item.IsActive ? "Active" : "Inactive")).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    [HttpGet("schools/{schoolId:guid}/student-nominations")]
    [EndpointSummary("List school student nominations / Liệt kê đề cử học viên của trường")]
    /// <summary>
    ///     Lists student nominations created by the school and their current status.
    /// <para>VI: Liệt kê đề cử học viên do trường tạo cùng trạng thái hiện tại.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<StudentNominationResult>>>> ListSchoolStudentNominations(
        Guid schoolId, CancellationToken cancellationToken) =>
        await Execute(new ListSchoolStudentNominationsQuery(schoolId), result =>
        {
            var items = result.Items.Select(item => new StudentNominationResult(
                item.Id, item.StudentId, item.StudentName, item.TargetCompanyId,
                item.TargetCompanyName, item.Status, item.DecisionReason, item.CreatedAtUtc)).ToArray();
            return new PageResult<StudentNominationResult>(items, 1, items.Length, items.Length);
        }, cancellationToken);

    [HttpGet("schools/{schoolId:guid}/nomination-companies")]
    [EndpointSummary("List companies available for nominations / Liệt kê công ty nhận đề cử")]
    /// <summary>
    ///     Lists companies that can receive student nominations from this school.
    /// <para>VI: Liệt kê công ty có thể nhận đề cử học viên từ trường này.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<NominationCompanyDto>>>> ListNominationCompanies(
        Guid schoolId, [FromQuery] int page = 1, [FromQuery] int pageSize = 100,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListNominationCompaniesQuery(schoolId, page, pageSize),
            result => new PageResult<NominationCompanyDto>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    [HttpGet("schools/{schoolId:guid}/teachers/{teacherId:guid}/student-nomination-candidates")]
    [EndpointSummary(
        "List eligible student nomination candidates / " +
        "Liệt kê học viên đủ điều kiện đề cử")]
    /// <summary>
    ///     Lists students the selected teacher is permitted to nominate to a company.
    /// <para>VI: Liệt kê học viên mà giáo viên được chọn có quyền đề cử đến công ty.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<TeacherNominationCandidateDto>>>> ListTeacherNominationCandidates(
        Guid schoolId, Guid teacherId, CancellationToken cancellationToken) =>
        await Execute(new ListTeacherNominationCandidatesQuery(schoolId, teacherId), result =>
            new PageResult<TeacherNominationCandidateDto>(
                result.Items.ToArray(), 1, result.Items.Count, result.Items.Count), cancellationToken);

    [HttpPost("schools/{schoolId:guid}/student-nominations")]
    [EndpointSummary("Create student nomination / Tạo đề cử học viên")]
    /// <summary>
    ///     Creates a student nomination for a selected company and records its initial status.
    /// <para>VI: Tạo đề cử học viên cho công ty được chọn và ghi nhận trạng thái ban đầu.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<StudentNominationResult>>> CreateStudentNomination(
        Guid schoolId, [FromBody] StudentNominationRequest request,
        CancellationToken cancellationToken)
    {
        var created = await Mediator.Send(new CreateStudentNominationCommand(schoolId,
            new CreateStudentNominationRequest(request.StudentId, request.TeacherId,
                request.CompanyId, request.Source, request.TargetPosition, request.Skills,
                request.Achievement, request.StudentConsentConfirmed)), cancellationToken);
        if (!created.IsSuccess)
            return StatusCode(GetStatusCode(created.Status), new ApiResult<StudentNominationResult>(
                false, created.Status.ToString().ToLowerInvariant(), created.Message, null));

        var listed = await Mediator.Send(new ListSchoolStudentNominationsQuery(schoolId), cancellationToken);
        var item = listed.Data?.Items.SingleOrDefault(nomination => nomination.Id == created.Data);
        if (!listed.IsSuccess || item is null)
            return StatusCode(GetStatusCode(listed.Status), new ApiResult<StudentNominationResult>(
                false, listed.Status.ToString().ToLowerInvariant(), listed.Message, null));
        return StatusCode(StatusCodes.Status200OK, new ApiResult<StudentNominationResult>(
            true, "success", created.Message,
            new StudentNominationResult(item.Id, item.StudentId, item.StudentName,
                item.TargetCompanyId, item.TargetCompanyName, item.Status,
                item.DecisionReason, item.CreatedAtUtc)));
    }

    [HttpPost("schools/{schoolId:guid}/student-nominations/{nominationId:guid}/forward")]
    [EndpointSummary("Forward student nomination / Chuyển đề cử học viên")]
    /// <summary>
    ///     Forwards a pending school nomination to its selected company for review.
    /// <para>VI: Chuyển đề cử đang chờ của trường đến công ty được chọn để xem xét.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<StudentNominationResult>>> ForwardStudentNomination(
        Guid schoolId, Guid nominationId,
        [FromBody] TaskMind.ApplicationLayer.Models.Organizations.ForwardStudentNominationRequest request,
        CancellationToken cancellationToken)
    {
        var forwarded = await Mediator.Send(new ForwardStudentNominationCommand(
            schoolId, nominationId, request.CompanyId), cancellationToken);
        if (!forwarded.IsSuccess)
            return StatusCode(GetStatusCode(forwarded.Status), new ApiResult<StudentNominationResult>(
                false, forwarded.Status.ToString().ToLowerInvariant(), forwarded.Message, null));

        var listed = await Mediator.Send(new ListSchoolStudentNominationsQuery(schoolId), cancellationToken);
        var item = listed.Data?.Items.SingleOrDefault(nomination => nomination.Id == nominationId);
        if (!listed.IsSuccess || item is null)
            return StatusCode(GetStatusCode(listed.Status), new ApiResult<StudentNominationResult>(
                false, listed.Status.ToString().ToLowerInvariant(), listed.Message, null));
        return StatusCode(StatusCodes.Status200OK, new ApiResult<StudentNominationResult>(
            true, "success", forwarded.Message,
            new StudentNominationResult(item.Id, item.StudentId, item.StudentName,
                item.TargetCompanyId, item.TargetCompanyName, item.Status,
                item.DecisionReason, item.CreatedAtUtc)));
    }

    [HttpGet("companies/{companyId:guid}/student-nominations")]
    [EndpointSummary("List company student nominations / Liệt kê đề cử học viên gửi đến công ty")]
    /// <summary>
    ///     Lists incoming student nominations for company recruitment staff.
    /// <para>VI: Liệt kê đề cử học viên gửi đến cho bộ phận tuyển dụng công ty.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<StudentNominationResult>>>> ListCompanyStudentNominations(
        Guid companyId, CancellationToken cancellationToken) =>
        await Execute(new ListCompanyStudentNominationsQuery(companyId), result =>
        {
            var items = result.Items.Select(item => new StudentNominationResult(
                item.Id, item.StudentId, item.StudentName, item.TargetCompanyId,
                item.TargetCompanyName, item.Status, item.DecisionReason, item.CreatedAtUtc)).ToArray();
            return new PageResult<StudentNominationResult>(items, 1, items.Length, items.Length);
        }, cancellationToken);

    [HttpPatch("companies/{companyId:guid}/student-nominations/{nominationId:guid}/decision")]
    [EndpointSummary("Decide student nomination / Ra quyết định về đề cử học viên")]
    /// <summary>
    ///     Accepts or declines a nomination and stores the company's decision note.
    /// <para>VI: Chấp nhận hoặc từ chối đề cử và lưu ghi chú quyết định của công ty.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<StudentNominationResult>>> DecideStudentNomination(
        Guid companyId, Guid nominationId, [FromBody] NominationDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var status = request.Decision.Trim().ToLowerInvariant() switch
        {
            "accept" or "accepted" or "approve" or "approved" => "InterviewInvited",
            "reject" or "rejected" or "decline" or "declined" => "Rejected",
            _ => null
        };
        if (status is null)
            return StatusCode(StatusCodes.Status400BadRequest,
                new ApiResult<StudentNominationResult>(false, "failed",
                    "Quyết định đề cử không hợp lệ.", null));

        var decided = await Mediator.Send(new DecideStudentNominationCommand(
            companyId, nominationId, new DecideStudentNominationRequest(status, request.Note)),
            cancellationToken);
        if (!decided.IsSuccess)
            return StatusCode(GetStatusCode(decided.Status), new ApiResult<StudentNominationResult>(
                false, decided.Status.ToString().ToLowerInvariant(), decided.Message, null));

        var listed = await Mediator.Send(new ListCompanyStudentNominationsQuery(companyId), cancellationToken);
        var item = listed.Data?.Items.SingleOrDefault(nomination => nomination.Id == nominationId);
        if (!listed.IsSuccess || item is null)
            return StatusCode(GetStatusCode(listed.Status), new ApiResult<StudentNominationResult>(
                false, listed.Status.ToString().ToLowerInvariant(), listed.Message, null));
        return StatusCode(StatusCodes.Status200OK, new ApiResult<StudentNominationResult>(
            true, "success", decided.Message,
            new StudentNominationResult(item.Id, item.StudentId, item.StudentName,
                item.TargetCompanyId, item.TargetCompanyName, item.Status,
                item.DecisionReason, item.CreatedAtUtc)));
    }

    [HttpGet("companies/{companyId:guid}/collaboration-requests")]
    [EndpointSummary("List company collaboration requests / Liệt kê yêu cầu hợp tác công ty")]
    /// <summary>
    ///     Lists collaboration proposals received by a company from other companies.
    /// <para>VI: Liệt kê đề xuất hợp tác công ty nhận được từ các công ty khác.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<PageResult<CompanyCollaborationRequestDto>>>> ListCompanyCollaborationRequests(
        Guid companyId, CancellationToken cancellationToken) =>
        await Execute(new ListCompanyCollaborationRequestsQuery(companyId),
            result => new PageResult<CompanyCollaborationRequestDto>(
                result.Items.ToArray(), 1, Math.Max(1, result.Items.Count), result.Items.Count), cancellationToken);

    [HttpPost("companies/{companyId:guid}/collaboration-requests")]
    [EndpointSummary("Create company collaboration request / Tạo yêu cầu hợp tác công ty")]
    /// <summary>
    ///     Creates a collaboration proposal from the current company to the recipient company.
    /// <para>VI: Tạo đề xuất hợp tác từ công ty hiện tại đến công ty nhận.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> CreateCompanyCollaborationRequest(
        Guid companyId, [FromBody] CreateCompanyCollaborationRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new CreateCompanyCollaborationRequestCommand(companyId, request),
            id => new OperationResult(id, "Pending", "Đã gửi yêu cầu hợp tác."), cancellationToken);

    [HttpPatch("companies/{companyId:guid}/collaboration-requests/{requestId:guid}/decision")]
    [EndpointSummary("Decide collaboration request / Xử lý yêu cầu hợp tác")]
    /// <summary>
    ///     Accepts or declines a collaboration proposal and records the response.
    /// <para>VI: Chấp nhận hoặc từ chối đề xuất hợp tác và ghi nhận phản hồi.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> DecideCompanyCollaborationRequest(
        Guid companyId, Guid requestId, [FromBody] NominationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new DecideCompanyCollaborationRequestCommand(companyId, requestId,
                new TaskMind.ApplicationLayer.Features.Organizations.DecideCompanyCollaborationRequest(
                    request.Decision, request.Note)),
            (success, message) => new OperationResult(requestId,
                request.Decision, message), cancellationToken);

    [HttpPost("companies/{companyId:guid}/staff/{staffId:guid}/deactivation")]
    [EndpointSummary("Deactivate company staff / Vô hiệu hóa nhân viên công ty")]
    /// <summary>
    ///     Deactivates a staff membership without deleting its audit history.
    /// <para>VI: Vô hiệu hóa thành viên nhân viên nhưng giữ lại lịch sử kiểm toán.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> DeactivateStaff(
        Guid companyId, Guid staffId, CancellationToken cancellationToken) =>
        await Execute(new DeactivateOrganizationMemberCommand(companyId, staffId, "Staff"),
            (success, message) => new OperationResult(staffId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpPost("schools/{schoolId:guid}/teachers/{teacherId:guid}/deactivation")]
    [EndpointSummary("Deactivate school teacher / Vô hiệu hóa giáo viên")]
    /// <summary>
    ///     Deactivates a teacher membership while preserving school records.
    /// <para>VI: Vô hiệu hóa thành viên giáo viên nhưng vẫn giữ hồ sơ của trường.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> DeactivateTeacher(
        Guid schoolId, Guid teacherId, CancellationToken cancellationToken) =>
        await Execute(new DeactivateOrganizationMemberCommand(schoolId, teacherId, "Teacher"),
            (success, message) => new OperationResult(teacherId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpPost("schools/{schoolId:guid}/students/{studentId:guid}/deactivation")]
    [EndpointSummary("Deactivate school student / Vô hiệu hóa học viên")]
    /// <summary>
    ///     Deactivates a student membership while preserving academic history.
    /// <para>VI: Vô hiệu hóa thành viên học viên nhưng vẫn giữ lịch sử học tập.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> DeactivateStudent(
        Guid schoolId, Guid studentId, CancellationToken cancellationToken) =>
        await Execute(new DeactivateOrganizationMemberCommand(schoolId, studentId, "Student"),
            (success, message) => new OperationResult(studentId, success ? "success" : "failed", message),
            cancellationToken);

    [HttpPost("schools/{schoolId:guid}/students/{studentId:guid}/transfers")]
    [EndpointSummary("Transfer school student / Chuyển trường cho học viên")]
    /// <summary>
    ///     Transfers a student to another school and updates their organization membership.
    /// <para>VI: Chuyển học viên sang trường khác và cập nhật thành viên tổ chức tương ứng.</para>
    /// </summary>
    public async Task<ActionResult<ApiResult<OperationResult>>> TransferStudent(
        Guid schoolId, Guid studentId, [FromBody] StudentTransferRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new TransferStudentCommand(schoolId, studentId, request.TargetSchoolId),
            (success, message) => new OperationResult(studentId, success ? "success" : "failed", message),
            cancellationToken);
}
