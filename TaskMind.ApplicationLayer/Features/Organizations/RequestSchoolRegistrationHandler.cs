using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Handles school registration submissions.</summary>
public sealed class RequestSchoolRegistrationHandler
    : IRequestHandler<RequestSchoolRegistrationCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public RequestSchoolRegistrationHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to submit a request for a school registration.</summary>
    public async Task<ServiceResult<Guid>> Handle(RequestSchoolRegistrationCommand command, CancellationToken ct)
    {
        var user = await OrganizationRules.GetCurrentUser(_db, _session, ct);
        if (user is null)
            return ServiceResult<Guid>.Forbidden("Chỉ người dùng đã xác minh mới có thể đăng ký cơ sở đào tạo.");

        var email = command.Request.Email?.Trim().ToLowerInvariant();
        if (!OrganizationRules.IsValidEmail(email))
            return ServiceResult<Guid>.Failure("Email cơ sở đào tạo không hợp lệ.");
        if (string.IsNullOrWhiteSpace(command.Request.Field) ||
            string.IsNullOrWhiteSpace(command.Request.Phone) ||
            !OrganizationRules.IsAddressValid(command.Request.Address))
            return ServiceResult<Guid>.Failure("Lĩnh vực, số điện thoại và địa chỉ cơ sở đào tạo là bắt buộc.");
        var created = School.Create(
            command.Request.SchoolName,
            command.Request.Field,
            email!,
            command.Request.Phone,
            user.Id,
            OrganizationRules.ToAddress(command.Request.Address));
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        if (await _db.Schools.AnyAsync(item => item.Email.ToUpper() == email!.ToUpper(), ct))
            return ServiceResult<Guid>.Failure("Email cơ sở đào tạo đã được đăng ký.");

        _db.Schools.Add(created.Data);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (OrganizationRules.IsUniqueViolation(exception, "IX_Schools_Email"))
        {
            return ServiceResult<Guid>.Failure("Email cơ sở đào tạo đã được đăng ký.");
        }
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi yêu cầu đăng ký cơ sở đào tạo.");
    }
}
