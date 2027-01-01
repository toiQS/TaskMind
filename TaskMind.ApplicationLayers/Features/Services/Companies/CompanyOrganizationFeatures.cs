using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.ApplicationLayers.Features.Services.Companies;

public sealed record CompanyOrganizationInfo(
    Guid Id, string Name, string Email, string Phone, string Status);
public sealed record GetCompanyQuery(Guid CompanyId) : IRequest<ServiceResult<CompanyOrganizationInfo>>;
public sealed record UpdateCompanyCommand(Guid CompanyId, OrganizationUpdateDto Request)
    : IRequest<ServiceResult>;
public sealed record InviteOrganizationMemberCommand(
    Guid OrganizationId, string Email, OrganizationMemberType MemberType)
    : IRequest<ServiceResult<Guid>>;

public sealed class CompanyOrganizationHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<GetCompanyQuery, ServiceResult<CompanyOrganizationInfo>>,
    IRequestHandler<UpdateCompanyCommand, ServiceResult>,
    IRequestHandler<InviteOrganizationMemberCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<CompanyOrganizationInfo>> Handle(GetCompanyQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<CompanyOrganizationInfo>.Unauthorized();
        var company = await LoadCompany(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<CompanyOrganizationInfo>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageCompanyInformation(userId))
            return ServiceResult<CompanyOrganizationInfo>.Forbidden("Bạn không có quyền xem thông tin công ty.");
        return ServiceResult<CompanyOrganizationInfo>.Success(new CompanyOrganizationInfo(
            company.Id, company.CompanyName, company.Email, company.Phone, company.Status.ToString()));
    }

    public async Task<ServiceResult> Handle(UpdateCompanyCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        var request = command.Request;
        var result = company.UpdateInformation(userId, request.Name, request.Email, request.Phone,
            new Address(request.Address.Street, request.Address.City, request.Address.Country));
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<Guid>> Handle(InviteOrganizationMemberCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<Guid>.Unauthorized();
        var company = await LoadCompany(command.OrganizationId, ct);
        if (company is null) return ServiceResult<Guid>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageCompanyInformation(userId))
            return ServiceResult<Guid>.Forbidden("Bạn không có quyền thêm nhân viên vào công ty.");
        if (command.MemberType != OrganizationMemberType.Staff)
            return ServiceResult<Guid>.Failure("Công ty chỉ có thể thêm thành viên loại Staff qua API này.");

        var email = command.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            return ServiceResult<Guid>.Failure("Email nhân viên không được để trống.");
        var member = await db.Users.SingleOrDefaultAsync(
            item => item.Profile.Email.ToUpper() == email.ToUpper(), ct);
        if (member is null || member.Status != EntityStatus.Active)
            return ServiceResult<Guid>.NotFound("Không tìm thấy tài khoản người dùng đang hoạt động.");

        var added = company.AddMember(userId, member.Id);
        if (!added.IsSuccess)
            return added.IsConflict
                ? ServiceResult<Guid>.Conflict(added.Message)
                : added.IsForbidden
                    ? ServiceResult<Guid>.Forbidden(added.Message)
                    : ServiceResult<Guid>.Failure(added.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(member.Id, "Đã thêm nhân viên vào công ty.");
    }

    private Task<Company?> LoadCompany(Guid id, CancellationToken ct) =>
        db.Companies.Include(item => item.Members)
            .Include(item => item.Departments).ThenInclude(department => department.Members)
            .SingleOrDefaultAsync(item => item.Id == id, ct);
}
