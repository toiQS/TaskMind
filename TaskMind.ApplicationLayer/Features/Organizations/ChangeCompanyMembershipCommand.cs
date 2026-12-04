using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ChangeCompanyMembershipCommand(Guid CompanyId, string Package) : IRequest<ServiceResult>;
