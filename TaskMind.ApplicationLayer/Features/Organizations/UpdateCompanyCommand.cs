using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record UpdateCompanyCommand(Guid CompanyId, OrganizationUpdateDto Request)
    : IRequest<ServiceResult>;
