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

public sealed class ListExchangeContractsHandler
    : IRequestHandler<ListExchangeContractsQuery, ServiceResult<ExchangeContractPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListExchangeContractsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ExchangeContractPageDto>> Handle(
        ListExchangeContractsQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<ExchangeContractPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<ExchangeContractPageDto>.Forbidden();
        var project = await _db.Projects.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null) return ServiceResult<ExchangeContractPageDto>.NotFound("Không tìm thấy dự án.");
        if (!project.IsExchangeProject)
            return ServiceResult<ExchangeContractPageDto>.Failure("Dự án không phải dự án trao đổi thương mại.");
        var contracts = _db.ExchangeContracts.AsNoTracking()
            .Where(item => item.ProjectId == project.Id &&
                           (item.PartyAAccountId == actor.Id || item.PartyBAccountId == actor.Id));
        var total = await contracts.CountAsync(ct);
        var rows = await contracts.OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .ToArrayAsync(ct);
        return ServiceResult<ExchangeContractPageDto>.Success(
            new ExchangeContractPageDto(rows.Select(ExchangeContractMapping.ToDto).ToArray(),
                query.Page, query.PageSize, total));
    }
}
