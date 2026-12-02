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

internal static class ExchangeContractMapping
{
    public static ExchangeContractDto ToDto(ExchangeContract item) => new(
        item.Id,
        item.ProjectId,
        item.PartyAAccountId,
        item.PartyBAccountId,
        item.ContractValue.Amount,
        item.ContractValue.Currency,
        item.PaymentType.ToString(),
        item.ServiceFeePercent,
        item.ContractStatus.ToString(),
        item.CreateAt);
}
