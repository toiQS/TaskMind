using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to change a company's membership.</summary>
public sealed record ChangeCompanyMembershipCommand(Guid CompanyId, string Package) : IRequest<ServiceResult>;
