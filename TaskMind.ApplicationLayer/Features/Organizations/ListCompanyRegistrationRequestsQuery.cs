using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record ListCompanyRegistrationRequestsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<OrganizationRegistrationPageDto>>;
