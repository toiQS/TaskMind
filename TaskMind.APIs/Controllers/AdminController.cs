using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Features.Services.Admins;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.APIs.Controllers;

public sealed record ForceTransferRequest(Guid NewOwnerUserId, string Reason);
public sealed record AdminSkillRequest(string Name, SkillCategory Category);
public sealed record GradeAnswerRequest(Guid QuestionId, decimal Score);
public sealed record ResolveJobReportRequest(bool Upheld, string Note, bool TakeDown);

/// <summary>API quản trị nền tảng.</summary>
[Authorize(Roles = "Admin")]
public sealed class AdminController : ApiScaffoldControllerBase
{
    public AdminController(IMediator mediator) : base(mediator) { }

    private Task<ActionResult<ApiResult<T>>> Send<T>(IRequest<TaskMind.DomainLayers.Commons.ServiceResult<T>> request,
        CancellationToken ct) => Execute(request, x => x, ct);

    private Task<ActionResult<ApiResult<OperationResult>>> Run(Guid id,
        IRequest<TaskMind.DomainLayers.Commons.ServiceResult> command, CancellationToken ct) =>
        Execute(command, (ok, message) => new OperationResult(id, ok ? "success" : "failed", message), ct);


    // ----- Tổng quan và nhật ký -----
    [HttpGet("admin/dashboard")]
    [EndpointSummary("Tổng quan quản trị")]
    public async Task<ActionResult<ApiResult<DashboardResult>>> Dashboard(CancellationToken ct) =>
        await Send(new GetRoleDashboardQuery("Admin"), ct);

