using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayers.Features.Services.Organizations;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.APIs.Controllers;

/// <summary>Đăng ký tổ chức, xét duyệt hồ sơ và quản lý thông tin công ty hoặc trường.</summary>
public sealed class OrganizationsController(IMediator mediator) : ApiScaffoldControllerBase(mediator)
{
    /// <summary>Request company registration / Gửi yêu cầu đăng ký công ty</summary>
    [HttpPost("company-registration-requests")]
    [EndpointSummary("Request company registration / Gửi yêu cầu đăng ký công ty")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> RequestCompanyRegistration(
        [FromBody] CompanyRegistrationRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new RegisterCompanyCommand(request.Name, request.TaxCode, request.Email, request.Phone,
                new Address(request.Address.Street, request.Address.City, request.Address.Country)),
            id => new OrganizationResult(id, request.Name, "Company", request.Email, request.Phone, "Pending"),
            cancellationToken);
    }

    /// <summary>Request school registration / Gửi yêu cầu đăng ký trường học</summary>
    [HttpPost("school-registration-requests")]
    [EndpointSummary("Request school registration / Gửi yêu cầu đăng ký trường học")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> RequestSchoolRegistration(
        [FromBody] SchoolRegistrationRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new RegisterSchoolCommand(request.Name, request.Field, request.Email, request.Phone,
                new Address(request.Address.Street, request.Address.City, request.Address.Country)),
            id => new OrganizationResult(id, request.Name, "School", request.Email, request.Phone, "Pending"),
            cancellationToken);
    }

