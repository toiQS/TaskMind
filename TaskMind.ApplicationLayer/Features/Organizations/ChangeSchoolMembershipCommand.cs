using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ChangeSchoolMembershipCommand(Guid SchoolId, string Package) : IRequest<ServiceResult>;
