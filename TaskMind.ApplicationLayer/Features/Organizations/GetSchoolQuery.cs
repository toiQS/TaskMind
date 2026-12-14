using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query that retrieves a school.</summary>
public sealed record GetSchoolQuery(Guid SchoolId) : IRequest<ServiceResult<PublicOrganizationDto>>;
