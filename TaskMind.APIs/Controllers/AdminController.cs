using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using TaskMind.ApplicationLayer.Features.Billing;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.ApplicationLayer.Features.Dashboards;
using TaskMind.ApplicationLayer.Features.Administration;
using TaskMind.ApplicationLayer.Features.Communication;
using TaskMind.ApplicationLayer.Features.Skills;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Administration endpoints for accounts, packages, billing, workflows and moderation.
/// <para>VI: Các API quản trị tài khoản, gói dịch vụ, thanh toán, quy trình và kiểm duyệt.</para>
/// </summary>
[Authorize(Roles = "Admin")]
public sealed class AdminController : ApiScaffoldControllerBase
{
    public AdminController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Lists account records using role, status and text filters.
    /// <para>VI: Liệt kê tài khoản theo bộ lọc vai trò, trạng thái và nội dung tìm kiếm.</para>
    /// </summary>
    [HttpGet("admin/accounts")]
    [EndpointSummary("List accounts / Liệt kê tài khoản")]
    public Task<ActionResult<ApiResult<PageResult<AdminAccountResult>>>> ListAccounts(
        [FromQuery] string? role, [FromQuery] string? status, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListAdminAccountsQuery(role, status, search, page, pageSize),
            result => new PageResult<AdminAccountResult>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Updates an account's active status, roles or recorded administrative reason.
    /// <para>VI: Cập nhật trạng thái hoạt động, vai trò hoặc lý do quản trị của tài khoản.</para>
    /// </summary>
    [HttpPatch("admin/accounts/{accountId:guid}")]
    [EndpointSummary("Update account / Cập nhật tài khoản")]
    public Task<ActionResult<ApiResult<AdminAccountResult>>> UpdateAccount(
        Guid accountId, [FromBody] AdminAccountUpdateRequest request,
        CancellationToken cancellationToken) =>
        Execute(new UpdateAdminAccountCommand(accountId, request), result => result, cancellationToken);

    /// <summary>
    ///     Lists pending account requests for approval or rejection.
    /// <para>VI: Liệt kê các yêu cầu tài khoản đang chờ phê duyệt hoặc từ chối.</para>
    /// </summary>
    [HttpGet("admin/account-requests")]
    [EndpointSummary("List account requests / Liệt kê yêu cầu tài khoản")]
    public ActionResult<ApiResult<PageResult<AdminAccountRequestResult>>> ListAccountRequests(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<AdminAccountRequestResult>>(nameof(ListAccountRequests));

    /// <summary>
    ///     Lists company and school workspaces with filters for review and account management.
    /// <para>VI: Liệt kê không gian công ty và trường học theo bộ lọc để xem xét và quản lý
    ///     tài khoản.</para>
    /// </summary>
    [HttpGet("admin/organizations")]
    [EndpointSummary("List organizations / Liệt kê tổ chức")]
    public Task<ActionResult<ApiResult<PageResult<OrganizationManagementResult>>>> ListOrganizations(
        [FromQuery] string? type, [FromQuery] string? status,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListAdminOrganizationsQuery(type, status, page, pageSize),
            result => new PageResult<OrganizationManagementResult>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Changes an organization's active or suspended status and records the reason.
    /// <para>VI: Thay đổi trạng thái hoạt động hoặc tạm ngưng của tổ chức và lưu lý do.</para>
    /// </summary>
    [HttpPatch("admin/organizations/{organizationId:guid}/status")]
    [EndpointSummary("Update organization status / Cập nhật trạng thái tổ chức")]
    public Task<ActionResult<ApiResult<OrganizationManagementResult>>> UpdateOrganizationStatus(
        Guid organizationId, [FromBody] OrganizationStatusRequest request,
        CancellationToken cancellationToken) =>
        Execute(new UpdateAdminOrganizationStatusCommand(organizationId, request),
            result => result, cancellationToken);

    /// <summary>
    ///     Approves or rejects an account request and records the administrative decision.
    /// <para>VI: Phê duyệt hoặc từ chối yêu cầu tài khoản và ghi nhận quyết định quản trị.</para>
    /// </summary>
    [HttpPost("admin/account-requests/{requestId:guid}/decision")]
    [EndpointSummary("Decide account request / Xử lý yêu cầu tài khoản")]
    public ActionResult<ApiResult<OperationResult>> DecideAccountRequest(
        Guid requestId, [FromBody] ModerationDecisionRequest request) =>
        NotImplemented<OperationResult>(nameof(DecideAccountRequest));

    /// <summary>
    ///     Returns platform-wide metrics for the administrator overview.
    /// <para>VI: Trả về các chỉ số toàn nền tảng cho trang tổng quan quản trị viên.</para>
    /// </summary>
    [HttpGet("admin/dashboard")]
    [EndpointSummary("Get admin dashboard / Lấy bảng điều khiển quản trị")]
    public Task<ActionResult<ApiResult<DashboardResult>>> GetDashboard(
        CancellationToken cancellationToken) =>
        Execute(new GetRoleDashboardQuery("Admin"), result => result, cancellationToken);

    /// <summary>
    ///     Returns project activity and project status totals for the administrator overview.
    /// <para>VI: Trả về hoạt động dự án và tổng số dự án theo trạng thái
    ///     trên trang quản trị.</para>
    /// </summary>
    [HttpGet("admin/dashboard/projects")]
    [EndpointSummary("Get project dashboard / Lấy tổng quan dự án")]
    public async Task<ActionResult<ApiResult<DashboardResult>>> GetProjectDashboard(
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAdminProjectDashboardQuery(), cancellationToken);
        var metrics = result.Data is null
            ? Array.Empty<DashboardMetricResult>()
            : result.Data.Items.Select(item =>
                new DashboardMetricResult(item.Status, item.Count.ToString(), "Dự án")
              ).ToArray();
        return StatusCode(GetStatusCode(result.Status), new ApiResult<DashboardResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new DashboardResult("AdminProjects", metrics, Array.Empty<DashboardActivityResult>(), Array.Empty<DashboardShortcutResult>()) : null));
    }

    /// <summary>
    ///     Returns account counts grouped by role and account status.
    /// <para>VI: Trả về số lượng tài khoản được nhóm theo vai trò và trạng thái.</para>
    /// </summary>
    [HttpGet("admin/dashboard/accounts")]
    [EndpointSummary("Get account dashboard / Lấy tổng quan tài khoản")]
    public async Task<ActionResult<ApiResult<DashboardResult>>> GetAccountDashboard(
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAdminAccountDashboardQuery(), cancellationToken);
        var metrics = result.Data is null
            ? Array.Empty<DashboardMetricResult>()
            : new[]
            {
                new DashboardMetricResult("User", result.Data.Users.ToString(), "Tài khoản"),
                new DashboardMetricResult("Staff", result.Data.Staff.ToString(), "Tài khoản"),
                new DashboardMetricResult("Teacher", result.Data.Teachers.ToString(), "Tài khoản"),
                new DashboardMetricResult("Student", result.Data.Students.ToString(), "Tài khoản")
            };
        return StatusCode(GetStatusCode(result.Status), new ApiResult<DashboardResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new DashboardResult("AdminAccounts", metrics, Array.Empty<DashboardActivityResult>(), Array.Empty<DashboardShortcutResult>()) : null));
    }

    /// <summary>
    ///     Lists recent invoices for the administrator dashboard.
    /// <para>VI: Liệt kê hóa đơn gần đây trên bảng điều khiển quản trị.</para>
    /// </summary>
    [HttpGet("admin/dashboard/recent-invoices")]
    [EndpointSummary("Get recent invoices / Lấy hóa đơn gần đây")]
    public Task<ActionResult<ApiResult<PageResult<InvoiceResult>>>> GetRecentInvoices(
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default) =>
        Execute(new GetRecentAdminInvoicesQuery(pageSize),
            result => new PageResult<InvoiceResult>(
                result.Items.Select(item => new InvoiceResult(item.Id, item.Id.ToString("N"),
                    item.SourceType, item.Amount, item.Status,
                    item.PaidAtUtc.HasValue ? DateOnly.FromDateTime(item.PaidAtUtc.Value) : DateOnly.FromDateTime(DateTime.UtcNow))).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Returns revenue totals and trends for the selected period.
    /// <para>VI: Trả về tổng doanh thu và xu hướng trong kỳ được chọn.</para>
    /// </summary>
    [HttpGet("admin/dashboard/revenue")]
    [EndpointSummary("Get revenue dashboard / Lấy tổng quan doanh thu")]
    public Task<ActionResult<ApiResult<ReportResult>>> GetRevenueDashboard(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to,
        [FromQuery] string groupBy = "month", CancellationToken cancellationToken = default) =>
        Execute(new GetAdminRevenueDashboardQuery(from, to, groupBy),
            result => new ReportResult("Platform revenue", result.From, result.To,
                result.Items.Sum(item => item.Amount),
                result.Items.Select(item => new ReportRowResult(
                    item.Period ?? item.SourceType ?? "Total", item.SourceType ?? item.Currency,
                    item.Amount,
                    DateOnly.TryParse(item.Period + "-01", out var date) ? date : result.From))
                    .ToArray()), cancellationToken);

    /// <summary>
    ///     Lists service packages available for organization subscriptions.
    /// <para>VI: Liệt kê các gói dịch vụ dành cho đăng ký của tổ chức.</para>
    /// </summary>
    [HttpGet("admin/service-packages")]
    [EndpointSummary("List service packages / Liệt kê gói dịch vụ")]
    public Task<ActionResult<ApiResult<PageResult<ServicePackageResult>>>> ListServicePackages(
        [FromQuery] bool? active, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        Execute(new ListServicePackagesQuery(active ?? true),
            result => new PageResult<ServicePackageResult>(
                result.Items.Select(item => new ServicePackageResult(item.Id, item.Name,
                    item.Price, item.BillingCycle, item.IsActive)).ToArray(),
                page, pageSize, result.Items.Count), cancellationToken);

    /// <summary>
    ///     Lists the current service package assigned to each company or school.
    /// <para>VI: Liệt kê gói dịch vụ hiện được gán cho từng công ty hoặc trường học.</para>
    /// </summary>
    [HttpGet("admin/service-package-assignments")]
    [EndpointSummary("List organization package assignments / Liệt kê gói dịch vụ của tổ chức")]
    public Task<ActionResult<ApiResult<PageResult<OrganizationPackageAssignmentDto>>>> ListPackageAssignments(
        [FromQuery] string? organizationType, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default) =>
        Execute(new ListOrganizationPackageAssignmentsQuery(), result =>
        {
            var items = result.Items.Where(item => string.IsNullOrWhiteSpace(organizationType) ||
                    item.OrganizationType.Equals(organizationType, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            var validPaging = page >= 1 && pageSize is >= 1 and <= 100;
            var pageItems = validPaging ? items.Skip((page - 1) * pageSize).Take(pageSize).ToArray() : Array.Empty<OrganizationPackageAssignmentDto>();
            return new PageResult<OrganizationPackageAssignmentDto>(pageItems, page, pageSize, items.Length);
        }, cancellationToken);

    /// <summary>
    ///     Creates a subscription package with price and billing period.
    /// <para>VI: Tạo gói đăng ký cùng mức giá và chu kỳ thanh toán.</para>
    /// </summary>
    [HttpPost("admin/service-packages")]
    [EndpointSummary("Create service package / Tạo gói dịch vụ")]
    public async Task<ActionResult<ApiResult<ServicePackageResult>>> CreateServicePackage(
        [FromBody] ServicePackageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateServicePackageCommand(
            new CreateServicePackageRequest("PKG-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                request.Name, "Both", request.Price, request.BillingPeriod, null)), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ServicePackageResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new ServicePackageResult(result.Data, request.Name, request.Price,
                request.BillingPeriod, request.IsActive) : null));
    }

    /// <summary>
    ///     Updates a package's description, pricing and billing period.
    /// <para>VI: Cập nhật mô tả, giá và chu kỳ thanh toán của gói dịch vụ.</para>
    /// </summary>
    [HttpPatch("admin/service-packages/{packageId:guid}")]
    [EndpointSummary("Update service package / Cập nhật gói dịch vụ")]
    public async Task<ActionResult<ApiResult<ServicePackageResult>>> UpdateServicePackage(
        Guid packageId, [FromBody] ServicePackageRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdateServicePackageCommand(packageId,
            new UpdateServicePackageRequest(request.Name, "Both", request.Price,
                request.BillingPeriod, null)), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ServicePackageResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new ServicePackageResult(packageId, request.Name, request.Price,
                request.BillingPeriod, request.IsActive) : null));
    }

    /// <summary>
    ///     Enables or disables a service package for new organization subscriptions.
    /// <para>VI: Bật hoặc tắt gói dịch vụ đối với các đăng ký tổ chức mới.</para>
    /// </summary>
    [HttpPatch("admin/service-packages/{packageId:guid}/active")]
    [EndpointSummary("Set service package availability / Đặt trạng thái khả dụng của gói")]
    public async Task<ActionResult<ApiResult<ServicePackageResult>>> SetServicePackageAvailability(
        Guid packageId, [FromBody] ActiveStateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new SetServicePackageActiveCommand(packageId, request.IsActive), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<ServicePackageResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new ServicePackageResult(packageId, "", 0, "", request.IsActive) : null));
    }

    /// <summary>
    ///     Lists invoices using status and customer filters.
    /// <para>VI: Liệt kê hóa đơn theo bộ lọc trạng thái và khách hàng.</para>
    /// </summary>
    [HttpGet("admin/invoices")]
    [EndpointSummary("List invoices / Liệt kê hóa đơn")]
    public Task<ActionResult<ApiResult<PageResult<InvoiceResult>>>> ListInvoices(
        [FromQuery] string? status, [FromQuery] string? search,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListInvoicesQuery(status, search, page, pageSize),
            result => new PageResult<InvoiceResult>(
                result.Items.Select(item => new InvoiceResult(item.Id, item.Id.ToString("N"),
                    item.SourceType, item.Amount, item.Status,
                    item.PaidAtUtc.HasValue ? DateOnly.FromDateTime(item.PaidAtUtc.Value) : DateOnly.FromDateTime(DateTime.UtcNow))).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Creates a subscription invoice for a company.
    /// <para>VI: Tạo hóa đơn đăng ký dịch vụ cho công ty.</para>
    /// </summary>
    [HttpPost("admin/companies/{companyId:guid}/subscription-invoices")]
    [EndpointSummary("Create company subscription invoice / Tạo hóa đơn công ty")]
    public Task<ActionResult<ApiResult<InvoiceResult>>> CreateCompanyInvoice(
        Guid companyId, [FromBody] CreateInvoiceRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateSubscriptionInvoiceCommand(InvoiceSourceType.CompanySubscription,
            companyId, request.Amount, request.Currency),
            item => new InvoiceResult(item.Id, item.Id.ToString("N"), "CompanySubscription",
                item.Amount, item.Status, DateOnly.FromDateTime(DateTime.UtcNow)), cancellationToken);

    /// <summary>
    ///     Creates a subscription invoice for a school.
    /// <para>VI: Tạo hóa đơn đăng ký dịch vụ cho trường học.</para>
    /// </summary>
    [HttpPost("admin/schools/{schoolId:guid}/subscription-invoices")]
    [EndpointSummary("Create school subscription invoice / Tạo hóa đơn trường học")]
    public Task<ActionResult<ApiResult<InvoiceResult>>> CreateSchoolInvoice(
        Guid schoolId, [FromBody] CreateInvoiceRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateSubscriptionInvoiceCommand(InvoiceSourceType.SchoolSubscription,
            schoolId, request.Amount, request.Currency),
            item => new InvoiceResult(item.Id, item.Id.ToString("N"), "SchoolSubscription",
                item.Amount, item.Status, DateOnly.FromDateTime(DateTime.UtcNow)), cancellationToken);

    /// <summary>
    ///     Updates an invoice status, such as issued, paid or overdue.
    /// <para>VI: Cập nhật trạng thái hóa đơn, chẳng hạn đã phát hành, đã thanh toán hoặc quá
    ///     hạn.</para>
    /// </summary>
    [HttpPatch("admin/invoices/{invoiceId:guid}/status")]
    [EndpointSummary("Update invoice status / Cập nhật trạng thái hóa đơn")]
    public async Task<ActionResult<ApiResult<InvoiceDto>>> UpdateInvoiceStatus(
        Guid invoiceId, [FromBody] TaskMind.ApplicationLayer.Models.Admin.InvoiceStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<InvoiceStatusAction>(request.Status, true, out var action))
            return StatusCode(StatusCodes.Status400BadRequest,
                new ApiResult<InvoiceDto>(false, "failed", "Trạng thái hóa đơn không hợp lệ.", null));
        var result = await Mediator.Send(new SetInvoiceStatusCommand(invoiceId, action, null), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<InvoiceDto>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? result.Data : null));
    }

    /// <summary>
    ///     Lists invoices visible to the current account, including payment state and due date.
    /// <para>VI: Liệt kê hóa đơn của tài khoản hiện tại, gồm trạng thái thanh toán và hạn
    ///     thanh toán.</para>
    /// </summary>
    [HttpGet("me/invoices")]
    [EndpointSummary("List my invoices / Liệt kê hóa đơn của tôi")]
    public Task<ActionResult<ApiResult<PageResult<InvoiceDto>>>> ListMyInvoices(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListMyInvoicesQuery(status, page, pageSize),
            result => new PageResult<InvoiceDto>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Issues a prepared invoice and records its issue date.
    /// <para>VI: Phát hành hóa đơn đã chuẩn bị và ghi nhận ngày phát hành.</para>
    /// </summary>
    [HttpPost("admin/invoices/{invoiceId:guid}/issue")]
    [EndpointSummary("Issue invoice / Phát hành hóa đơn")]
    public Task<ActionResult<ApiResult<InvoiceDto>>> IssueInvoice(
        Guid invoiceId, CancellationToken cancellationToken) =>
        Execute(new SetInvoiceStatusCommand(invoiceId, InvoiceStatusAction.Issue, null),
            result => result, cancellationToken);

    /// <summary>
    ///     Lists workflow items for operational administration.
    /// <para>VI: Liệt kê các mục quy trình phục vụ quản lý vận hành.</para>
    /// </summary>
    [HttpGet("admin/workflows")]
    [EndpointSummary("List admin workflows / Liệt kê quy trình quản trị")]
    public Task<ActionResult<ApiResult<PageResult<WorkflowResult>>>> ListWorkflows(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListAdminWorkflowsQuery(status, page, pageSize), result => result, cancellationToken);

    /// <summary>
    ///     Creates a workflow item for tracking an administrative action or follow-up.
    /// <para>VI: Tạo mục quy trình để theo dõi thao tác quản trị hoặc công việc cần xử lý
    ///     tiếp.</para>
    /// </summary>
    [HttpPost("admin/workflows")]
    [EndpointSummary("Create admin workflow / Tạo quy trình quản trị")]
    public Task<ActionResult<ApiResult<WorkflowResult>>> CreateWorkflow(
        [FromBody] WorkflowRequest request, CancellationToken cancellationToken) =>
        Execute(new CreateAdminWorkflowCommand(request), result => result, cancellationToken);

    [HttpPost("admin/workflows/{workflowId:guid}/decision")]
    [EndpointSummary("Process admin workflow / Xử lý quy trình quản trị")]
    public Task<ActionResult<ApiResult<WorkflowResult>>> ProcessWorkflow(
        Guid workflowId, [FromBody] AdminWorkflowDecisionRequest request, CancellationToken cancellationToken) =>
        Execute(new ProcessAdminWorkflowCommand(workflowId, request.Status, request.Reason),
            result => result, cancellationToken);

    /// <summary>
    ///     Lists skill proposals awaiting moderation.
    /// <para>VI: Liệt kê đề xuất kỹ năng đang chờ kiểm duyệt.</para>
    /// </summary>
    [HttpGet("admin/moderation")]
    [EndpointSummary("List moderation queue / Liệt kê hàng đợi kiểm duyệt")]
    public async Task<ActionResult<ApiResult<PageResult<SkillProposalItemDto>>>> ListModerationQueue(
        [FromQuery] string? type, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(type) &&
            !string.Equals(type, "Skill", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Chỉ hỗ trợ kiểm duyệt đề xuất kỹ năng." });

        return await Execute(new ListSkillProposalsQuery("Pending", page, pageSize),
            result => new PageResult<SkillProposalItemDto>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);
    }

    /// <summary>
    ///     Records an approval or rejection decision for a moderation item.
    /// <para>VI: Ghi nhận quyết định phê duyệt hoặc từ chối một mục kiểm duyệt.</para>
    /// </summary>
    [HttpPost("admin/moderation/{itemId:guid}/decision")]
    [EndpointSummary("Decide moderation item / Xử lý mục kiểm duyệt")]
    public Task<ActionResult<ApiResult<OperationResult>>> DecideModerationItem(
        Guid itemId, [FromBody] ModerationDecisionRequest request,
        CancellationToken cancellationToken)
    {
        var approve = request.Decision.Equals("approve", StringComparison.OrdinalIgnoreCase) ||
                      request.Decision.Equals("approved", StringComparison.OrdinalIgnoreCase);
        var reject = request.Decision.Equals("reject", StringComparison.OrdinalIgnoreCase) ||
                     request.Decision.Equals("rejected", StringComparison.OrdinalIgnoreCase);
        if (!approve && !reject)
            return Task.FromResult<ActionResult<ApiResult<OperationResult>>>(BadRequest(
                new ApiResult<OperationResult>(false, "failed", "Quyết định kiểm duyệt không hợp lệ.", null)));
        return Execute(new DecideSkillProposalCommand(itemId, approve, request.Reason),
            (success, message) => new OperationResult(itemId, success ? "success" : "failed", message),
            cancellationToken);
    }

    /// <summary>
    ///     Lists category records used to organize skills and moderation queues.
    /// <para>VI: Liệt kê danh mục dùng để phân loại kỹ năng và hàng đợi kiểm duyệt.</para>
    /// </summary>
    [HttpGet("admin/categories")]
    [EndpointSummary("List admin categories / Liệt kê danh mục quản trị")]
    public Task<ActionResult<ApiResult<PageResult<AdminCategoryResult>>>> ListCategories(
        CancellationToken cancellationToken) =>
        Execute(new ListAdminCategoriesQuery(), result => result, cancellationToken);

    /// <summary>
    ///     Creates a category used by skill, course or administration screens.
    /// <para>VI: Tạo danh mục dùng trong màn hình kỹ năng, khóa học hoặc quản trị.</para>
    /// </summary>
    [HttpPost("admin/categories")]
    [EndpointSummary("Create admin category / Tạo danh mục quản trị")]
    public Task<ActionResult<ApiResult<AdminCategoryResult>>> CreateCategory(
        [FromBody] AdminCategoryRequest request, CancellationToken cancellationToken) =>
        Execute(new CreateAdminCategoryCommand(request), result => result, cancellationToken);

    /// <summary>
    ///     Updates category label and description.
    /// <para>VI: Cập nhật tên và mô tả danh mục.</para>
    /// </summary>
    [HttpPatch("admin/categories/{categoryId:guid}")]
    [EndpointSummary("Update admin category / Cập nhật danh mục quản trị")]
    public Task<ActionResult<ApiResult<AdminCategoryResult>>> UpdateCategory(
        Guid categoryId, [FromBody] AdminCategoryRequest request, CancellationToken cancellationToken) =>
        Execute(new UpdateAdminCategoryCommand(categoryId, request), result => result, cancellationToken);

    /// <summary>
    ///     Lists audit events for administrative review.
    /// <para>VI: Liệt kê sự kiện nhật ký kiểm toán để quản trị viên xem xét.</para>
    /// </summary>
    [HttpGet("admin/audit-logs")]
    [EndpointSummary("List audit logs / Liệt kê nhật ký kiểm toán")]
    public Task<ActionResult<ApiResult<PageResult<AuditLogResult>>>> ListAuditLogs(
        [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        Execute(new ListAuditLogsQuery(null, null, from, to, page, pageSize),
            result => new PageResult<AuditLogResult>(
                result.Items.Select(item => new AuditLogResult(item.Id,
                    item.ActorAccountId.ToString(), item.Action,
                    $"{item.EntityType}:{item.EntityId}",
                    new DateTimeOffset(DateTime.SpecifyKind(item.CreatedAtUtc, DateTimeKind.Utc))))
                    .ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Creates a system administrator account with the supplied email and credentials.
    /// <para>VI: Tạo tài khoản quản trị hệ thống bằng email và thông tin đăng nhập được cung
    ///     cấp.</para>
    /// </summary>
    [HttpPost("admin/system-administrators")]
    [EndpointSummary("Create system administrator / Tạo quản trị viên hệ thống")]
    public Task<ActionResult<ApiResult<SystemAdminDto>>> CreateSystemAdministrator(
        [FromBody] RegisterRequest request, CancellationToken cancellationToken) =>
        Execute(new CreateSystemAdminCommand(new CreateSystemAdminRequest(
                request.Email, request.Password, request.CitizenId)),
            result => result, cancellationToken);

    /// <summary>
    ///     Lists conversations available to administrators for moderation.
    /// <para>VI: Liệt kê các hội thoại mà quản trị viên có thể kiểm duyệt.</para>
    /// </summary>
    [HttpGet("admin/conversations")]
    [EndpointSummary("List conversations for moderation / Liệt kê hội thoại cần kiểm duyệt")]
    public Task<ActionResult<ApiResult<PageResult<AdminChatGroupDto>>>> ListConversations(
        [FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListAdminChatGroupsQuery(search, page, pageSize),
            result => new PageResult<AdminChatGroupDto>(
                result.Items.ToArray(), result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Deletes a conversation after an administrator moderation decision.
    /// <para>VI: Xóa hội thoại sau quyết định kiểm duyệt của quản trị viên.</para>
    /// </summary>
    [HttpPost("admin/conversations/{conversationId:guid}/deletion")]
    [EndpointSummary("Delete moderated conversation / Xóa hội thoại đã kiểm duyệt")]
    public Task<ActionResult<ApiResult<OperationResult>>> DeleteConversation(
        Guid conversationId, [FromBody] ModerationDecisionRequest request,
        CancellationToken cancellationToken) =>
        Execute(new DeleteChatGroupCommand(conversationId, request.Reason),
            (success, message) => new OperationResult(conversationId,
                success ? "Deleted" : "Failed", message), cancellationToken);
}
