using Microsoft.AspNetCore.Mvc;
using MediatR;
using TaskMind.ApplicationLayer.Features.Dashboards;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Organizations;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Supports company workspace areas for information, staff, finance, contracts and
///     appointments.
/// <para>VI: Hỗ trợ các khu vực thông tin, nhân sự, tài chính, hợp đồng và lịch hẹn của không
///     gian công ty.</para>
/// </summary>
public sealed class CompaniesController : ApiScaffoldControllerBase
{
    public CompaniesController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Returns company overview figures and recent activity.
    /// <para>VI: Trả về các chỉ số tổng quan và hoạt động gần đây của công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/dashboard")]
    [EndpointSummary("Get company dashboard / Lấy bảng điều khiển công ty")]
    public Task<ActionResult<ApiResult<DashboardResult>>> GetDashboard(
        Guid companyId,
        CancellationToken cancellationToken) =>
        Execute(new GetRoleDashboardQuery("AdminCompany"), result => result, cancellationToken);

    /// <summary>
    ///     Returns editable organization information for the company settings screen.
    /// <para>VI: Trả về thông tin tổ chức có thể chỉnh sửa trong phần cài đặt công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/information")]
    [EndpointSummary("Get company information / Lấy thông tin công ty")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> GetInformation(
        Guid companyId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetCompanyQuery(companyId), cancellationToken);
        var data = result.Data;
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OrganizationResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            data is null ? null : new OrganizationResult(data.Id, data.Name, "Company", data.Email, data.Phone, "Active")));
    }

    /// <summary>
    ///     Updates the company's public information and contact details.
    /// <para>VI: Cập nhật thông tin công khai và thông tin liên hệ của công ty.</para>
    /// </summary>
    [HttpPatch("companies/{companyId:guid}/information")]
    [EndpointSummary("Update company information / Cập nhật thông tin công ty")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> UpdateInformation(
        Guid companyId, [FromBody] OrganizationRequest request,
        CancellationToken cancellationToken)
    {
        var update = await Mediator.Send(new UpdateCompanyCommand(companyId,
            new OrganizationUpdateDto(request.Name, string.Empty, request.Email, request.Phone,
                new OrganizationAddressDto(request.Address, string.Empty, string.Empty))), cancellationToken);
        if (!update.IsSuccess)
            return StatusCode(GetStatusCode(update.Status), new ApiResult<OrganizationResult>(
                false, update.Status.ToString().ToLowerInvariant(), update.Message, null));
        return await GetInformation(companyId, cancellationToken);
    }

    /// <summary>
    ///     Invites a new staff member to the company.
    /// <para>VI: Gửi lời mời một nhân viên mới vào công ty.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/staff")]
    [EndpointSummary("Invite company staff / Mời nhân viên vào công ty")]
    public async Task<ActionResult<ApiResult<OperationResult>>> InviteStaff(
        Guid companyId, [FromBody] OrganizationMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new InviteOrganizationMemberCommand(
            companyId, request.Email, OrganizationMemberType.Staff), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OperationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new OperationResult(result.Data, "success", result.Message) : null));
    }

    /// <summary>
    ///     Returns financial entries and totals for the requested period.
    /// <para>VI: Trả về các khoản thu chi và tổng số liệu trong kỳ được yêu cầu.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/financials")]
    [EndpointSummary("Get company financials / Lấy dữ liệu tài chính công ty")]
    public Task<ActionResult<ApiResult<ReportResult>>> GetFinancials(
        Guid companyId, [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] string? category,
        CancellationToken cancellationToken = default) =>
        Execute(new GetCompanyFinancialReportQuery(companyId, from, to, category), result => result, cancellationToken);

    /// <summary>
    ///     Creates a finance entry to track an income or expense.
    /// <para>VI: Tạo một khoản mục tài chính để theo dõi thu nhập hoặc chi phí.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/financials")]
    [EndpointSummary("Create company financial entry / Tạo khoản mục tài chính công ty")]
    public Task<ActionResult<ApiResult<ReportRowResult>>> CreateFinancialEntry(
        Guid companyId, [FromBody] TaskMind.ApplicationLayer.Models.Companies.CreateCompanyFinancialEntryRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateCompanyFinancialEntryCommand(companyId, request), result => result, cancellationToken);

    /// <summary>
    ///     Generates a company report for a date range and optional category.
    /// <para>VI: Tạo báo cáo công ty theo khoảng thời gian và danh mục tùy chọn.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/reports")]
    [EndpointSummary("Generate company report / Tạo báo cáo công ty")]
    public Task<ActionResult<ApiResult<ReportResult>>> GenerateReport(
        Guid companyId, [FromBody] ReportRequest request,
        CancellationToken cancellationToken) =>
        Execute(new GenerateCompanyReportCommand(companyId, request), result => result, cancellationToken);

    /// <summary>
    ///     Lists service or exchange contracts associated with a company.
    /// <para>VI: Liệt kê hợp đồng dịch vụ hoặc trao đổi của công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/contracts")]
    [EndpointSummary("List company contracts / Liệt kê hợp đồng công ty")]
    public Task<ActionResult<ApiResult<PageResult<ContractResult>>>> ListContracts(
        Guid companyId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListCompanyContractsQuery(companyId, status, page, pageSize), result => result, cancellationToken);

    /// <summary>
    ///     Creates a contract proposal for company and partner review.
    /// <para>VI: Tạo đề xuất hợp đồng để công ty và đối tác xem xét.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/contracts")]
    [EndpointSummary("Create company contract / Tạo hợp đồng công ty")]
    public Task<ActionResult<ApiResult<ContractResult>>> CreateContract(
        Guid companyId, [FromBody] ContractRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateCompanyContractCommand(companyId, request), result => result, cancellationToken);

    /// <summary>
    ///     Changes a contract state, for example accepting, completing or disputing it.
    /// <para>VI: Thay đổi trạng thái hợp đồng, chẳng hạn chấp nhận, hoàn tất hoặc khiếu nại.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/contracts/{contractId:guid}/decisions")]
    [EndpointSummary("Update company contract status / Cập nhật trạng thái hợp đồng")]
    public Task<ActionResult<ApiResult<ContractResult>>> UpdateContractStatus(
        Guid companyId, Guid contractId, [FromBody] NominationDecisionRequest request,
        CancellationToken cancellationToken) =>
        Execute(new DecideCompanyContractCommand(companyId, contractId, request.Decision), result => result, cancellationToken);

    /// <summary>
    ///     Lists appointments and interviews scheduled by the company.
    /// <para>VI: Liệt kê lịch hẹn và phỏng vấn do công ty lên lịch.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/appointments")]
    [EndpointSummary("List company appointments / Liệt kê lịch hẹn công ty")]
    public Task<ActionResult<ApiResult<PageResult<ScheduleEntryResult>>>> ListAppointments(
        Guid companyId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        CancellationToken cancellationToken = default) =>
        Execute(new ListCompanyAppointmentsQuery(companyId, from, to), result => result, cancellationToken);

    /// <summary>
    ///     Schedules an appointment or interview and optionally links it to a related record.
    /// <para>VI: Lên lịch hẹn hoặc phỏng vấn và tùy chọn liên kết với hồ sơ liên quan.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/appointments")]
    [EndpointSummary("Create company appointment / Tạo lịch hẹn công ty")]
    public Task<ActionResult<ApiResult<ScheduleEntryResult>>> CreateAppointment(
        Guid companyId, [FromBody] ScheduleEntryRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateCompanyAppointmentCommand(companyId, request), result => result, cancellationToken);

    /// <summary>
    ///     Completes or cancels an appointment visible to the authenticated PM or HR member.
    /// <para>VI: Hoàn tất hoặc hủy lịch hẹn theo phạm vi của nhân sự PM hoặc HR đang đăng nhập.</para>
    /// </summary>
    [HttpPatch("companies/{companyId:guid}/appointments/{appointmentId:guid}/status")]
    [EndpointSummary("Update company appointment status / Cập nhật trạng thái lịch hẹn")]
    public Task<ActionResult<ApiResult<ScheduleEntryResult>>> UpdateAppointmentStatus(
        Guid companyId,
        Guid appointmentId,
        [FromBody] CompanyAppointmentStatusRequest request,
        CancellationToken cancellationToken) =>
        Execute(new UpdateCompanyAppointmentStatusCommand(companyId, appointmentId, request),
            result => result, cancellationToken);
}
