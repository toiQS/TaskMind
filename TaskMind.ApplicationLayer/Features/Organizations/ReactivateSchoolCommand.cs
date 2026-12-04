using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ReactivateSchoolCommand(Guid SchoolId) : IRequest<ServiceResult>;
