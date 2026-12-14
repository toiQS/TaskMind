using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to update a school.</summary>
public sealed record UpdateSchoolCommand(Guid SchoolId, OrganizationUpdateDto Request)
    : IRequest<ServiceResult>;
