using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record RequestCompanyRegistrationCommand(CompanyRegistrationDto Request)
    : IRequest<ServiceResult<Guid>>;
