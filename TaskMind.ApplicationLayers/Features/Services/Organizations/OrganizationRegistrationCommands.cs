using MediatR;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.ApplicationLayers.Features.Services.Organizations;

public sealed record RegisterCompanyCommand(
    string Name, string TaxCode, string Email, string Phone, Address Address) : IRequest<ServiceResult<Guid>>;

public sealed record RegisterSchoolCommand(
    string Name, string Field, string Email, string Phone, Address Address) : IRequest<ServiceResult<Guid>>;

public sealed record GetSchoolProfileQuery(Guid SchoolId) : IRequest<ServiceResult<OrganizationRegistrationItem>>;

public sealed record ListCompanyRegistrationRequestsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<OrganizationRegistrationItem>>>;

public sealed record ListSchoolRegistrationRequestsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<OrganizationRegistrationItem>>>;

public sealed record DecideCompanyRegistrationCommand(Guid CompanyId, bool Approve) : IRequest<ServiceResult>;

public sealed record DecideSchoolRegistrationCommand(Guid SchoolId, bool Approve) : IRequest<ServiceResult>;

public sealed record UpdateSchoolInformationCommand(
    Guid SchoolId, string Name, string Field, string Email, string Phone, Address Address) : IRequest<ServiceResult>;

public sealed record OrganizationRegistrationItem(
    Guid Id, string Name, string Email, string Phone, string Status);
