using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to reactivate a company.</summary>
public sealed record ReactivateCompanyCommand(Guid CompanyId) : IRequest<ServiceResult>;