    [HttpGet("admin/dashboard/revenue")]
    [EndpointSummary("Doanh thu nền tảng")]
    public async Task<ActionResult<ApiResult<ReportResult>>> Revenue([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct) =>
        await Send(new GetAdminRevenueQuery(from, to), ct);

    [HttpGet("admin/audit-logs")]
    [EndpointSummary("Nhật ký kiểm toán")]
    public async Task<ActionResult<ApiResult<PageResult<AuditLogItemDto>>>> AuditLogs([FromQuery] Guid? actorId, [FromQuery] string? entityType, [FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListAuditLogsQuery(actorId, entityType, from, to, page, pageSize), ct);


    // ----- Tài khoản -----
    [HttpGet("admin/accounts")]
    [EndpointSummary("Liệt kê tài khoản")]
    public async Task<ActionResult<ApiResult<PageResult<AdminAccountResult>>>> Accounts([FromQuery] string? role, [FromQuery] string? search, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListAdminAccountsQuery(role, status, search, page, pageSize), ct);

    [HttpGet("admin/accounts/{id:guid}")]
    [EndpointSummary("Chi tiết tài khoản")]
    public async Task<ActionResult<ApiResult<AdminAccountDetailResult>>> AccountDetails(Guid id, CancellationToken ct) =>
        await Send(new GetAdminAccountQuery(id), ct);

    [HttpPost("admin/accounts/{id:guid}/block")]
    [EndpointSummary("Khóa tài khoản")]
    public async Task<ActionResult<ApiResult<OperationResult>>> BlockAccount(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeAccountCommand(id, AccountAction.Block), ct);

    [HttpPost("admin/accounts/{id:guid}/unblock")]
    [EndpointSummary("Mở khóa tài khoản")]
    public async Task<ActionResult<ApiResult<OperationResult>>> UnblockAccount(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeAccountCommand(id, AccountAction.Unblock), ct);

    [HttpDelete("admin/accounts/{id:guid}")]
    [EndpointSummary("Xóa mềm tài khoản")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DeleteAccount(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeAccountCommand(id, AccountAction.Delete), ct);

    [HttpPost("admin/system-administrators")]
    [EndpointSummary("Tạo quản trị viên")]
    public async Task<ActionResult<ApiResult<AdminAccountResult>>> CreateAdmin([FromBody] RegisterRequest body, CancellationToken ct) =>
        await Send(new CreateSystemAdminCommand(body.Email, body.Password, body.CitizenId), ct);


    // ----- Công ty và trường -----
    [HttpGet("admin/organizations")]
    [EndpointSummary("Liệt kê tổ chức (type: Company/School)")]
    public async Task<ActionResult<ApiResult<PageResult<OrganizationManagementResult>>>> Organizations([FromQuery] string? type, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListAdminOrganizationsQuery(type ?? "Company", status, page, pageSize), ct);

    [HttpPost("admin/companies/{id:guid}/approve")]
    [EndpointSummary("Approve company")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveCompany(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeCompanyCommand(id, OrganizationAction.Approve), ct);

    [HttpPost("admin/companies/{id:guid}/reject")]
    [EndpointSummary("Reject company")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectCompany(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeCompanyCommand(id, OrganizationAction.Reject), ct);

    [HttpPost("admin/companies/{id:guid}/suspend")]
    [EndpointSummary("Suspend company")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SuspendCompany(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeCompanyCommand(id, OrganizationAction.Suspend), ct);

    [HttpPost("admin/companies/{id:guid}/reactivate")]
    [EndpointSummary("Reactivate company")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ReactivateCompany(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeCompanyCommand(id, OrganizationAction.Reactivate), ct);

    [HttpPost("admin/schools/{id:guid}/approve")]
    [EndpointSummary("Approve school")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveSchool(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeSchoolCommand(id, OrganizationAction.Approve), ct);

    [HttpPost("admin/schools/{id:guid}/reject")]
    [EndpointSummary("Reject school")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectSchool(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeSchoolCommand(id, OrganizationAction.Reject), ct);

    [HttpPost("admin/schools/{id:guid}/suspend")]
    [EndpointSummary("Suspend school")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SuspendSchool(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeSchoolCommand(id, OrganizationAction.Suspend), ct);

    [HttpPost("admin/schools/{id:guid}/reactivate")]
    [EndpointSummary("Reactivate school")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ReactivateSchool(Guid id, CancellationToken ct) =>
        await Run(id, new ChangeSchoolCommand(id, OrganizationAction.Reactivate), ct);

    [HttpPost("admin/companies/{id:guid}/force-transfer-ownership")]
    [EndpointSummary("Buộc chuyển quyền sở hữu")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ForceTransfer(Guid id, [FromBody] ForceTransferRequest body, CancellationToken ct) =>
        await Run(id, new ForceTransferOwnershipCommand(id, body.NewOwnerUserId, body.Reason), ct);


    // ----- Kỹ năng -----
    [HttpGet("admin/moderation/skills")]
    [EndpointSummary("Đề xuất kỹ năng")]
    public async Task<ActionResult<ApiResult<PageResult<SkillProposalItemDto>>>> SkillProposals([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListSkillProposalsQuery(status, page, pageSize), ct);

    [HttpPost("admin/moderation/skills/{id:guid}/decision")]
    [EndpointSummary("Duyệt/từ chối đề xuất (approve/reject)")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DecideSkill(Guid id, [FromBody] ModerationDecisionRequest body, CancellationToken ct)
    {
        var decision = body.Decision.ToLowerInvariant();
        if (decision is not ("approve" or "reject"))
            return BadRequest(new ApiResult<OperationResult>(
                false, "failed", "Quyết định phải là approve hoặc reject.", null));

        return await Run(id, new DecideSkillProposalCommand(id, decision == "approve", body.Reason), ct);
    }

    [HttpPost("admin/skill-catalog")]
    [EndpointSummary("Tạo kỹ năng")]
    public async Task<ActionResult<ApiResult<Guid>>> CreateSkill([FromBody] AdminSkillRequest body, CancellationToken ct) =>
        await Send(new CreateAdminSkillCommand(body.Name, body.Category), ct);

    [HttpPatch("admin/skill-catalog/{id:guid}")]
    [EndpointSummary("Sửa kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> UpdateSkill(Guid id, [FromBody] AdminSkillRequest body, CancellationToken ct) =>
        await Run(id, new ManageSkillCommand(id, SkillAction.Update, body.Name, body.Category), ct);

    [HttpPost("admin/skill-catalog/{id:guid}/activate")]
    [EndpointSummary("Activate skill")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ActivateSkill(Guid id, CancellationToken ct) =>
        await Run(id, new ManageSkillCommand(id, SkillAction.Activate), ct);

    [HttpPost("admin/skill-catalog/{id:guid}/deactivate")]
    [EndpointSummary("Deactivate skill")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DeactivateSkill(Guid id, CancellationToken ct) =>
        await Run(id, new ManageSkillCommand(id, SkillAction.Deactivate), ct);

    [HttpPut("admin/skill-catalog/{id:guid}/related/{otherId:guid}")]
    [EndpointSummary("Link related skill")]
    public async Task<ActionResult<ApiResult<OperationResult>>> LinkSkill(Guid id, Guid otherId, CancellationToken ct) =>
        await Run(id, new ManageSkillCommand(id, SkillAction.Link, OtherSkillId: otherId), ct);

    [HttpDelete("admin/skill-catalog/{id:guid}/related/{otherId:guid}")]
    [EndpointSummary("Unlink related skill")]
    public async Task<ActionResult<ApiResult<OperationResult>>> UnlinkSkill(Guid id, Guid otherId, CancellationToken ct) =>
        await Run(id, new ManageSkillCommand(id, SkillAction.Unlink, OtherSkillId: otherId), ct);

    [HttpPut("admin/skill-catalog/{id:guid}/parent")]
    [EndpointSummary("Đặt hoặc bỏ kỹ năng cha")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SetParentSkill(Guid id, [FromQuery] Guid? parentId, CancellationToken ct) =>
        await Run(id, new ManageSkillCommand(id, SkillAction.SetParent, OtherSkillId: parentId), ct);


    // ----- Đề thi -----
    [HttpGet("admin/tests/pending")]
    [EndpointSummary("Đề chờ duyệt")]
    public async Task<ActionResult<ApiResult<PageResult<TestPaperItem>>>> PendingTests([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListPendingTestsQuery(page, pageSize), ct);

    [HttpPost("admin/tests/{id:guid}/approve")]
    [EndpointSummary("Approve test")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveTest(Guid id, CancellationToken ct) =>
        await Run(id, new DecideTestCommand(id, true), ct);

    [HttpPost("admin/tests/{id:guid}/reject")]
    [EndpointSummary("Reject test")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectTest(Guid id, CancellationToken ct) =>
        await Run(id, new DecideTestCommand(id, false), ct);

    [HttpPost("admin/attempts/{id:guid}/grades")]
    [EndpointSummary("Chấm câu tự luận/nộp tệp")]
    public async Task<ActionResult<ApiResult<OperationResult>>> Grade(Guid id, [FromBody] GradeAnswerRequest body, CancellationToken ct) =>
        await Run(id, new GradeAnswerCommand(id, body.QuestionId, body.Score), ct);


    // ----- Báo cáo vi phạm và hội thoại -----
    [HttpGet("admin/reports/jobs")]
    [EndpointSummary("Báo cáo tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<PageResult<ReportItem>>>> JobReports([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListJobReportsQuery(page, pageSize), ct);

    [HttpPost("admin/reports/jobs/{jobId:guid}/{reportId:guid}")]
    [EndpointSummary("Xử lý báo cáo tuyển dụng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ResolveJobReport(Guid jobId, Guid reportId, [FromBody] ResolveJobReportRequest body, CancellationToken ct) =>
        await Run(reportId, new ResolveJobReportCommand(jobId, reportId, body.Upheld, body.Note, body.TakeDown), ct);

    [HttpGet("admin/reports/projects")]
    [EndpointSummary("Báo cáo dự án công khai")]
    public async Task<ActionResult<ApiResult<PageResult<ReportItem>>>> ProjectReports([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListProjectReportsQuery(page, pageSize), ct);

    [HttpPost("admin/reports/projects/{publicationId:guid}/{reportId:guid}")]
    [EndpointSummary("Xử lý báo cáo dự án")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ResolveProjectReport(Guid publicationId, Guid reportId, [FromQuery] bool upheld, CancellationToken ct) =>
        await Run(reportId, new ResolveProjectReportCommand(publicationId, reportId, upheld), ct);

    [HttpGet("admin/conversations")]
    [EndpointSummary("Liệt kê hội thoại")]
    public async Task<ActionResult<ApiResult<PageResult<ChatItem>>>> Chats([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListAdminChatGroupsQuery(search, page, pageSize), ct);

    [HttpPost("admin/conversations/{id:guid}/close")]
    [EndpointSummary("Đóng hội thoại")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CloseChat(Guid id, CancellationToken ct) =>
        await Run(id, new CloseChatCommand(id), ct);


    // ----- Gói dịch vụ, hợp đồng, phí -----
    [HttpGet("admin/service-packages")]
    [EndpointSummary("Liệt kê gói dịch vụ")]
    public async Task<ActionResult<ApiResult<PageResult<PackageItem>>>> Packages([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListServicePackagesQuery(page, pageSize), ct);

    [HttpPost("admin/service-packages")]
    [EndpointSummary("Tạo gói dịch vụ")]
    public async Task<ActionResult<ApiResult<Guid>>> CreatePackage([FromBody] PackageTerms body, CancellationToken ct) =>
        await Send(new CreateServicePackageCommand(body), ct);

    [HttpPut("admin/service-packages/{id:guid}")]
    [EndpointSummary("Cập nhật gói dịch vụ")]
    public async Task<ActionResult<ApiResult<OperationResult>>> UpdatePackage(Guid id, [FromBody] PackageTerms body, CancellationToken ct) =>
        await Run(id, new UpdateServicePackageCommand(id, body), ct);

    [HttpPatch("admin/service-packages/{id:guid}/active")]
    [EndpointSummary("Bật/tắt gói")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SetPackageActive(Guid id, [FromBody] ActiveStateRequest body, CancellationToken ct) =>
        await Run(id, new SetServicePackageActiveCommand(id, body.IsActive), ct);

    [HttpGet("admin/contracts")]
    [EndpointSummary("Hợp đồng nền tảng")]
    public async Task<ActionResult<ApiResult<PageResult<ContractItem>>>> Contracts([FromQuery] Guid? companyId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListPlatformContractsQuery(companyId, status, page, pageSize), ct);

    [HttpPost("admin/contracts")]
    [EndpointSummary("Soạn hợp đồng từ gói")]
    public async Task<ActionResult<ApiResult<Guid>>> DraftContract([FromBody] DraftContractRequest body, CancellationToken ct) =>
        await Send(new DraftPlatformContractCommand(body), ct);

    [HttpPost("admin/contracts/{id:guid}/submit")]
    [EndpointSummary("Submit contract")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SubmitContract(Guid id, CancellationToken ct) =>
        await Run(id, new ChangePlatformContractCommand(id, ContractAction.Submit), ct);

    [HttpPost("admin/contracts/{id:guid}/sign")]
    [EndpointSummary("Sign contract")]
    public async Task<ActionResult<ApiResult<OperationResult>>> SignContract(Guid id, CancellationToken ct) =>
        await Run(id, new ChangePlatformContractCommand(id, ContractAction.Sign), ct);

    [HttpPost("admin/contracts/{id:guid}/cancel")]
    [EndpointSummary("Cancel contract")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CancelContract(Guid id, CancellationToken ct) =>
        await Run(id, new ChangePlatformContractCommand(id, ContractAction.Cancel), ct);

    [HttpPost("admin/contracts/{id:guid}/terminate")]
    [EndpointSummary("Chấm dứt hợp đồng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> TerminateContract(Guid id, [FromBody] OrganizationDecisionRequest body, CancellationToken ct) =>
        await Run(id, new ChangePlatformContractCommand(id, ContractAction.Terminate, body.Reason), ct);

    [HttpGet("admin/fees")]
    [EndpointSummary("Phí nền tảng")]
    public async Task<ActionResult<ApiResult<PageResult<FeeItem>>>> Fees([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListPlatformFeesQuery(status, page, pageSize), ct);

    [HttpPost("admin/fees")]
    [EndpointSummary("Tính phí")]
    public async Task<ActionResult<ApiResult<Guid>>> ChargeFee([FromBody] ChargeFeeRequest body, CancellationToken ct) =>
        await Send(new ChargePlatformFeeCommand(body), ct);

    [HttpPost("admin/fees/{id:guid}/paid")]
    [EndpointSummary("PayFee")]
    public async Task<ActionResult<ApiResult<OperationResult>>> PayFee(Guid id, CancellationToken ct) =>
        await Run(id, new SettlePlatformFeeCommand(id, true), ct);

    [HttpPost("admin/fees/{id:guid}/cancel")]
    [EndpointSummary("CancelFee")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CancelFee(Guid id, CancellationToken ct) =>
        await Run(id, new SettlePlatformFeeCommand(id, false), ct);


    // ----- Hỗ trợ và tranh chấp -----
    [HttpGet("admin/support-requests")]
    [EndpointSummary("Yêu cầu hỗ trợ")]
    public async Task<ActionResult<ApiResult<PageResult<SupportItem>>>> SupportRequests([FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListPlatformSupportQuery(status, page, pageSize), ct);

    [HttpPost("admin/support-requests/{id:guid}/respond")]
    [EndpointSummary("Nhận/từ chối hỗ trợ")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RespondSupport(Guid id, [FromQuery] bool accept, CancellationToken ct) =>
        await Run(id, new RespondPlatformSupportCommand(id, accept), ct);

    [HttpPost("admin/support-requests/{id:guid}/deliver")]
    [EndpointSummary("Bàn giao hỗ trợ")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DeliverSupport(Guid id, CancellationToken ct) =>
        await Run(id, new DeliverPlatformSupportCommand(id), ct);

    [HttpGet("admin/disputes")]
    [EndpointSummary("Tranh chấp trao đổi")]
    public async Task<ActionResult<ApiResult<PageResult<DisputeItemResult>>>> Disputes([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await Send(new ListDisputesQuery(page, pageSize), ct);

    [HttpPost("admin/disputes/{contractId:guid}/{itemId:guid}")]
    [EndpointSummary("Phân xử tranh chấp")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ResolveDispute(Guid contractId, Guid itemId, [FromQuery] bool providerWins, CancellationToken ct) =>
        await Run(itemId, new ResolveDisputeCommand(contractId, itemId, providerWins), ct);

}
