using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record SuspendSchoolCommand(Guid SchoolId) : IRequest<ServiceResult>;
