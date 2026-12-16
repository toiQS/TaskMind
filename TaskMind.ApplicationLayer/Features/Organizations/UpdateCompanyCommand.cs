using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to update a company.</summary>
public sealed record UpdateCompanyCommand(Guid CompanyId, OrganizationUpdateDto Request)
    : IRequest<ServiceResult>;
