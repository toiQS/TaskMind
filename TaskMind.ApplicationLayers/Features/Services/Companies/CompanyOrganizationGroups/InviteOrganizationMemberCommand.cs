using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.ApplicationLayers.Features.Services.Companies;

public sealed record InviteOrganizationMemberCommand(
    Guid OrganizationId, string Email, OrganizationMemberType MemberType)
    : IRequest<ServiceResult<Guid>>;
