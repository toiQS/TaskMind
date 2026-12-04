using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record GetSchoolQuery(Guid SchoolId) : IRequest<ServiceResult<PublicOrganizationDto>>;
