using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to submit a request for a company registration.</summary>
public sealed record RequestCompanyRegistrationCommand(CompanyRegistrationDto Request)
    : IRequest<ServiceResult<Guid>>;
