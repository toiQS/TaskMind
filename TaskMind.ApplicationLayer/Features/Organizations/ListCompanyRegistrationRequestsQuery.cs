using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query to list company registration requests.</summary>
public sealed record ListCompanyRegistrationRequestsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<OrganizationRegistrationPageDto>>;
