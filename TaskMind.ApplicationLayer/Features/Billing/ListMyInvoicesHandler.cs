using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;
using TaskMind.DomainLayer.TaskMind.Domain.Events;

namespace TaskMind.ApplicationLayer.Features.Billing;

public sealed class ListMyInvoicesHandler
    : IRequestHandler<ListMyInvoicesQuery, ServiceResult<InvoicePageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListMyInvoicesHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<InvoicePageDto>> Handle(ListMyInvoicesQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip) ||
            !ProjectRules.TryEnum(query.Status, out InvoiceStatus? status))
            return ServiceResult<InvoicePageDto>.Failure("Phân trang hoặc trạng thái hoá đơn không hợp lệ.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<InvoicePageDto>.Forbidden();
        var invoices = _db.Invoices.AsNoTracking().AsQueryable();
        invoices = actor switch
        {
            AdminCompany adminCompany => invoices.Where(item =>
                item.SourceType == InvoiceSourceType.CompanySubscription &&
                item.SourceRefId == adminCompany.CompanyId),
            AdminSchool adminSchool => invoices.Where(item =>
                item.SourceType == InvoiceSourceType.SchoolSubscription &&
                item.SourceRefId == adminSchool.SchoolId),
            _ => invoices.Where(item =>
                item.SourceType == InvoiceSourceType.ExchangeFee &&
                _db.ExchangeContracts.Any(contract =>
                    contract.Id == item.SourceRefId &&
                    (contract.PartyAAccountId == actor.Id || contract.PartyBAccountId == actor.Id)))
        };
        if (status.HasValue) invoices = invoices.Where(item => item.InvoiceStatus == status.Value);
        var total = await invoices.CountAsync(ct);
        var rows = await invoices.OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .Skip(skip).Take(query.PageSize).ToListAsync(ct);
        return ServiceResult<InvoicePageDto>.Success(
            new InvoicePageDto(rows.Select(InvoiceMapping.ToDto).ToArray(),
                query.Page, query.PageSize, total));
    }
}
