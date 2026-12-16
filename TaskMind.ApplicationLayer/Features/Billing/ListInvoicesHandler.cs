using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Handles the invoices listing workflow.</summary>
public sealed class ListInvoicesHandler
    : IRequestHandler<ListInvoicesQuery, ServiceResult<InvoicePageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListInvoicesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list invoices.</summary>
    public async Task<ServiceResult<InvoicePageDto>> Handle(ListInvoicesQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip) ||
            !ProjectRules.TryEnum(query.Status, out InvoiceStatus? status) ||
            !ProjectRules.TryEnum(query.SourceType, out InvoiceSourceType? sourceType))
            return ServiceResult<InvoicePageDto>.Failure("Bộ lọc hoặc phân trang hoá đơn không hợp lệ.");
        if (await ProjectRules.GetSystemAdmin(_db, _session, ct) is null)
            return ServiceResult<InvoicePageDto>.Forbidden();
        var invoices = _db.Invoices.AsNoTracking().AsQueryable();
        if (status.HasValue) invoices = invoices.Where(item => item.InvoiceStatus == status.Value);
        if (sourceType.HasValue) invoices = invoices.Where(item => item.SourceType == sourceType.Value);
        var total = await invoices.CountAsync(ct);
        var rows = await invoices.OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .Skip(skip).Take(query.PageSize).ToListAsync(ct);
        return ServiceResult<InvoicePageDto>.Success(
            new InvoicePageDto(rows.Select(InvoiceMapping.ToDto).ToArray(),
                query.Page, query.PageSize, total));
    }
}
