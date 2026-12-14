using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to reactivate a school.</summary>
public sealed record ReactivateSchoolCommand(Guid SchoolId) : IRequest<ServiceResult>;
