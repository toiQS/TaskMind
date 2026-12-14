using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to change a school's membership.</summary>
public sealed record ChangeSchoolMembershipCommand(Guid SchoolId, string Package) : IRequest<ServiceResult>;
