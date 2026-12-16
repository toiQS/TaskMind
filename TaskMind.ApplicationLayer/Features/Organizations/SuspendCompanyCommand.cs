using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to suspend a company.</summary>
public sealed record SuspendCompanyCommand(Guid CompanyId) : IRequest<ServiceResult>;
