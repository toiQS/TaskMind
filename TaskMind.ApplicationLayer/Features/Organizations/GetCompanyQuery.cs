using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query that retrieves a company.</summary>
public sealed record GetCompanyQuery(Guid CompanyId) : IRequest<ServiceResult<PublicOrganizationDto>>;
