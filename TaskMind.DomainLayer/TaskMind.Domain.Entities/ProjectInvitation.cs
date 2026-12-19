using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(TokenHash), IsUnique = true)]
[Index(nameof(ProjectId), nameof(InvitedAccountId), nameof(InvitationStatus))]
public sealed class ProjectInvitation : AggregateRoot
{
    public Guid ProjectId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(ProjectId))]
    public Project Project { get; private set; } = null!;
    public Guid InvitedAccountId { get; private set; }
    public Guid InvitedByAccountId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public ProjectRole Role { get; private set; }
    public string Message { get; private set; } = string.Empty;
    public ProjectInvitationStatus InvitationStatus { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? AcceptedAtUtc { get; private set; }

    private ProjectInvitation() { }

    private ProjectInvitation(
        Guid projectId, Guid invitedAccountId, Guid invitedByAccountId, string email,
        string tokenHash, ProjectRole role, string message, DateTime expiresAtUtc)
    {
        ProjectId = projectId;
        InvitedAccountId = invitedAccountId;
        InvitedByAccountId = invitedByAccountId;
        Email = email;
        TokenHash = tokenHash;
        Role = role;
        Message = message;
        InvitationStatus = ProjectInvitationStatus.Pending;
        ExpiresAtUtc = expiresAtUtc;
    }

    public static Result<ProjectInvitation> Create(
        Guid projectId, Guid invitedAccountId, Guid invitedByAccountId, string email,
        string tokenHash, ProjectRole role, string? message, DateTime expiresAtUtc)
    {
        if (projectId == Guid.Empty || invitedAccountId == Guid.Empty ||
            invitedByAccountId == Guid.Empty || invitedAccountId == invitedByAccountId)
            return Result<ProjectInvitation>.Failure("Thông tin tài khoản hoặc dự án không hợp lệ.");
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(tokenHash) ||
            !Enum.IsDefined(role) || role == ProjectRole.Owner)
            return Result<ProjectInvitation>.Failure("Email, token hoặc vai trò lời mời không hợp lệ.");
        if (message?.Length > 1000 || expiresAtUtc <= DateTime.UtcNow)
            return Result<ProjectInvitation>.Failure("Nội dung hoặc thời hạn lời mời không hợp lệ.");
        return Result<ProjectInvitation>.Success(new ProjectInvitation(
            projectId, invitedAccountId, invitedByAccountId, email.Trim().ToLowerInvariant(),
            tokenHash, role, message?.Trim() ?? string.Empty, expiresAtUtc));
    }

    public Result Renew(string tokenHash, ProjectRole role, string? message, DateTime expiresAtUtc)
    {
        if (InvitationStatus != ProjectInvitationStatus.Pending ||
            string.IsNullOrWhiteSpace(tokenHash) || message?.Length > 1000 ||
            expiresAtUtc <= DateTime.UtcNow || !Enum.IsDefined(role) || role == ProjectRole.Owner)
            return Result.Failure("Lời mời không còn ở trạng thái có thể gửi lại.");
        TokenHash = tokenHash;
        Role = role;
        Message = message?.Trim() ?? string.Empty;
        ExpiresAtUtc = expiresAtUtc;
        return Result.Success();
    }

    public Result Accept(Guid accountId, string email, DateTime nowUtc)
    {
        if (InvitationStatus != ProjectInvitationStatus.Pending)
            return Result.Failure("Lời mời không còn ở trạng thái chờ xác nhận.");
        if (ExpiresAtUtc <= nowUtc)
        {
            InvitationStatus = ProjectInvitationStatus.Expired;
            return Result.Failure("Lời mời đã hết hạn.");
        }
        if (accountId != InvitedAccountId ||
            !string.Equals(email, Email, StringComparison.OrdinalIgnoreCase))
            return Result.Failure("Lời mời không dành cho tài khoản hiện tại.");
        InvitationStatus = ProjectInvitationStatus.Accepted;
        AcceptedAtUtc = nowUtc;
        return Result.Success();
    }
}
