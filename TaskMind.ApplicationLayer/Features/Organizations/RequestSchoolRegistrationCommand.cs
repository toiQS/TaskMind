using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to submit a request for a school registration.</summary>
public sealed record RequestSchoolRegistrationCommand(SchoolRegistrationDto Request)
    : IRequest<ServiceResult<Guid>>;
