using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ApproveSchoolRegistrationCommand(Guid SchoolId)
    : IRequest<ServiceResult>;
