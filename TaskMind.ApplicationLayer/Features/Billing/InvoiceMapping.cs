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

internal static class InvoiceMapping
{
    public static InvoiceDto ToDto(Invoice item) => new(
        item.Id,
        item.SourceType.ToString(),
        item.SourceRefId,
        item.Amount.Amount,
        item.Amount.Currency,
        item.InvoiceStatus.ToString(),
        item.PaidAtUtc,
        item.CreateAt);
}
