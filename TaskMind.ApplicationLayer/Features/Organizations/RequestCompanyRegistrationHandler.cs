using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles company registration submissions.</summary>
public sealed class RequestCompanyRegistrationHandler
    : IRequestHandler<RequestCompanyRegistrationCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public RequestCompanyRegistrationHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to submit a request for a company registration.</summary>
    public async Task<ServiceResult<Guid>> Handle(RequestCompanyRegistrationCommand command, CancellationToken ct)
    {
        var user = await OrganizationRules.GetCurrentUser(_db, _session, ct);
        if (user is null)
            return ServiceResult<Guid>.Forbidden("Chỉ người dùng đã xác minh mới có thể đăng ký công ty.");

        var email = command.Request.Email?.Trim().ToLowerInvariant();
        if (!OrganizationRules.IsValidEmail(email))
            return ServiceResult<Guid>.Failure("Email công ty không hợp lệ.");
        if (string.IsNullOrWhiteSpace(command.Request.Field) ||
            string.IsNullOrWhiteSpace(command.Request.Phone) ||
            !OrganizationRules.IsAddressValid(command.Request.Address))
            return ServiceResult<Guid>.Failure("Lĩnh vực, số điện thoại và địa chỉ công ty là bắt buộc.");
        var taxCode = command.Request.TaxCode?.Trim();
        if (taxCode is null || taxCode.Length is < 10 or > 13 || taxCode.Any(character => !char.IsDigit(character)))
            return ServiceResult<Guid>.Failure("Mã số thuế phải gồm 10 đến 13 chữ số.");

        var created = Company.Create(
            command.Request.CompanyName,
            taxCode,
            command.Request.Field,
            email!,
            command.Request.Phone,
            user.Id,
            OrganizationRules.ToAddress(command.Request.Address));
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        if (await _db.Companies.AnyAsync(item =>
                item.TaxCode == taxCode || item.Email.ToUpper() == email!.ToUpper(), ct))
            return ServiceResult<Guid>.Failure("Mã số thuế hoặc email công ty đã được đăng ký.");

        _db.Companies.Add(created.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (OrganizationRules.IsUniqueViolation(
                   exception, "IX_Companies_TaxCode", "IX_Companies_Email"))
        {
            return ServiceResult<Guid>.Failure("Mã số thuế hoặc email công ty đã được đăng ký.");
        }
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi yêu cầu đăng ký công ty.");
    }
}
