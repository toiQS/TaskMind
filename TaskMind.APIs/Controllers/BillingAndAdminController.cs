using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayer.Features.Billing;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.APIs.Controllers;

public sealed class BillingAndAdminController : ScaffoldControllerBase
{
    private readonly ISender _sender;
    public BillingAndAdminController(ISender sender) => _sender = sender;

    [HttpPost("projects/{projectId:guid}/exchange-contracts")]
    [EndpointSummary("Create Exchange Contract")]
    public async Task<IActionResult> CreateExchangeContract(
        Guid projectId, [FromBody] CreateExchangeContractRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new CreateExchangeContractCommand(projectId, request), cancellationToken));

    [HttpGet("projects/{projectId:guid}/exchange-contracts")]
    [EndpointSummary("List Project Exchange Contracts")]
    public async Task<IActionResult> ListProjectExchangeContracts(
        Guid projectId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(
            new ListExchangeContractsQuery(projectId, page, pageSize), cancellationToken));

    [HttpGet("exchange-contracts/{contractId:guid}")]
    [EndpointSummary("Get Exchange Contract")]
    public async Task<IActionResult> GetExchangeContract(Guid contractId, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetExchangeContractQuery(contractId), cancellationToken));

    [HttpPost("exchange-contracts/{contractId:guid}/activation")]
    [EndpointSummary("Activate Exchange Contract")]
    public async Task<IActionResult> ActivateExchangeContract(
        Guid contractId, [FromBody] ExchangeContractActionRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new ExchangeContractActionCommand(contractId, ExchangeContractAction.Activate, request.Reason),
            cancellationToken));

    [HttpPost("exchange-contracts/{contractId:guid}/completion")]
    [EndpointSummary("Complete Exchange Contract")]
    public async Task<IActionResult> CompleteExchangeContract(
        Guid contractId, [FromBody] ExchangeContractActionRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new ExchangeContractActionCommand(contractId, ExchangeContractAction.Complete, request.Reason),
            cancellationToken));

    [HttpPost("exchange-contracts/{contractId:guid}/disputes")]
    [EndpointSummary("Open Exchange Dispute")]
    public async Task<IActionResult> OpenExchangeDispute(
        Guid contractId, [FromBody] ExchangeContractActionRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new ExchangeContractActionCommand(contractId, ExchangeContractAction.Dispute, request.Reason),
            cancellationToken));

    [HttpPost("exchange-contracts/{contractId:guid}/cancellation")]
    [EndpointSummary("Cancel Exchange Contract")]
    public async Task<IActionResult> CancelExchangeContract(
        Guid contractId, [FromBody] ExchangeContractActionRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new ExchangeContractActionCommand(contractId, ExchangeContractAction.Cancel, request.Reason),
            cancellationToken));

    [HttpGet("me/invoices")]
    [EndpointSummary("List My Invoices")]
    public async Task<IActionResult> ListMyInvoices(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(new ListMyInvoicesQuery(status, page, pageSize), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/invoices")]
    [EndpointSummary("List Invoices")]
    public async Task<IActionResult> ListInvoices(
        [FromQuery] string? status, [FromQuery] string? sourceType,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(
            new ListInvoicesQuery(status, sourceType, page, pageSize), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/invoices/{invoiceId:guid}/issue")]
    [EndpointSummary("Issue Invoice")]
    public async Task<IActionResult> IssueInvoice(
        Guid invoiceId, [FromBody] InvoiceStatusRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SetInvoiceStatusCommand(invoiceId, InvoiceStatusAction.Issue, request.Reason),
            cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/invoices/{invoiceId:guid}/mark-paid")]
    [EndpointSummary("Mark Invoice Paid")]
    public async Task<IActionResult> MarkInvoicePaid(
        Guid invoiceId, [FromBody] InvoiceStatusRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SetInvoiceStatusCommand(invoiceId, InvoiceStatusAction.Paid, request.Reason),
            cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/invoices/{invoiceId:guid}/mark-overdue")]
    [EndpointSummary("Mark Invoice Overdue")]
    public async Task<IActionResult> MarkInvoiceOverdue(
        Guid invoiceId, [FromBody] InvoiceStatusRequest request, CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SetInvoiceStatusCommand(invoiceId, InvoiceStatusAction.Overdue, request.Reason),
            cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/companies/{companyId:guid}/subscription-invoices")]
    [EndpointSummary("Issue Company Subscription Invoice")]
    public async Task<IActionResult> IssueCompanySubscriptionInvoice(
        Guid companyId, [FromBody] CreateSubscriptionInvoiceRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new CreateSubscriptionInvoiceCommand(
                InvoiceSourceType.CompanySubscription, companyId, request.Amount, request.Currency),
            cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/schools/{schoolId:guid}/subscription-invoices")]
    [EndpointSummary("Issue School Subscription Invoice")]
    public async Task<IActionResult> IssueSchoolSubscriptionInvoice(
        Guid schoolId, [FromBody] CreateSubscriptionInvoiceRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new CreateSubscriptionInvoiceCommand(
                InvoiceSourceType.SchoolSubscription, schoolId, request.Amount, request.Currency),
            cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/dashboard")]
    [EndpointSummary("Get Dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetAdminDashboardQuery(), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/dashboard/revenue")]
    [EndpointSummary("Get Revenue Dashboard")]
    public async Task<IActionResult> GetRevenueDashboard(
        [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] string? groupBy,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new GetAdminRevenueDashboardQuery(from, to, groupBy), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/dashboard/projects")]
    [EndpointSummary("Get Project Dashboard")]
    public async Task<IActionResult> GetProjectDashboard(CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetAdminProjectDashboardQuery(), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/dashboard/accounts")]
    [EndpointSummary("Get Account Dashboard")]
    public async Task<IActionResult> GetAccountDashboard(CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(new GetAdminAccountDashboardQuery(), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/dashboard/recent-invoices")]
    [EndpointSummary("Get Recent Invoices")]
    public async Task<IActionResult> GetRecentInvoices(
        [FromQuery] int count = 10, CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(new GetRecentAdminInvoicesQuery(count), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/service-packages")]
    [EndpointSummary("List Service Packages")]
    public async Task<IActionResult> ListServicePackages(
        [FromQuery] bool includeInactive = true,
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(
            new ListServicePackagesQuery(includeInactive), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/service-package-assignments")]
    [EndpointSummary("List Organization Service Package Assignments")]
    public async Task<IActionResult> ListOrganizationPackageAssignments(
        CancellationToken cancellationToken = default) =>
        ToActionResult(await _sender.Send(
            new ListOrganizationPackageAssignmentsQuery(), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/service-packages")]
    [EndpointSummary("Create Service Package")]
    public async Task<IActionResult> CreateServicePackage(
        [FromBody] CreateServicePackageRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new CreateServicePackageCommand(request), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPatch("admin/service-packages/{packageId:guid}")]
    [EndpointSummary("Update Service Package")]
    public async Task<IActionResult> UpdateServicePackage(
        Guid packageId,
        [FromBody] UpdateServicePackageRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new UpdateServicePackageCommand(packageId, request), cancellationToken));

    [Authorize(Roles = "Admin")]
    [HttpPatch("admin/service-packages/{packageId:guid}/active")]
    [EndpointSummary("Set Service Package Availability")]
    public async Task<IActionResult> SetServicePackageActive(
        Guid packageId,
        [FromBody] SetServicePackageActiveRequest request,
        CancellationToken cancellationToken) =>
        ToActionResult(await _sender.Send(
            new SetServicePackageActiveCommand(packageId, request.IsActive), cancellationToken));
}
