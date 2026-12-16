using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to approve a company registration.</summary>
public sealed record ApproveCompanyRegistrationCommand(Guid CompanyId)
    : IRequest<ServiceResult>;
