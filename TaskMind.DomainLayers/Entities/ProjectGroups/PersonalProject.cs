using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups
{
    #region personal project
    /// <summary>Dự án cá nhân, không thuộc công ty hay nhà trường.</summary>
    public class PersonalProject : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid ProjectId { get; private set; }
        public Project Project { get; private set; } = null!;
        public Guid OwnerUserId { get; private set; }
        /// <summary>null cho đến khi có người thứ hai tham gia.</summary>
        public Chat? Chat { get; private set; }

        private readonly List<PersonalProjectMember> _members = new();
        public IReadOnlyCollection<PersonalProjectMember> Members => _members.AsReadOnly();

        private PersonalProject() { }

        public static ServiceResult<PersonalProject> Create(User owner, string title, string description)
        {
            if (owner is not { Status: EntityStatus.Active })
                return ServiceResult<PersonalProject>.Forbidden(Denied);
            var project = Project.Create(title?.Trim() ?? string.Empty, description?.Trim() ?? string.Empty);
            if (!project.IsSuccess) return ServiceResult<PersonalProject>.Failure(project.Message);

            var personal = new PersonalProject
            {
                Project = project.Data!,
                ProjectId = project.Data!.Id,
                OwnerUserId = owner.Id
            };
            var member = PersonalProjectMember.Invite(personal.Id, owner.Id);
            member.Join();
            personal._members.Add(member);
            return ServiceResult<PersonalProject>.Success(personal);
        }

        private PersonalProjectMember? Find(Guid userId) => _members.FirstOrDefault(m => m.UserId == userId);
        private PersonalProjectMember? Active(Guid userId) => Find(userId) is { IsActive: true } m ? m : null;
        private bool IsClosed => Project.ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled;

        #region thành viên
        public ServiceResult Invite(Guid actorUserId, User user)
        {
            if (actorUserId != OwnerUserId) return ServiceResult.Forbidden(Denied);
            if (user is not { Status: EntityStatus.Active } || IsClosed)
                return ServiceResult.Failure("Không thể mời người này.");

            var member = Find(user.Id);
            if (member is null) _members.Add(PersonalProjectMember.Invite(Id, user.Id));
            else if (member.IsActive || member.IsPending)
                return ServiceResult.Conflict("Người này đã tham gia hoặc đã được mời.");
            else member.Reinvite();

            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult RespondInvitation(Guid userId, bool accept)
        {
            var member = Find(userId);
            if (member is not { IsPending: true, IsRequest: false } || IsClosed) return ServiceResult.Forbidden(Denied);
            if (accept) member.Join();
            else member.Leave();
            SyncChat();
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>Owner xóa thành viên hoặc thành viên tự rời.</summary>
        public ServiceResult Remove(Guid actorUserId, Guid userId)
        {
            if (actorUserId != OwnerUserId && actorUserId != userId) return ServiceResult.Forbidden(Denied);
            if (userId == OwnerUserId) return ServiceResult.Conflict("Không thể xóa Owner.");
            var member = Find(userId);
            if (member is null || !(member.IsActive || member.IsPending)) return ServiceResult.NotFound();
            member.Leave();
            SyncChat();
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>Tạo hội thoại khi có từ 2 người; sau đó giữ lịch sử.</summary>
        private void SyncChat()
        {
            var users = _members.Where(m => m.IsActive).Select(m => m.UserId).ToList();
            if (Chat is null && users.Count < 2) return;
            Chat ??= Chat.Create(ChatKind.Project, Id, $"Dự án - {Project.Title}");
            Chat.SyncMembers(users);
        }
        #endregion

        #region công việc
        /// <summary>Người dùng xin tham gia dự án đang công khai.</summary>
        public ServiceResult RequestJoin(User user, ProjectPublication publication, DateTime nowUtc)
        {
            if (user is not { Status: EntityStatus.Active } || IsClosed || publication?.ProjectId != ProjectId ||
                !publication.CanView(false, nowUtc))
                return ServiceResult.Failure("Dự án không nhận yêu cầu tham gia.");
            var member = Find(user.Id);
            if (member is null) _members.Add(member = PersonalProjectMember.Invite(Id, user.Id));
            else if (member.IsActive || member.IsPending)
                return ServiceResult.Conflict("Bạn đã tham gia hoặc đang chờ phản hồi.");
            else member.Reinvite();
            member.MarkAsRequest();
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult RespondJoinRequest(Guid actorUserId, Guid userId, bool accept)
        {
            var member = Find(userId);
            if (actorUserId != OwnerUserId || member is not { IsPending: true, IsRequest: true } || IsClosed)
                return ServiceResult.Forbidden(Denied);
            if (accept) member.Join();
            else member.Leave();
            SyncChat();
            MarkUpdated();
            return ServiceResult.Success();
        }

        
public ServiceResult ChangeStatus(Guid userId, ProjectStatus status) =>
            userId == OwnerUserId ? From(Project.ChangeStatus(status)) : ServiceResult.Forbidden(Denied);

        public ServiceResult AddMilestone(Guid userId, string title, DateTimeOffset? dueAtUtc) =>
            userId == OwnerUserId ? From(Project.AddMilestone(title, dueAtUtc)) : ServiceResult.Forbidden(Denied);

        public ServiceResult AddRequirement(Guid userId, Guid milestoneId, string title, int weight,
            Skill? technology = null)
        {
            if (userId != OwnerUserId) return ServiceResult.Forbidden(Denied);
            var milestone = Project.Milestones.FirstOrDefault(m => m.Id == milestoneId);
            if (milestone is null || IsClosed) return ServiceResult.Failure("Không thể thêm yêu cầu.");
            return From(milestone.AddRequirement(title, weight, technology));
        }

        public ServiceResult Assign(Guid userId, Guid requirementId, Guid assigneeUserId)
        {
            if (userId != OwnerUserId) return ServiceResult.Forbidden(Denied);
            var requirement = FindRequirement(requirementId);
            var assignee = Active(assigneeUserId);
            return requirement is null || assignee is null || IsClosed
                ? ServiceResult.Failure("Yêu cầu hoặc người được giao không hợp lệ.")
                : requirement.Assign(assignee.Id);
        }

        /// <summary>Người được giao hoặc Owner đánh dấu hoàn thành.</summary>
        public ServiceResult CompleteRequirement(Guid userId, Guid requirementId)
        {
            var actor = Active(userId);
            if (actor is null) return ServiceResult.Forbidden(Denied);
            var requirement = FindRequirement(requirementId);
            if (requirement?.AssigneeMemberId is not { } assigneeId || IsClosed)
                return ServiceResult.Failure("Yêu cầu chưa được giao hoặc dự án đã kết thúc.");
            if (actor.Id != assigneeId && userId != OwnerUserId) return ServiceResult.Forbidden(Denied);
            return requirement.Complete();
        }

        private ProjectMilestoneRequirement? FindRequirement(Guid id) =>
            Project.Milestones.SelectMany(m => m.Requirements).FirstOrDefault(r => r.Id == id);

        private static ServiceResult From<T>(ServiceResult<T> result) =>
            result.IsSuccess ? ServiceResult.Success() : ServiceResult.Failure(result.Message);
        #endregion
    }
    #endregion

    #region personal project member
    public class PersonalProjectMember : EntityBase
    {
        public Guid PersonalProjectId { get; private set; }
        public Guid UserId { get; private set; }
        public DateTime? JoinedAtUtc { get; private set; }
        public DateTime? LeftAtUtc { get; private set; }
        public bool IsActive => JoinedAtUtc is not null && LeftAtUtc is null;
        public bool IsPending => JoinedAtUtc is null && LeftAtUtc is null;

        private PersonalProjectMember() { }

        internal static PersonalProjectMember Invite(Guid projectId, Guid userId) =>
            new() { PersonalProjectId = projectId, UserId = userId };

        internal void Join() { JoinedAtUtc = DateTime.UtcNow; MarkUpdated(); }
        internal void Leave() { LeftAtUtc = DateTime.UtcNow; MarkUpdated(); }
        internal void Reinvite() { JoinedAtUtc = null; LeftAtUtc = null; IsRequest = false; MarkUpdated(); }

        /// <summary>true: người dùng tự xin tham gia, chờ chủ dự án duyệt.</summary>
        public bool IsRequest { get; private set; }
        internal void MarkAsRequest() { IsRequest = true; MarkUpdated(); }
    }
    #endregion
}
