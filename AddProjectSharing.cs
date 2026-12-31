// Chạy tại thư mục chứa file .slnx:  dotnet run AddProjectSharing.cs
// Thêm công khai dự án, yêu cầu nhân sự, xin tham gia dự án cá nhân. Có đoạn không khớp thì không ghi file nào.
#:property PublishAot=false
using System.Text;
using System.Text.RegularExpressions;

const string Domain = "TaskMind.DomainLayers/";
const string Data = "TaskMInd.InfrastructureLayer/Datas/";
var output = new Dictionary<string, string>();
var errors = new List<string>();

string Read(string path) => output.TryGetValue(path, out var t) ? t : File.ReadAllText(path).Replace("\r\n", "\n");

void Edit(string path, string anchor, Func<string, string> replace)
{
    var text = Read(path);
    var regex = new Regex(string.Join(@"\s+",
        anchor.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape)));
    var count = regex.Matches(text).Count;
    if (count != 1) { errors.Add($"{path}: tìm thấy {count} chỗ cho \"{anchor}\""); return; }
    output[path] = regex.Replace(text, m => replace(m.Value));
}

// Chèn trước dấu } đóng namespace
void Append(string path, string code)
{
    var text = Read(path).TrimEnd();
    output[path] = text[..^1].TrimEnd() + "\n\n" + code.Replace("\r\n", "\n").TrimEnd() + "\n}\n";
}

var projectFile = Domain + "Entities/Project.cs";
var personalFile = Domain + "Entities/PersonalProject.cs";
if (Read(projectFile).Contains("class ProjectPublication"))
{
    Console.WriteLine("Đã áp dụng trước đó.");
    return 1;
}

