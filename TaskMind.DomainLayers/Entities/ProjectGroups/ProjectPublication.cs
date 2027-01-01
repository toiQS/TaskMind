using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    /// <summary>Tin công khai dự án. Chỉ lộ mô tả, kỹ năng và tiến độ; không lộ mã nguồn, giá trị hay nhân sự.</summary>
    public class ProjectPublication : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";
        public static readonly TimeSpan MaxLifetime = TimeSpan.FromDays(90);

        public Guid ProjectId { get; private set; }
        [ForeignKey(nameof(ProjectId))]
        public Project Project { get; private set; } = null!;
        /// <summary>null là dự án cá nhân hoặc dự án môn học.</summary>
        public Guid? CompanyId { get; private set; }
        public Guid PublishedByUserId { get; private set; }
        public ProjectVisibility Visibility { get; private set; }
        public string Summary { get; private set; } = string.Empty;
        public List<Guid> SkillIds { get; private set; } = new();
        public DateTime ExpiresAtUtc { get; private set; }
        /// <summary>Chủ sản phẩm cần đồng ý khi dự án làm thuê.</summary>
        public Guid? ProductOwnerCompanyId { get; private set; }
        public bool IsProductOwnerApproved { get; private set; }
        /// <summary>Bị quản trị viên gỡ do báo cáo đúng.</summary>
        public bool IsTakenDown { get; private set; }

        private readonly List<ProjectReport> _reports = new();
        public IReadOnlyCollection<ProjectReport> Reports => _reports.AsReadOnly();

        /// <summary>Cần load Milestones và Requirements.</summary>
        [NotMapped]
        public int ProgressPercent
        {
            get
            {
                var total = Project.Milestones.Sum(m => m.TotalWeight);
                return total == 0 ? 0 : Project.Milestones.Sum(m => m.CompletedWeight) * 100 / total;
            }
        }

        private ProjectPublication() { }

        public static ServiceResult<ProjectPublication> ForCompany(Company company, Guid actorUserId,
            Guid companyProjectId, ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            var project = company?.OwnedOrDevelopedProject(companyProjectId);
            if (project is null || !company!.HasRole(actorUserId, CompanyType.Owner))
                return ServiceResult<ProjectPublication>.Forbidden(Denied);
            if (project.IsTraining)
                return ServiceResult<ProjectPublication>.Failure("Dự án training không được công khai.");
            return Create(project.Project, company.Id, project.ProductOwnerCompanyId, actorUserId,
                visibility, summary, skillIds, expiresAtUtc, nowUtc);
        }

        public static ServiceResult<ProjectPublication> ForPersonal(PersonalProject personal, Guid actorUserId,
            ProjectVisibility visibility, string summary, IReadOnlyCollection<Guid> skillIds,
            DateTime expiresAtUtc, DateTime nowUtc) =>
            personal is null || personal.OwnerUserId != actorUserId
                ? ServiceResult<ProjectPublication>.Forbidden(Denied)
                : Create(personal.Project, null, null, actorUserId, visibility, summary, skillIds, expiresAtUtc, nowUtc);

        /// <summary>Chỉ chính sinh viên được công khai dự án môn học của mình.</summary>
        public static ServiceResult<ProjectPublication> ForSchool(ClassRoom room, SchoolProject schoolProject,
            Guid studentUserId, ProjectVisibility visibility, string summary, IReadOnlyCollection<Guid> skillIds,
            DateTime expiresAtUtc, DateTime nowUtc)
        {
            var isOwner = room is not null && schoolProject is not null && schoolProject.ClassRoomId == room.Id &&
                room.Students.Any(s => s.ClassManagementMemberId == schoolProject.ClassManagementMemberId &&
                    s.ClassManagementMember.SchoolMember.UserId == studentUserId);
            return isOwner
                ? Create(schoolProject!.Project, null, null, studentUserId, visibility, summary, skillIds,
                    expiresAtUtc, nowUtc)
                : ServiceResult<ProjectPublication>.Forbidden(Denied);
        }

        private static ServiceResult<ProjectPublication> Create(Project project, Guid? companyId,
            Guid? productOwnerCompanyId, Guid userId, ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            var publication = new ProjectPublication
            {
                Project = project, ProjectId = project.Id, CompanyId = companyId,
                ProductOwnerCompanyId = productOwnerCompanyId, PublishedByUserId = userId
            };
            var result = publication.Apply(visibility, summary, skillIds, expiresAtUtc, nowUtc);
            return result.IsSuccess
                ? ServiceResult<ProjectPublication>.Success(publication)
                : ServiceResult<ProjectPublication>.Failure(result.Message);
        }

        /// <summary>Sửa hoặc gia hạn. Đặt Private để ẩn tin.</summary>
        public ServiceResult Update(Guid actorUserId, ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            if (actorUserId != PublishedByUserId || IsTakenDown) return ServiceResult.Forbidden(Denied);
            var result = Apply(visibility, summary, skillIds, expiresAtUtc, nowUtc);
            // Đổi nội dung thì chủ sản phẩm phải đồng ý lại
            if (result.IsSuccess) IsProductOwnerApproved = false;
            return result;
        }

        internal void TransferToCompany(Guid companyId, Guid publisherUserId, Guid? productOwnerCompanyId)
        {
            CompanyId = companyId;
            PublishedByUserId = publisherUserId;
            ProductOwnerCompanyId = productOwnerCompanyId;
            Visibility = ProjectVisibility.Private;
            IsProductOwnerApproved = false;
            MarkUpdated();
        }

        private ServiceResult Apply(ProjectVisibility visibility, string summary,
            IReadOnlyCollection<Guid> skillIds, DateTime expiresAtUtc, DateTime nowUtc)
        {
            if (!Enum.IsDefined(visibility) || string.IsNullOrWhiteSpace(summary))
                return ServiceResult.Failure("Cần chọn mức công khai và nhập mô tả.");
            if (expiresAtUtc <= nowUtc || expiresAtUtc > nowUtc + MaxLifetime)
                return ServiceResult.Failure("Hạn hiển thị phải trong vòng 90 ngày.");
            Visibility = visibility;
            Summary = summary.Trim();
            SkillIds = skillIds?.Distinct().ToList() ?? new();
            ExpiresAtUtc = expiresAtUtc;
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult ApproveAsProductOwner(Company client, Guid userId)
        {
            if (client is null || client.Id != ProductOwnerCompanyId || !client.HasRole(userId, CompanyType.Owner))
                return ServiceResult.Forbidden(Denied);
            IsProductOwnerApproved = true;
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <param name="isPartner">Người xem thuộc bên đang có hợp đồng hiệu lực với bên đăng.</param>
        public bool CanView(bool isPartner, DateTime nowUtc) =>
            !IsTakenDown && nowUtc < ExpiresAtUtc &&
            (ProductOwnerCompanyId is null || IsProductOwnerApproved) &&
            (Visibility == ProjectVisibility.Public || (Visibility == ProjectVisibility.Partners && isPartner));

        public ServiceResult Report(User reporter, ProjectReportReason reason, string detail)
        {
            if (reporter is not { Status: EntityStatus.Active }) return ServiceResult.Forbidden(Denied);
            if (!Enum.IsDefined(reason) || string.IsNullOrWhiteSpace(detail))
                return ServiceResult.Failure("Cần chọn lý do và mô tả cụ thể.");
            if (_reports.Any(r => r.ReporterUserId == reporter.Id && r.IsUpheld is null))
                return ServiceResult.Conflict("Bạn đã có báo cáo đang chờ xử lý.");
            _reports.Add(ProjectReport.Create(Id, reporter.Id, reason, detail.Trim()));
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult ResolveReport(Admin admin, Guid reportId, bool upheld)
        {
            if (admin is not { Status: EntityStatus.Active }) return ServiceResult.Forbidden(Denied);
            var report = _reports.FirstOrDefault(r => r.Id == reportId);
            if (report is null || report.IsUpheld is not null)
                return ServiceResult.Conflict("Báo cáo không tồn tại hoặc đã xử lý.");
            report.Resolve(upheld);
            if (upheld) IsTakenDown = true;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
