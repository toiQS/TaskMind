using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record UpdateSchoolCommand(Guid SchoolId, OrganizationUpdateDto Request)
    : IRequest<ServiceResult>;
