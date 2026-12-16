using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Request to create a company skill reflection request.</summary>
public sealed record CreateSkillReflectionRequestCommand(
    Guid CompanyId, Guid StaffId, SkillReflectionRequestBody Request)
    : IRequest<ServiceResult<Guid>>;
