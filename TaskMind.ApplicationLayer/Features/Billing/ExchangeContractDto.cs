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

public sealed record ExchangeContractDto(
    Guid Id,
    Guid ProjectId,
    Guid PartyAAccountId,
    Guid PartyBAccountId,
    decimal ContractValue,
    string Currency,
    string PaymentType,
    decimal ServiceFeePercent,
    string Status,
    DateTimeOffset CreatedAtUtc);
