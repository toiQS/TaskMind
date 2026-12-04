using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record RequestSchoolRegistrationCommand(SchoolRegistrationDto Request)
    : IRequest<ServiceResult<Guid>>;
