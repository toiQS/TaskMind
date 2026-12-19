using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Handles the invoice status updates workflow.</summary>
public sealed class SetInvoiceStatusHandler : IRequestHandler<SetInvoiceStatusCommand, ServiceResult<InvoiceDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public SetInvoiceStatusHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to set invoice status.</summary>
    public async Task<ServiceResult<InvoiceDto>> Handle(SetInvoiceStatusCommand command, CancellationToken ct)
    {
        var admin = await ProjectRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult<InvoiceDto>.Forbidden();
        var invoice = await _db.Invoices.SingleOrDefaultAsync(item => item.Id == command.InvoiceId, ct);
        if (invoice is null) return ServiceResult<InvoiceDto>.NotFound("Không tìm thấy hoá đơn.");
        var transition = command.Action switch
        {
            InvoiceStatusAction.Issue => invoice.MarkAsIssued(),
            InvoiceStatusAction.Paid => invoice.MarkAsPaid(),
            InvoiceStatusAction.Overdue => invoice.MarkAsOverdue(),
            _ => TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result.Failure(
                "Thao tác hoá đơn không hợp lệ.")
        };
        if (!transition.IsSuccess) return ServiceResult<InvoiceDto>.Failure(transition.Message);
        var action = command.Action switch
        {
            InvoiceStatusAction.Issue => "InvoiceIssued",
            InvoiceStatusAction.Paid => "InvoiceMarkedPaid",
            _ => "InvoiceMarkedOverdue"
        };
        var audit = AuditLog.Record(admin.Id, action, "Invoice", invoice.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult<InvoiceDto>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<InvoiceDto>.Success(
            InvoiceMapping.ToDto(invoice), $"Hoá đơn đã chuyển sang trạng thái {invoice.InvoiceStatus}.");
    }
}
