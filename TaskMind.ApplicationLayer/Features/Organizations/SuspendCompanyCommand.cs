using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record SuspendCompanyCommand(Guid CompanyId) : IRequest<ServiceResult>;
