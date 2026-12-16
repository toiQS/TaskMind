using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to accept or reject a skill reflection request.</summary>
public sealed record ReviewSkillReflectionRequestCommand(Guid RequestId, bool Accept, string? Reason)
    : IRequest<ServiceResult>;
