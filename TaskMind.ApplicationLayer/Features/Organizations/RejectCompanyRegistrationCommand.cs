using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to reject a company registration.</summary>
public sealed record RejectCompanyRegistrationCommand(Guid CompanyId, string? Reason)
    : IRequest<ServiceResult>;
