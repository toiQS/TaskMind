using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to approve a school registration.</summary>
public sealed record ApproveSchoolRegistrationCommand(Guid SchoolId)
    : IRequest<ServiceResult>;
