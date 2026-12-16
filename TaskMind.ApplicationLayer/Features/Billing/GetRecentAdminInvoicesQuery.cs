using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Represents a query that retrieves recent admin invoices.</summary>
public sealed record GetRecentAdminInvoicesQuery(int Count) : IRequest<ServiceResult<InvoicePageDto>>;

/// <summary>Handles the recent admin invoices retrieval workflow.</summary>
public sealed class GetRecentAdminInvoicesHandler
    : IRequestHandler<GetRecentAdminInvoicesQuery, ServiceResult<InvoicePageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetRecentAdminInvoicesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to retrieve recent admin invoices.</summary>
    public async Task<ServiceResult<InvoicePageDto>> Handle(
        GetRecentAdminInvoicesQuery query, CancellationToken ct)
    {
        if (await AdminDashboardRules.GetAdmin(_db, _session, ct) is null)
            return ServiceResult<InvoicePageDto>.Forbidden();
        if (query.Count is < 1 or > 50)
            return ServiceResult<InvoicePageDto>.Failure("count phải từ 1 đến 50.");

        var items = await AdminDashboardRules.GetRecentInvoices(_db, query.Count, ct);
        var total = await _db.Invoices.CountAsync(ct);
        return ServiceResult<InvoicePageDto>.Success(
            new InvoicePageDto(items, 1, query.Count, total));
    }
}
