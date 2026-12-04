using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ApproveCompanyRegistrationCommand(Guid CompanyId)
    : IRequest<ServiceResult>;
