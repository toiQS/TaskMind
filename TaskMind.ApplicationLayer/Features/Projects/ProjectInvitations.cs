using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.ApplicationLayer.Models.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record InviteProjectCollaboratorCommand(
    Guid ProjectId, ProjectInvitationRequest Request)
    : IRequest<ServiceResult<Guid>>;

public sealed record AcceptProjectInvitationCommand(string InvitationToken)
    : IRequest<ServiceResult<ProjectMemberResult>>;

public sealed class ProjectInvitationHandlers :
    IRequestHandler<InviteProjectCollaboratorCommand, ServiceResult<Guid>>,
    IRequestHandler<AcceptProjectInvitationCommand, ServiceResult<ProjectMemberResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    private readonly IEmailSender _emailSender;

    public ProjectInvitationHandlers(
        IApplicationDbContext db, ICurrentSessionProvider session, IEmailSender emailSender)
    {
        _db = db;
        _session = session;
        _emailSender = emailSender;
    }

    public async Task<ServiceResult<Guid>> Handle(
        InviteProjectCollaboratorCommand command, CancellationToken ct)
    {
        if (!AuthRules.IsValidEmail(command.Request.Email) ||
            !ProjectRules.TryEnum(command.Request.Role, out ProjectRole? role) ||
            role is null || role == ProjectRole.Owner ||
            command.Request.Message?.Length > 1000)
            return ServiceResult<Guid>.Failure("Email, nội dung hoặc vai trò lời mời không hợp lệ.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null)
            return ServiceResult<Guid>.Unauthorized();
        var project = await _db.Projects.SingleOrDefaultAsync(
            item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress ||
            !await ProjectRules.CanManage(_db, actor, project, ct))
            return ServiceResult<Guid>.Forbidden();

        var email = command.Request.Email.Trim();
        var candidates = await AccountEmailQueries.FindByEmailAsync(_db, email, ct);
        var activeCandidates = candidates.Where(item =>
            item.IsVerified && item.Status == EntityStatus.Active).ToArray();
        var eligible = new List<Account>();
        foreach (var candidate in activeCandidates)
        {
            if (await ProjectRules.IsEligibleMember(_db, candidate, project, ct))
                eligible.Add(candidate);
        }
        var invitedAccount = SelectInvitee(eligible, project);
        if (invitedAccount is null)
            return ServiceResult<Guid>.NotFound(
                "Không tìm thấy tài khoản duy nhất, đang hoạt động và đủ điều kiện tham gia dự án.");
        if (await _db.ProjectMembers.AnyAsync(item =>
                EF.Property<Guid>(item, "ProjectId") == project.Id &&
                item.AccountId == invitedAccount.Id && item.LeftAt == null, ct))
            return ServiceResult<Guid>.Conflict("Tài khoản đã là thành viên đang hoạt động của dự án.");

        var existing = await _db.ProjectInvitations.SingleOrDefaultAsync(item =>
            item.ProjectId == project.Id &&
            item.InvitedAccountId == invitedAccount.Id &&
            item.InvitationStatus == ProjectInvitationStatus.Pending, ct);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var expiresAt = DateTime.UtcNow.AddDays(7);
        if (existing is null)
        {
            var created = ProjectInvitation.Create(project.Id, invitedAccount.Id, actor.Id,
                email, tokenHash, role.Value, command.Request.Message, expiresAt);
            if (!created.IsSuccess || created.Data is null)
                return ServiceResult<Guid>.Failure(created.Message);
            existing = created.Data;
            _db.ProjectInvitations.Add(existing);
        }
        else
        {
            var renewed = existing.Renew(tokenHash, role.Value, command.Request.Message, expiresAt);
            if (!renewed.IsSuccess)
                return ServiceResult<Guid>.Failure(renewed.Message);
        }

        var audit = AuditLog.Record(actor.Id, "ProjectCollaboratorInvited",
            nameof(ProjectInvitation), existing.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<Guid>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await using var transaction = await _db.BeginTransactionAsync(ct);
        await _db.SaveChangesAsync(ct);

        var safeMessage = HtmlEncoder.Default.Encode(command.Request.Message ?? string.Empty);
        var safeToken = HtmlEncoder.Default.Encode(token);
        var sent = await _emailSender.SendAsync(
            email,
            $"Lời mời tham gia dự án {project.Title}",
            $"<p>Bạn được mời tham gia dự án <strong>{HtmlEncoder.Default.Encode(project.Title)}</strong> " +
            $"với vai trò {role.Value}.</p>" +
            (safeMessage.Length == 0 ? string.Empty : $"<p>{safeMessage}</p>") +
            $"<p>Mã lời mời có hiệu lực đến {expiresAt:O}:</p><p><strong>{safeToken}</strong></p>",
            ct);
        if (!sent)
        {
            await transaction.RollbackAsync(ct);
            return ServiceResult<Guid>.Error(
                "Không gửi được lời mời qua email; thay đổi chưa được lưu. Vui lòng thử lại.");
        }
        await transaction.CommitAsync(ct);
        return ServiceResult<Guid>.Success(existing.Id, "Đã gửi lời mời cộng tác.");
    }

    public async Task<ServiceResult<ProjectMemberResult>> Handle(
        AcceptProjectInvitationCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.InvitationToken) ||
            command.InvitationToken.Length > 512)
            return ServiceResult<ProjectMemberResult>.Failure("Mã lời mời không hợp lệ.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null)
            return ServiceResult<ProjectMemberResult>.Unauthorized();
        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(command.InvitationToken)));
        var invitation = await _db.ProjectInvitations.SingleOrDefaultAsync(item =>
            item.TokenHash == tokenHash &&
            item.InvitationStatus == ProjectInvitationStatus.Pending, ct);
        if (invitation is null)
            return ServiceResult<ProjectMemberResult>.NotFound("Không tìm thấy lời mời đang chờ.");
        var project = await _db.Projects.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == invitation.ProjectId, ct);
        if (project is null)
            return ServiceResult<ProjectMemberResult>.NotFound("Không tìm thấy dự án.");
        if (project.ProjectStatus != ProjectStatus.InProgress ||
            invitation.InvitedAccountId != actor.Id ||
            !await ProjectRules.IsEligibleMember(_db, actor, project, ct))
            return ServiceResult<ProjectMemberResult>.Forbidden();
        if (project.Members.Any(item => item.AccountId == actor.Id && item.IsActive))
            return ServiceResult<ProjectMemberResult>.Conflict(
                "Tài khoản đã là thành viên đang hoạt động của dự án.");

        var accepted = invitation.Accept(actor.Id, actor.Profile.Email, DateTime.UtcNow);
        if (!accepted.IsSuccess)
        {
            if (invitation.InvitationStatus == ProjectInvitationStatus.Expired)
                await _db.SaveChangesAsync(ct);
            return ServiceResult<ProjectMemberResult>.Failure(accepted.Message);
        }
        var assigned = project.AssignMember(actor.Id, invitation.Role);
        if (!assigned.IsSuccess)
            return ServiceResult<ProjectMemberResult>.Failure(assigned.Message);
        var member = project.Members.SingleOrDefault(item =>
            item.AccountId == actor.Id && item.IsActive);
        if (member is null)
            return ServiceResult<ProjectMemberResult>.Error(
                "Không tìm thấy thành viên dự án sau khi chấp nhận lời mời.");
        _db.Entry(member).State = EntityState.Added;
        var audit = AuditLog.Record(actor.Id, "ProjectCollaboratorInvitationAccepted",
            nameof(ProjectInvitation), invitation.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<ProjectMemberResult>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        var displayName = $"{actor.Profile.FirstName} {actor.Profile.LastName}".Trim();
        return ServiceResult<ProjectMemberResult>.Success(
            new ProjectMemberResult(actor.Id, displayName, invitation.Role.ToString(), "Active"),
            "Đã chấp nhận lời mời dự án.");
    }

    private static Account? SelectInvitee(IReadOnlyCollection<Account> eligible, Project project)
    {
        var specific = project.SourceType switch
        {
            ProjectSourceType.Company => eligible.OfType<Staff>()
                .Where(item => item.CompanyId == project.OwningEntityId).ToArray(),
            ProjectSourceType.School => eligible.OfType<Student>()
                .Where(item => item.SchoolId == project.OwningEntityId).ToArray(),
            _ => Array.Empty<Account>()
        };
        if (specific.Length == 1)
            return specific[0];
        if (specific.Length > 1)
            return null;

        var users = eligible.OfType<User>().ToArray();
        if (users.Length == 1)
            return users[0];
        return eligible.Count == 1 ? eligible.Single() : null;
    }
}
