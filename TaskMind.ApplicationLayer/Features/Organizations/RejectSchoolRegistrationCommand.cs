using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to reject a school registration.</summary>
public sealed record RejectSchoolRegistrationCommand(Guid SchoolId, string? Reason)
    : IRequest<ServiceResult>;
