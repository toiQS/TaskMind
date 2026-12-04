using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ReactivateCompanyCommand(Guid CompanyId) : IRequest<ServiceResult>;
