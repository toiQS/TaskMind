using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to suspend a school.</summary>
public sealed record SuspendSchoolCommand(Guid SchoolId) : IRequest<ServiceResult>;
