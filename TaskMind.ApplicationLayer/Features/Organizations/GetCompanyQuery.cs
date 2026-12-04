using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record GetCompanyQuery(Guid CompanyId) : IRequest<ServiceResult<PublicOrganizationDto>>;
