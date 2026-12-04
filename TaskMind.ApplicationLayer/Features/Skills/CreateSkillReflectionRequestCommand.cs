using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed record CreateSkillReflectionRequestCommand(
    Guid CompanyId, Guid StaffId, SkillReflectionRequestBody Request)
    : IRequest<ServiceResult<Guid>>;
