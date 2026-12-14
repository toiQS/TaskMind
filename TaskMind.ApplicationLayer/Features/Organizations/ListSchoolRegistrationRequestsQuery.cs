using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a query to list school registration requests.</summary>
public sealed record ListSchoolRegistrationRequestsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<OrganizationRegistrationPageDto>>;
