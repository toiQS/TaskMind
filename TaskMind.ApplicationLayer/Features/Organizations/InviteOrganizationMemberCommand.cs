using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

/// <summary>Represents a command to invite an organization member.</summary>
public sealed record InviteOrganizationMemberCommand(
    Guid OrganizationId, string Email, OrganizationMemberType MemberType)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles the organization member invitation workflow.</summary>
public sealed class InviteOrganizationMemberHandler :
    IRequestHandler<InviteOrganizationMemberCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    private readonly IEmailSender _emailSender;

    public InviteOrganizationMemberHandler(
        IApplicationDbContext db, ICurrentSessionProvider session, IEmailSender emailSender)
    {
        _db = db;
        _session = session;
        _emailSender = emailSender;
    }

    /// <summary>Processes the request to invite a organization member.</summary>
    public async Task<ServiceResult<Guid>> Handle(
        InviteOrganizationMemberCommand command, CancellationToken ct)
    {
        if (!Enum.IsDefined(command.MemberType) ||
            !OrganizationRules.IsValidEmail(command.Email))
            return ServiceResult<Guid>.Failure("Loại thành viên hoặc email không hợp lệ.");
        var actorId = _session.GetUserId();
        if (!actorId.HasValue || actorId.Value == Guid.Empty)
            return ServiceResult<Guid>.Unauthorized("Không xác định được tài khoản hiện tại.");
        var actor = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == actorId.Value, ct);
        if (actor is not { IsVerified: true, Status: EntityStatus.Active })
            return ServiceResult<Guid>.Forbidden("Tài khoản không đủ điều kiện gửi lời mời.");

        var isAuthorized = command.MemberType switch
        {
            OrganizationMemberType.Staff =>
                (actor is AdminCompany companyAdmin &&
                 companyAdmin.CompanyId == command.OrganizationId &&
                 await _db.Companies.AnyAsync(item => item.Id == command.OrganizationId &&
                     item.IsVerified && item.Status == EntityStatus.Active, ct)) ||
                (actor is Staff recruiter &&
                 recruiter.CompanyId == command.OrganizationId &&
                 recruiter.IsActive &&
                 recruiter.DepartmentRole == StaffDepartmentRole.HumanResources &&
                 recruiter.CanManageRecruitment &&
                 await _db.Companies.AnyAsync(item => item.Id == command.OrganizationId &&
                     item.IsVerified && item.Status == EntityStatus.Active, ct)),
            OrganizationMemberType.Teacher or OrganizationMemberType.Student =>
                actor is AdminSchool schoolAdmin &&
                schoolAdmin.SchoolId == command.OrganizationId &&
                await _db.Schools.AnyAsync(item => item.Id == command.OrganizationId &&
                    item.IsVerified && item.Status == EntityStatus.Active, ct),
            _ => false
        };
        if (!isAuthorized)
            return ServiceResult<Guid>.Forbidden("Bạn không có quyền mời thành viên vào tổ chức này.");

        var email = command.Email.Trim().ToLowerInvariant();
        var invitee = await _db.Users.SingleOrDefaultAsync(item =>
            item.Profile.Email.ToLower() == email &&
            item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (invitee is null)
            return ServiceResult<Guid>.NotFound("Chỉ có thể mời người dùng đã đăng ký và xác minh email.");
        var alreadyMember = command.MemberType switch
        {
            OrganizationMemberType.Staff => await _db.Staffs.AnyAsync(item =>
                item.CompanyId == command.OrganizationId && item.LinkedUserId == invitee.Id && item.IsActive, ct),
            OrganizationMemberType.Teacher => await _db.Teachers.AnyAsync(item =>
                item.SchoolId == command.OrganizationId && item.LinkedUserId == invitee.Id && item.IsActive, ct),
            OrganizationMemberType.Student => await _db.Students.AnyAsync(item =>
                item.SchoolId == command.OrganizationId && item.LinkedUserId == invitee.Id && item.IsActive, ct),
            _ => false
        };
        if (alreadyMember)
            return ServiceResult<Guid>.Failure("Người dùng đã là thành viên đang hoạt động của tổ chức.");
        var invitation = await _db.OrganizationInvitations.SingleOrDefaultAsync(item =>
                item.OrganizationId == command.OrganizationId &&
                item.InvitedUserId == invitee.Id &&
                item.MemberType == command.MemberType &&
                item.InvitationStatus == OrganizationInvitationStatus.Pending, ct);

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var expiresAt = DateTime.UtcNow.AddDays(7);
        if (invitation is null)
        {
            var invitationResult = OrganizationInvitation.Create(
                command.OrganizationId, invitee.Id, actor.Id, email, tokenHash, command.MemberType, expiresAt);
            if (!invitationResult.IsSuccess || invitationResult.Data is null)
                return ServiceResult<Guid>.Failure(invitationResult.Message);
            invitation = invitationResult.Data;
            _db.OrganizationInvitations.Add(invitation);
        }
        else
        {
            var renewed = invitation.Renew(tokenHash, expiresAt);
            if (!renewed.IsSuccess) return ServiceResult<Guid>.Failure(renewed.Message);
        }
        var audit = AuditLog.Record(actor.Id, "OrganizationMemberInvited",
            nameof(OrganizationInvitation), invitation.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<Guid>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await using var transaction = await _db.BeginTransactionAsync(ct);
        await _db.SaveChangesAsync(ct);

        var safeToken = HtmlEncoder.Default.Encode(token);
        var sent = await _emailSender.SendAsync(
            email,
            "Lời mời tham gia TaskMind",
            $"<p>Bạn được mời tham gia tổ chức trên TaskMind với vai trò {command.MemberType}.</p>" +
            $"<p>Mã lời mời có hiệu lực đến {expiresAt:O}:</p><p><strong>{safeToken}</strong></p>",
            ct);
        if (!sent)
        {
            await transaction.RollbackAsync(ct);
            return ServiceResult<Guid>.Error(
                "Không gửi được lời mời qua email; thay đổi chưa được lưu. Vui lòng thử lại.");
        }
        await transaction.CommitAsync(ct);
        return ServiceResult<Guid>.Success(invitation.Id, "Đã gửi lời mời qua email.");
    }
}
