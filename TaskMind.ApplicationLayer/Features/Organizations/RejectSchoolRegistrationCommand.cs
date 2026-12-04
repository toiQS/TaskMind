using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record RejectSchoolRegistrationCommand(Guid SchoolId, string? Reason)
    : IRequest<ServiceResult>;