    /// <summary>List company registration requests / Liệt kê yêu cầu đăng ký công ty</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/company-registration-requests")]
    [EndpointSummary("List company registration requests / Liệt kê yêu cầu đăng ký công ty")]
    public async Task<ActionResult<ApiResult<PageResult<OrganizationResult>>>> ListCompanyRegistrationRequests(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return await Execute(new ListCompanyRegistrationRequestsQuery(status, page, pageSize),
            result => new PageResult<OrganizationResult>(
                result.Items.Select(item => new OrganizationResult(
                    item.Id, item.Name, "Company", item.Email, item.Phone, item.Status)).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);
    }

    /// <summary>List school registration requests / Liệt kê yêu cầu đăng ký trường</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/school-registration-requests")]
    [EndpointSummary("List school registration requests / Liệt kê yêu cầu đăng ký trường")]
    public async Task<ActionResult<ApiResult<PageResult<OrganizationResult>>>> ListSchoolRegistrationRequests(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return await Execute(new ListSchoolRegistrationRequestsQuery(status, page, pageSize),
            result => new PageResult<OrganizationResult>(
                result.Items.Select(item => new OrganizationResult(
                    item.Id, item.Name, "School", item.Email, item.Phone, item.Status)).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);
    }

    /// <summary>Approve company registration / Phê duyệt đăng ký công ty</summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/company-registration-requests/{companyId:guid}/approve")]
    [EndpointSummary("Approve company registration / Phê duyệt đăng ký công ty")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveCompanyRegistration(
        Guid companyId, CancellationToken cancellationToken)
    {
        return await Execute(new DecideCompanyRegistrationCommand(companyId, true),
            (success, message) => new OperationResult(companyId, success ? "success" : "failed", message),
            cancellationToken);
    }

    /// <summary>Reject company registration / Từ chối đăng ký công ty</summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/company-registration-requests/{companyId:guid}/reject")]
    [EndpointSummary("Reject company registration / Từ chối đăng ký công ty")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectCompanyRegistration(
        Guid companyId, CancellationToken cancellationToken)
    {
        return await Execute(new DecideCompanyRegistrationCommand(companyId, false),
            (success, message) => new OperationResult(companyId, success ? "success" : "failed", message),
            cancellationToken);
    }

    /// <summary>Approve school registration / Phê duyệt đăng ký trường</summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/school-registration-requests/{schoolId:guid}/approve")]
    [EndpointSummary("Approve school registration / Phê duyệt đăng ký trường")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveSchoolRegistration(
        Guid schoolId, CancellationToken cancellationToken)
    {
        return await Execute(new DecideSchoolRegistrationCommand(schoolId, true),
            (success, message) => new OperationResult(schoolId, success ? "success" : "failed", message),
            cancellationToken);
    }

    /// <summary>Reject school registration / Từ chối đăng ký trường</summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/school-registration-requests/{schoolId:guid}/reject")]
    [EndpointSummary("Reject school registration / Từ chối đăng ký trường")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectSchoolRegistration(
        Guid schoolId, CancellationToken cancellationToken)
    {
        return await Execute(new DecideSchoolRegistrationCommand(schoolId, false),
            (success, message) => new OperationResult(schoolId, success ? "success" : "failed", message),
            cancellationToken);
    }

    /// <summary>Get company / Lấy thông tin công ty</summary>
    [HttpGet("companies/{companyId:guid}")]
    [EndpointSummary("Get company / Lấy thông tin công ty")]
    public async Task<ActionResult<ApiResult<CompanyOrganizationInfo>>> GetCompany(
        Guid companyId, CancellationToken cancellationToken)
    {
        return await Execute(new GetCompanyQuery(companyId), result => result, cancellationToken);
    }

    /// <summary>Update company / Cập nhật công ty</summary>
    [HttpPatch("companies/{companyId:guid}")]
    [EndpointSummary("Update company / Cập nhật công ty")]
    public async Task<ActionResult<ApiResult<CompanyOrganizationInfo>>> UpdateCompany(
        Guid companyId, [FromBody] CompanyInformationRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new UpdateCompanyCommand(companyId,
                new OrganizationUpdateDto(request.Name, string.Empty, request.Email, request.Phone,
                    new OrganizationAddressDto(
                        request.Address.Street, request.Address.City, request.Address.Country))),
            (_, _) => new CompanyOrganizationInfo(
                companyId, request.Name, request.Email, request.Phone, "Active"),
            cancellationToken);
    }

    /// <summary>Get school / Lấy thông tin trường</summary>
    [AllowAnonymous]
    [HttpGet("schools/{schoolId:guid}")]
    [EndpointSummary("Get school / Lấy thông tin trường")]
    public async Task<ActionResult<ApiResult<OrganizationRegistrationItem>>> GetSchool(
        Guid schoolId, CancellationToken cancellationToken)
    {
        return await Execute(new GetSchoolProfileQuery(schoolId), result => result, cancellationToken);
    }

    /// <summary>Update school / Cập nhật trường</summary>
    [HttpPatch("schools/{schoolId:guid}")]
    [EndpointSummary("Update school / Cập nhật trường")]
    public async Task<ActionResult<ApiResult<OrganizationResult>>> UpdateSchool(
        Guid schoolId, [FromBody] SchoolInformationRequest request, CancellationToken cancellationToken)
    {
        return await Execute(new UpdateSchoolInformationCommand(schoolId, request.Name, request.Field,
                request.Email, request.Phone,
                new Address(request.Address.Street, request.Address.City, request.Address.Country)),
            (_, _) => new OrganizationResult(
                schoolId, request.Name, "School", request.Email, request.Phone, "Active"),
            cancellationToken);
    }

    public sealed record CompanyRegistrationRequest(
        [property: Required] string Name,
        [property: Required] string TaxCode,
        [property: Required] string Email,
        [property: Required] string Phone,
        [property: Required] OrganizationAddressDto Address);

    public sealed record SchoolRegistrationRequest(
        [property: Required] string Name,
        string Field,
        [property: Required] string Email,
        string Phone,
        [property: Required] OrganizationAddressDto Address);

    public sealed record CompanyInformationRequest(
        [property: Required] string Name,
        [property: Required] string Email,
        [property: Required] string Phone,
        [property: Required] OrganizationAddressDto Address);

    public sealed record SchoolInformationRequest(
        [property: Required] string Name,
        string Field,
        [property: Required] string Email,
        string Phone,
        [property: Required] OrganizationAddressDto Address);
}
