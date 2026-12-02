using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record OrganizationRegistrationItemDto(
    Guid Id,
    string Name,
    string Field,
    string? TaxCode,
    string Email,
    string Phone,
    OrganizationAddressDto Address,
    string Status,
    DateTime JoinDate,
    Guid RequestedByUserId);