Append(projectFile, """"
    #region project publication - công khai dự án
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

    public class ProjectReport : EntityBase
    {
        public Guid PublicationId { get; private set; }
        public Guid ReporterUserId { get; private set; }
        public ProjectReportReason Reason { get; private set; }
        public string Detail { get; private set; } = string.Empty;
        /// <summary>null là đang chờ xử lý.</summary>
        public bool? IsUpheld { get; private set; }

        private ProjectReport() { }

        internal static ProjectReport Create(Guid publicationId, Guid reporterId, ProjectReportReason reason,
            string detail) =>
            new() { PublicationId = publicationId, ReporterUserId = reporterId, Reason = reason, Detail = detail };

        internal void Resolve(bool upheld) { IsUpheld = upheld; MarkUpdated(); }
    }
    #endregion

    #region project staffing - yêu cầu trao đổi nhân sự
    /// <summary>Hồ sơ ẩn danh mà bên xin người được xem.</summary>
    public sealed record ProjectStaffCandidate(Guid OfferId, Guid CompanyId, SkillLevel Level, ProjectStaffOfferStatus Progress);

    public class ProjectStaffRequest : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid CompanyId { get; private set; }
        public Guid CompanyProjectId { get; private set; }
        public ProjectRole Role { get; private set; }
        public Guid SkillId { get; private set; }
        public SkillLevel MinLevel { get; private set; }
        public int Headcount { get; private set; }
        public DateTime StartsAtUtc { get; private set; }
        public DateTime EndsAtUtc { get; private set; }
        public DateTime ReplyByUtc { get; private set; }
        public ProjectVisibility Visibility { get; private set; }
        public bool IsClosed { get; private set; }

        private readonly List<ProjectStaffOffer> _offers = new();
        public IReadOnlyCollection<ProjectStaffOffer> Offers => _offers.AsReadOnly();

        private ProjectStaffRequest() { }

        private bool IsOpen(DateTime nowUtc) => !IsClosed && nowUtc < ReplyByUtc;

        public static ServiceResult<ProjectStaffRequest> Create(Company company, Guid actorUserId,
            Guid companyProjectId, ProjectRole role, Skill skill, SkillLevel minLevel, int headcount,
            DateTime startsAtUtc, DateTime endsAtUtc, DateTime replyByUtc, ProjectVisibility visibility,
            DateTime nowUtc)
        {
            var project = company?.OwnedOrDevelopedProject(companyProjectId);
            if (project is null || !company!.CanManageProjects(actorUserId))
                return ServiceResult<ProjectStaffRequest>.Forbidden(Denied);
            if (project.IsTraining || role is ProjectRole.None or ProjectRole.Owner || !Enum.IsDefined(role) ||
                skill is not { IsApproved: true, Status: EntityStatus.Active } || !Enum.IsDefined(minLevel) ||
                headcount < 1 || replyByUtc <= nowUtc || endsAtUtc <= startsAtUtc || endsAtUtc <= replyByUtc ||
                visibility is not (ProjectVisibility.Partners or ProjectVisibility.Public))
                return ServiceResult<ProjectStaffRequest>.Failure("Thông tin yêu cầu nhân sự không hợp lệ.");

            return ServiceResult<ProjectStaffRequest>.Success(new ProjectStaffRequest
            {
                CompanyId = company.Id, CompanyProjectId = companyProjectId, Role = role, SkillId = skill.Id,
                MinLevel = minLevel, Headcount = headcount, StartsAtUtc = startsAtUtc, EndsAtUtc = endsAtUtc,
                ReplyByUtc = replyByUtc, Visibility = visibility
            });
        }

        public bool CanView(bool isPartner, DateTime nowUtc) =>
            IsOpen(nowUtc) && (Visibility == ProjectVisibility.Public || isPartner);

        /// <summary>HR bên cho mượn đề cử; nhân viên phải đồng ý thì bên xin người mới thấy.</summary>
        public ServiceResult<ProjectStaffOffer> Offer(Company provider, Guid actorUserId, User employee,
            bool isPartner, DateTime nowUtc)
        {
            if (provider is null || provider.Id == CompanyId || !provider.CanManageHr(actorUserId) ||
                !CanView(isPartner, nowUtc))
                return ServiceResult<ProjectStaffOffer>.Forbidden(Denied);
            var skill = employee?.Skills.FirstOrDefault(s => s.SkillId == SkillId);
            if (skill is null || !provider.IsWorkingMember(employee!.Id) || skill.Level.GetRank() < MinLevel.GetRank())
                return ServiceResult<ProjectStaffOffer>.Failure("Nhân viên không đáp ứng yêu cầu.");
            if (_offers.Any(o => o.UserId == employee.Id))
                return ServiceResult<ProjectStaffOffer>.Conflict("Nhân viên đã được đề cử.");

            var offer = ProjectStaffOffer.Create(Id, provider.Id, employee.Id, skill.Level);
            _offers.Add(offer);
            MarkUpdated();
            return ServiceResult<ProjectStaffOffer>.Success(offer);
        }

        public ServiceResult RespondAsEmployee(Guid userId, bool agree)
        {
            var offer = _offers.FirstOrDefault(o => o.UserId == userId);
            if (offer is null || IsClosed) return ServiceResult.Forbidden(Denied);
            return offer.Move(ProjectStaffOfferStatus.AwaitingEmployee,
                agree ? ProjectStaffOfferStatus.Submitted : ProjectStaffOfferStatus.Declined);
        }

        public IReadOnlyList<ProjectStaffCandidate> Candidates(Company company, Guid actorUserId) =>
            company?.Id == CompanyId && company.CanManageProjects(actorUserId)
                ? _offers.Where(o => o.Progress is ProjectStaffOfferStatus.Submitted or ProjectStaffOfferStatus.Accepted)
                    .Select(o => new ProjectStaffCandidate(o.Id, o.CompanyId, o.Level, o.Progress)).ToList()
                : Array.Empty<ProjectStaffCandidate>();

        public ServiceResult Decide(Company company, Guid actorUserId, Guid offerId, bool accept)
        {
            var offer = _offers.FirstOrDefault(o => o.Id == offerId);
            if (company?.Id != CompanyId || !company.CanManageProjects(actorUserId) || offer is null || IsClosed)
                return ServiceResult.Forbidden(Denied);
            if (accept && _offers.Count(o => o.Progress == ProjectStaffOfferStatus.Accepted) >= Headcount)
                return ServiceResult.Conflict("Đã đủ số người.");
            return offer.Move(ProjectStaffOfferStatus.Submitted,
                accept ? ProjectStaffOfferStatus.Accepted : ProjectStaffOfferStatus.Rejected);
        }

        /// <summary>Sau khi ký hợp đồng kinh tế có khoản nhân lực, chuyển sang quy trình cho mượn.</summary>
        public ServiceResult<Secondment> ProposeSecondment(Guid offerId, EconomicContract contract, Guid itemId,
            Company provider, Guid actorUserId, IEnumerable<Secondment> existing, DateTime nowUtc)
        {
            var offer = _offers.FirstOrDefault(o => o.Id == offerId);
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (offer is not { Progress: ProjectStaffOfferStatus.Accepted } || provider?.Id != offer.CompanyId ||
                item?.ReferenceId != offer.UserId ||
                (contract!.CompanyAId != CompanyId && contract.CompanyBId != CompanyId))
                return ServiceResult<Secondment>.Failure("Đề cử và hợp đồng không khớp.");
            return Secondment.Propose(contract, itemId, provider, actorUserId, EndsAtUtc, existing, nowUtc);
        }

        public ServiceResult Close(Company company, Guid actorUserId)
        {
            if (company?.Id != CompanyId || !company.CanManageProjects(actorUserId))
                return ServiceResult.Forbidden(Denied);
            IsClosed = true;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    public class ProjectStaffOffer : EntityBase
    {
        public Guid RequestId { get; private set; }
        public Guid CompanyId { get; private set; }
        public Guid UserId { get; private set; }
        public SkillLevel Level { get; private set; }
        public ProjectStaffOfferStatus Progress { get; private set; }

        private ProjectStaffOffer() { }

        internal static ProjectStaffOffer Create(Guid requestId, Guid companyId, Guid userId, SkillLevel level) =>
            new() { RequestId = requestId, CompanyId = companyId, UserId = userId, Level = level };

        internal ServiceResult Move(ProjectStaffOfferStatus from, ProjectStaffOfferStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái đề cử không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion
"""");
Append(Domain + "Enums/ProjectEnum.cs", """"
    public enum ProjectVisibility { Private, Partners, Public }

    public enum ProjectReportReason { Confidential, Misleading, Spam, Other }

    public enum ProjectStaffOfferStatus { AwaitingEmployee, Submitted, Accepted, Rejected, Declined }
"""");

// Lời mời và yêu cầu tham gia phải tách nhau, tránh người xin tự chấp nhận
Edit(personalFile, "if (member is not { IsPending: true } || IsClosed)",
    _ => "if (member is not { IsPending: true, IsRequest: false } || IsClosed)");
Edit(personalFile, "public ServiceResult ChangeStatus(Guid userId, ProjectStatus status)", found => """"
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

        

""""  + found);
Edit(personalFile, "internal void Reinvite() { JoinedAtUtc = null; LeftAtUtc = null; MarkUpdated(); }", _ => """"
internal void Reinvite() { JoinedAtUtc = null; LeftAtUtc = null; IsRequest = false; MarkUpdated(); }

        /// <summary>true: người dùng tự xin tham gia, chờ chủ dự án duyệt.</summary>
        public bool IsRequest { get; private set; }
        internal void MarkAsRequest() { IsRequest = true; MarkUpdated(); }
"""");

Edit(Data + "ApplicationDbContext.cs", "public DbSet<ProjectLicense> ProjectLicenses => Set<ProjectLicense>();",
    found => found + """"

    public DbSet<ProjectPublication> ProjectPublications => Set<ProjectPublication>();
    public DbSet<ProjectReport> ProjectReports => Set<ProjectReport>();
    public DbSet<ProjectStaffRequest> ProjectStaffRequests => Set<ProjectStaffRequest>();
    public DbSet<ProjectStaffOffer> ProjectStaffOffers => Set<ProjectStaffOffer>();
"""");
Edit("TaskMind.ApplicationLayers/Commons/IApplicationDbContext.cs", "DbSet<ProjectLicense> ProjectLicenses { get; }",
    found => found + """"

    DbSet<ProjectPublication> ProjectPublications { get; }
    DbSet<ProjectReport> ProjectReports { get; }
    DbSet<ProjectStaffRequest> ProjectStaffRequests { get; }
    DbSet<ProjectStaffOffer> ProjectStaffOffers { get; }
"""");

var config = Data + "ProjectConfigurations.cs";
Edit(config, "IEntityTypeConfiguration<ProjectLicense>,", found => found + """"

    IEntityTypeConfiguration<ProjectPublication>,
    IEntityTypeConfiguration<ProjectReport>,
    IEntityTypeConfiguration<ProjectStaffRequest>,
    IEntityTypeConfiguration<ProjectStaffOffer>,
"""");
Edit(config, "public void Configure(EntityTypeBuilder<Chat> b)", found => """"
public void Configure(EntityTypeBuilder<ProjectPublication> b)
    {
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.Ref<Company>(nameof(ProjectPublication.CompanyId))
            .Ref<User>(nameof(ProjectPublication.PublishedByUserId));
        b.HasMany(x => x.Reports).WithOne().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.ProjectId).IsUnique();
    }

    public void Configure(EntityTypeBuilder<ProjectReport> b) =>
        b.Ref<User>(nameof(ProjectReport.ReporterUserId));

    public void Configure(EntityTypeBuilder<ProjectStaffRequest> b)
    {
        b.Ref<Company>(nameof(ProjectStaffRequest.CompanyId))
            .Ref<CompanyProject>(nameof(ProjectStaffRequest.CompanyProjectId))
            .Ref<Skill>(nameof(ProjectStaffRequest.SkillId));
        b.HasMany(x => x.Offers).WithOne().HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ProjectStaffOffer> b)
    {
        b.Ref<Company>(nameof(ProjectStaffOffer.CompanyId)).Ref<User>(nameof(ProjectStaffOffer.UserId));
        b.HasIndex(x => new { x.RequestId, x.UserId }).IsUnique();
    }

"""" + "\n    " + found);

if (errors.Count > 0)
{
    errors.ForEach(Console.WriteLine);
    Console.WriteLine("Chưa ghi file nào.");
    return 1;
}
foreach (var (path, text) in output) File.WriteAllText(path, text.Replace("\n", "\r\n"), new UTF8Encoding(true));
Console.WriteLine($"Đã sửa {output.Count} file.");
return 0;
