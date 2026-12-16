using Microsoft.AspNetCore.Mvc;
using MediatR;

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
    public ActionResult<ApiResult<DashboardResult>> GetDashboard(Guid companyId) =>
        NotImplemented<DashboardResult>(nameof(GetDashboard));

    /// <summary>
    ///     Returns editable organization information for the company settings screen.
    /// <para>VI: Trả về thông tin tổ chức có thể chỉnh sửa trong phần cài đặt công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/information")]
    [EndpointSummary("Get company information / Lấy thông tin công ty")]
    public ActionResult<ApiResult<OrganizationResult>> GetInformation(Guid companyId) =>
        NotImplemented<OrganizationResult>(nameof(GetInformation));

    /// <summary>
    ///     Updates the company's public information and contact details.
    /// <para>VI: Cập nhật thông tin công khai và thông tin liên hệ của công ty.</para>
    /// </summary>
    [HttpPatch("companies/{companyId:guid}/information")]
    [EndpointSummary("Update company information / Cập nhật thông tin công ty")]
    public ActionResult<ApiResult<OrganizationResult>> UpdateInformation(Guid companyId, [FromBody] OrganizationRequest request) =>
        NotImplemented<OrganizationResult>(nameof(UpdateInformation));

    /// <summary>
    ///     Invites a new staff member to the company.
    /// <para>VI: Gửi lời mời một nhân viên mới vào công ty.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/staff")]
    [EndpointSummary("Invite company staff / Mời nhân viên vào công ty")]
    public ActionResult<ApiResult<OperationResult>> InviteStaff(Guid companyId, [FromBody] OrganizationMemberRequest request) =>
        NotImplemented<OperationResult>(nameof(InviteStaff));

    /// <summary>
    ///     Returns financial entries and totals for the requested period.
    /// <para>VI: Trả về các khoản thu chi và tổng số liệu trong kỳ được yêu cầu.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/financials")]
    [EndpointSummary("Get company financials / Lấy dữ liệu tài chính công ty")]
    public ActionResult<ApiResult<ReportResult>> GetFinancials(
        Guid companyId, [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] string? category) =>
        NotImplemented<ReportResult>(nameof(GetFinancials));

    /// <summary>
    ///     Creates a finance entry to track an income or expense.
    /// <para>VI: Tạo một khoản mục tài chính để theo dõi thu nhập hoặc chi phí.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/financials")]
    [EndpointSummary("Create company financial entry / Tạo khoản mục tài chính công ty")]
    public ActionResult<ApiResult<ReportRowResult>> CreateFinancialEntry(Guid companyId, [FromBody] ReportRowResult request) =>
        NotImplemented<ReportRowResult>(nameof(CreateFinancialEntry));

    /// <summary>
    ///     Generates a company report for a date range and optional category.
    /// <para>VI: Tạo báo cáo công ty theo khoảng thời gian và danh mục tùy chọn.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/reports")]
    [EndpointSummary("Generate company report / Tạo báo cáo công ty")]
    public ActionResult<ApiResult<ReportResult>> GenerateReport(Guid companyId, [FromBody] ReportRequest request) =>
        NotImplemented<ReportResult>(nameof(GenerateReport));

    /// <summary>
    ///     Lists service or exchange contracts associated with a company.
    /// <para>VI: Liệt kê hợp đồng dịch vụ hoặc trao đổi của công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/contracts")]
    [EndpointSummary("List company contracts / Liệt kê hợp đồng công ty")]
    public ActionResult<ApiResult<PageResult<ContractResult>>> ListContracts(
        Guid companyId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<ContractResult>>(nameof(ListContracts));

    /// <summary>
    ///     Creates a contract proposal for company and partner review.
    /// <para>VI: Tạo đề xuất hợp đồng để công ty và đối tác xem xét.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/contracts")]
    [EndpointSummary("Create company contract / Tạo hợp đồng công ty")]
    public ActionResult<ApiResult<ContractResult>> CreateContract(Guid companyId, [FromBody] ContractRequest request) =>
        NotImplemented<ContractResult>(nameof(CreateContract));

    /// <summary>
    ///     Changes a contract state, for example accepting, completing or disputing it.
    /// <para>VI: Thay đổi trạng thái hợp đồng, chẳng hạn chấp nhận, hoàn tất hoặc khiếu nại.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/contracts/{contractId:guid}/decisions")]
    [EndpointSummary("Update company contract status / Cập nhật trạng thái hợp đồng")]
    public ActionResult<ApiResult<ContractResult>> UpdateContractStatus(
        Guid companyId, Guid contractId, [FromBody] NominationDecisionRequest request) =>
        NotImplemented<ContractResult>(nameof(UpdateContractStatus));

    /// <summary>
    ///     Lists appointments and interviews scheduled by the company.
    /// <para>VI: Liệt kê lịch hẹn và phỏng vấn do công ty lên lịch.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/appointments")]
    [EndpointSummary("List company appointments / Liệt kê lịch hẹn công ty")]
    public ActionResult<ApiResult<PageResult<ScheduleEntryResult>>> ListAppointments(
        Guid companyId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to) =>
        NotImplemented<PageResult<ScheduleEntryResult>>(nameof(ListAppointments));

    /// <summary>
    ///     Schedules an appointment or interview and optionally links it to a related record.
    /// <para>VI: Lên lịch hẹn hoặc phỏng vấn và tùy chọn liên kết với hồ sơ liên quan.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/appointments")]
    [EndpointSummary("Create company appointment / Tạo lịch hẹn công ty")]
    public ActionResult<ApiResult<ScheduleEntryResult>> CreateAppointment(
        Guid companyId, [FromBody] ScheduleEntryRequest request) =>
        NotImplemented<ScheduleEntryResult>(nameof(CreateAppointment));
}
