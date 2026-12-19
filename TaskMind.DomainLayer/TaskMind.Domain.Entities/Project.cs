using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;
using TaskMind.DomainLayer.TaskMind.Domain.Events;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities
{
    /// <summary>
    /// Aggregate Root Project, dùng chung cho dự án công ty / cơ sở đào tạo / mã nguồn mở
    /// (theo bảng DDD mục 6). OwningEntityId trỏ tới Company/School tương ứng, null nếu là OpenSource.
    /// </summary>
    [Index(nameof(OwningEntityId), nameof(SourceType), nameof(ProjectStatus))]
    [Index(nameof(IsExchangeProject), nameof(ProjectStatus))]
    public class Project : AuditableAggregateRoot
    {
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public ProjectSourceType SourceType { get; private set; }
        public ProjectStatus ProjectStatus { get; private set; } = ProjectStatus.InProgress;

        /// <summary>Id của Company/School sở hữu dự án; null nếu SourceType = OpenSource.</summary>
        public Guid? OwningEntityId { get; private set; }

        /// <summary>true nếu là dự án trao đổi có tính chất thương mại (mục 4.14), false nếu là dự án nội bộ/OSS.</summary>
        public bool IsExchangeProject { get; private set; }

        private readonly List<ProjectMember> _members = new();
        public IReadOnlyCollection<ProjectMember> Members => _members.AsReadOnly();

        private readonly List<ProjectMilestone> _milestones = new();
        public IReadOnlyCollection<ProjectMilestone> Milestones => _milestones.AsReadOnly();

        private readonly List<ProjectCourse> _courses = new();
        public IReadOnlyCollection<ProjectCourse> Courses => _courses.AsReadOnly();

        private Project() { }

        private Project(string title, string description, ProjectSourceType sourceType, Guid? owningEntityId, bool isExchangeProject)
        {
            Title = title;
            Description = description;
            SourceType = sourceType;
            OwningEntityId = owningEntityId;
            IsExchangeProject = isExchangeProject;
        }

        /// <summary>Khởi tạo dự án; ownerAccountId sẽ tự động được gán vai trò Owner.</summary>
        public static Result<Project> Create(
            string title,
            string description,
            ProjectSourceType sourceType,
            Guid ownerAccountId,
            Guid? owningEntityId = null,
            bool isExchangeProject = false)
        {
            if (string.IsNullOrWhiteSpace(title))
                return Result<Project>.Failure("Tên dự án không được để trống.");
            if (!Enum.IsDefined(sourceType))
                return Result<Project>.Failure("Nguồn dự án không hợp lệ.");
            if (ownerAccountId == Guid.Empty)
                return Result<Project>.Failure("Owner không hợp lệ.");

            if (sourceType != ProjectSourceType.OpenSource && owningEntityId is null)
                return Result<Project>.Failure("Dự án thuộc công ty/cơ sở đào tạo phải có OwningEntityId.");
            if (owningEntityId == Guid.Empty)
                return Result<Project>.Failure("OwningEntityId không hợp lệ.");
            if (sourceType == ProjectSourceType.OpenSource && owningEntityId.HasValue)
                return Result<Project>.Failure("Dự án mã nguồn mở không thuộc công ty hoặc cơ sở đào tạo.");

            if (isExchangeProject && sourceType == ProjectSourceType.OpenSource)
                return Result<Project>.Failure("Dự án mã nguồn mở không phát sinh phí giao dịch.");

            var project = new Project(title.Trim(), description?.Trim() ?? string.Empty, sourceType, owningEntityId, isExchangeProject);

            var ownerResult = ProjectMember.Create(ownerAccountId, ProjectRole.Owner);
            if (!ownerResult.IsSuccess)
                return Result<Project>.Failure(ownerResult.Message);

            project._members.Add(ownerResult.Data!);
            return Result<Project>.Success(project);
        }

        /// <summary>Gán vai trò dự án cho một thành viên (mục 4.7: thiết lập vai trò dự án).</summary>
        public Result AssignMember(Guid accountId, ProjectRole role)
        {
            if (!Enum.IsDefined(role))
                return Result.Failure("Vai trò thành viên dự án không hợp lệ.");
            if (role == ProjectRole.Owner)
                return Result.Failure("Không thể gán lại vai trò Owner.");
            if (ProjectStatus == ProjectStatus.Completed || ProjectStatus == ProjectStatus.Cancelled)
                return Result.Failure("Không thể thêm thành viên vào dự án đã kết thúc.");

            var existing = _members.FirstOrDefault(m => m.AccountId == accountId && m.IsActive);
            if (existing != null)
            {
                if (existing.Role == ProjectRole.Owner)
                    return Result.Failure("Không thể thay đổi vai trò Owner.");
                return existing.ChangeRole(role);
            }

            var result = ProjectMember.Create(accountId, role);
            if (!result.IsSuccess) return Result.Failure(result.Message);

            _members.Add(result.Data!);
            return Result.Success();
        }

        public Result RemoveMember(Guid accountId)
        {
            var member = _members.FirstOrDefault(m => m.AccountId == accountId && m.IsActive);
            if (member == null) return Result.Failure("Không tìm thấy thành viên đang hoạt động trong dự án.");
            if (member.Role == ProjectRole.Owner)
                return Result.Failure("Không thể cho Owner rời dự án.");
            return member.Leave();
        }

        public Result UpdateDetails(string title, string description)
        {
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result.Failure("Không thể cập nhật dự án đã kết thúc.");
            if (string.IsNullOrWhiteSpace(title))
                return Result.Failure("Tên dự án không được để trống.");
            Title = title.Trim();
            Description = description?.Trim() ?? string.Empty;
            return Result.Success();
        }

        public Result ChangeMemberRole(Guid accountId, ProjectRole role)
        {
            if (role == ProjectRole.Owner)
                return Result.Failure("Không thể gán lại vai trò Owner.");
            if (!Enum.IsDefined(role))
                return Result.Failure("Vai trò thành viên dự án không hợp lệ.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result.Failure("Không thể đổi vai trò trong dự án đã kết thúc.");
            var member = _members.FirstOrDefault(item => item.AccountId == accountId && item.IsActive);
            if (member is null) return Result.Failure("Không tìm thấy thành viên đang hoạt động trong dự án.");
            if (member.Role == ProjectRole.Owner)
                return Result.Failure("Không thể thay đổi vai trò Owner.");
            return member.ChangeRole(role);
        }

        public Result<ProjectMilestone> AddMilestone(
            Guid accountId,
            string title,
            DateTimeOffset? dueAtUtc,
            IEnumerable<ProjectMilestoneRequirementInput>? requirements = null)
        {
            if (!CanManageProgress(accountId))
                return Result<ProjectMilestone>.Failure("Chỉ Owner, ProjectManager hoặc TechnicalLeader đang hoạt động được quản lý tiến độ.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result<ProjectMilestone>.Failure("Không thể cập nhật tiến độ dự án đã kết thúc.");
            var requirementInputs = requirements?.ToArray();
            if (requirementInputs?.Any(item =>
                    item.AssigneeAccountId.HasValue && !IsActiveMember(item.AssigneeAccountId.Value)) == true)
                return Result<ProjectMilestone>.Failure("Người được giao phải là thành viên đang hoạt động của dự án.");

            var result = ProjectMilestone.Create(Id, title, dueAtUtc, requirementInputs);
            if (result.IsSuccess)
                _milestones.Add(result.Data!);
            return result;
        }

        public Result UpdateMilestone(
            Guid accountId,
            Guid milestoneId,
            string title,
            DateTimeOffset? dueAtUtc)
        {
            if (!CanManageProgress(accountId))
                return Result.Failure("Chỉ Owner, ProjectManager hoặc TechnicalLeader đang hoạt động được quản lý tiến độ.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result.Failure("Không thể cập nhật tiến độ dự án đã kết thúc.");
            var milestone = _milestones.SingleOrDefault(item => item.Id == milestoneId);
            return milestone is null
                ? Result.Failure("Không tìm thấy giai đoạn dự án.")
                : milestone.UpdateDetails(title, dueAtUtc);
        }

        public Result RemoveMilestone(Guid accountId, Guid milestoneId)
        {
            if (!CanManageProgress(accountId))
                return Result.Failure("Chỉ Owner, ProjectManager hoặc TechnicalLeader đang hoạt động được quản lý tiến độ.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result.Failure("Không thể cập nhật tiến độ dự án đã kết thúc.");
            return _milestones.RemoveAll(item => item.Id == milestoneId) == 0
                ? Result.Failure("Không tìm thấy giai đoạn dự án.")
                : Result.Success();
        }

        public Result<ProjectMilestoneRequirement> AddMilestoneRequirement(
            Guid accountId,
            Guid milestoneId,
            string title,
            int weight,
            Guid? assigneeAccountId = null)
        {
            if (!CanManageProgress(accountId))
                return Result<ProjectMilestoneRequirement>.Failure("Chỉ Owner, ProjectManager hoặc TechnicalLeader đang hoạt động được quản lý tiến độ.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result<ProjectMilestoneRequirement>.Failure("Không thể cập nhật tiến độ dự án đã kết thúc.");
            if (assigneeAccountId.HasValue && !IsActiveMember(assigneeAccountId.Value))
                return Result<ProjectMilestoneRequirement>.Failure("Người được giao phải là thành viên đang hoạt động của dự án.");
            var milestone = _milestones.SingleOrDefault(item => item.Id == milestoneId);
            return milestone is null
                ? Result<ProjectMilestoneRequirement>.Failure("Không tìm thấy giai đoạn dự án.")
                : milestone.AddRequirement(title, weight, assigneeAccountId);
        }

        public Result SetMilestoneRequirementCompletion(
            Guid accountId,
            Guid milestoneId,
            Guid requirementId,
            bool isCompleted)
        {
            if (!IsActiveMember(accountId))
                return Result.Failure("Chỉ thành viên đang hoạt động của dự án được cập nhật yêu cầu.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result.Failure("Không thể cập nhật tiến độ dự án đã kết thúc.");
            var milestone = _milestones.SingleOrDefault(item => item.Id == milestoneId);
            return milestone is null
                ? Result.Failure("Không tìm thấy giai đoạn dự án.")
                : milestone.SetRequirementCompletion(requirementId, isCompleted);
        }

        public Result RemoveMilestoneRequirement(Guid accountId, Guid milestoneId, Guid requirementId)
        {
            if (!CanManageProgress(accountId))
                return Result.Failure("Chỉ Owner, ProjectManager hoặc TechnicalLeader đang hoạt động được quản lý tiến độ.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result.Failure("Không thể cập nhật tiến độ dự án đã kết thúc.");
            var milestone = _milestones.SingleOrDefault(item => item.Id == milestoneId);
            return milestone is null
                ? Result.Failure("Không tìm thấy giai đoạn dự án.")
                : milestone.RemoveRequirement(requirementId);
        }

        public int ProgressPercent
        {
            get
            {
                var totalWeight = _milestones.SelectMany(item => item.Requirements).Sum(item => item.Weight);
                if (totalWeight == 0)
                    return 0;
                var completedWeight = _milestones.SelectMany(item => item.Requirements)
                    .Where(item => item.IsCompleted)
                    .Sum(item => item.Weight);
                return (int)Math.Round(completedWeight * 100d / totalWeight, MidpointRounding.AwayFromZero);
            }
        }

        public Result LinkCourse(Course course)
        {
            if (course is null || course.Id == Guid.Empty)
                return Result.Failure("Khoá học không hợp lệ.");
            if (SourceType != ProjectSourceType.School || OwningEntityId != course.SchoolId)
                return Result.Failure("Dự án và khoá học phải thuộc cùng cơ sở đào tạo.");
            if (ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
                return Result.Failure("Không thể liên kết khoá học với dự án đã kết thúc.");
            if (_courses.Any(item => item.CourseId == course.Id))
                return Result.Failure("Khoá học đã được liên kết với dự án.");

            _courses.Add(ProjectCourse.Create(Id, course.Id));
            return Result.Success();
        }

        public Result UnlinkCourse(Guid courseId)
        {
            if (courseId == Guid.Empty)
                return Result.Failure("Khoá học không hợp lệ.");
            if (_courses.RemoveAll(item => item.CourseId == courseId) == 0)
                return Result.Failure("Không tìm thấy khoá học được liên kết với dự án.");
            return Result.Success();
        }

        public Result Pause()
        {
            if (ProjectStatus != ProjectStatus.InProgress) return Result.Failure("Chỉ có thể tạm dừng dự án đang thực hiện.");
            ProjectStatus = ProjectStatus.Paused;
            return Result.Success();
        }

        public Result Resume()
        {
            if (ProjectStatus != ProjectStatus.Paused) return Result.Failure("Chỉ có thể tiếp tục dự án đang tạm dừng.");
            ProjectStatus = ProjectStatus.InProgress;
            return Result.Success();
        }

        public Result Cancel()
        {
            if (ProjectStatus == ProjectStatus.Completed) return Result.Failure("Dự án đã hoàn thành, không thể huỷ.");
            if (ProjectStatus == ProjectStatus.Cancelled) return Result.Failure("Dự án đã bị huỷ trước đó.");
            ProjectStatus = ProjectStatus.Cancelled;
            return Result.Success();
        }

        /// <summary>
        /// Hoàn thành dự án và phát sinh ProjectCompletedEvent để cập nhật SkillProfile
        /// của thành viên và tạo Invoice nếu là dự án trao đổi (liên kết mục 6 - DDD note).
        /// </summary>
        public Result Complete()
        {
            if (ProjectStatus != ProjectStatus.InProgress && ProjectStatus != ProjectStatus.Paused)
                return Result.Failure("Chỉ có thể hoàn thành dự án đang thực hiện hoặc tạm dừng.");

            ProjectStatus = ProjectStatus.Completed;

            AddDomainEvent(new ProjectCompletedEvent
            {
                ProjectId = Id,
                MemberAccountIds = _members.Where(m => m.IsActive).Select(m => m.AccountId).ToArray(),
                IsExchangeProject = IsExchangeProject
            });

            return Result.Success();
        }

        private bool CanManageProgress(Guid accountId) =>
            _members.Any(member =>
                member.AccountId == accountId &&
                member.IsActive &&
                member.Role is ProjectRole.Owner or ProjectRole.ProjectManager or ProjectRole.TechnicalLeader);

        private bool IsActiveMember(Guid accountId) =>
            accountId != Guid.Empty && _members.Any(member => member.AccountId == accountId && member.IsActive);
    }

    [Microsoft.EntityFrameworkCore.PrimaryKey(nameof(ProjectId), nameof(CourseId))]
    public sealed class ProjectCourse
    {
        public Guid ProjectId { get; private set; }
        [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;
        public Guid CourseId { get; private set; }
        [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(CourseId))]
        public Course Course { get; private set; } = null!;

        private ProjectCourse() { }

        private ProjectCourse(Guid projectId, Guid courseId)
        {
            ProjectId = projectId;
            CourseId = courseId;
        }

        internal static ProjectCourse Create(Guid projectId, Guid courseId) =>
            new(projectId, courseId);
    }
}
