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

public sealed class GetExchangeContractHandler
    : IRequestHandler<GetExchangeContractQuery, ServiceResult<ExchangeContractDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public GetExchangeContractHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ExchangeContractDto>> Handle(GetExchangeContractQuery query, CancellationToken ct)
    {
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<ExchangeContractDto>.Forbidden();
        var contract = await _db.ExchangeContracts.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.ContractId, ct);
        if (contract is null) return ServiceResult<ExchangeContractDto>.NotFound("Không tìm thấy hợp đồng.");
        if (contract.PartyAAccountId != actor.Id && contract.PartyBAccountId != actor.Id)
            return ServiceResult<ExchangeContractDto>.Forbidden();
        return ServiceResult<ExchangeContractDto>.Success(ExchangeContractMapping.ToDto(contract));
    }
}
