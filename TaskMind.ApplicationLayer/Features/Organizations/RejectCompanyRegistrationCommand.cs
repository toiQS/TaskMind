using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record RejectCompanyRegistrationCommand(Guid CompanyId, string? Reason)
    : IRequest<ServiceResult>;
