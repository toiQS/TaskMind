using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.ExperienceGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    private static readonly HashSet<string> SensitiveFields = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(Security.PasswordHash),
        nameof(Security.RefreshTokenHash),
        nameof(Security.EmailVerificationTokenHash),
        nameof(Security.PasswordResetTokenHash),
        nameof(Profile.CitizenId)
    };

    private readonly ICurrentSessionProvider _sessionProvider;
    private readonly IDataProtector _citizenIdProtector;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ICurrentSessionProvider sessionProvider,
        IDataProtectionProvider dataProtectionProvider) : base(options)
    {
        _sessionProvider = sessionProvider;
        _citizenIdProtector = dataProtectionProvider.CreateProtector("TaskMind.Profile.CitizenId.v1");
    }

    public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();

    // Tài khoản và kỹ năng
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserSkill> UserSkills => Set<UserSkill>();
    public DbSet<UserBranchSkill> UserBranchSkills => Set<UserBranchSkill>();
    public DbSet<SkillCatalog> SkillCatalogs => Set<SkillCatalog>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<SkillLevelUpRequest> SkillLevelUpRequests => Set<SkillLevelUpRequest>();
    public DbSet<SkillReflectionRequest> SkillReflectionRequests => Set<SkillReflectionRequest>();
    public DbSet<Skill.RelatedSkill> RelatedSkills => Set<Skill.RelatedSkill>();
    public DbSet<WorkExperience> WorkExperiences => Set<WorkExperience>();
    public DbSet<PersonalExperience> PersonalExperiences => Set<PersonalExperience>();
    public DbSet<ProjectExperience> ProjectExperiences => Set<ProjectExperience>();

    // Đề thi
    public DbSet<TestPaper> TestPapers => Set<TestPaper>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> AnswerOptions => Set<AnswerOption>();
    public DbSet<TestAttempt> TestAttempts => Set<TestAttempt>();
    public DbSet<AttemptAnswer> AttemptAnswers => Set<AttemptAnswer>();

    // Công ty
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyFinancialEntry> CompanyFinancialEntries => Set<CompanyFinancialEntry>();
    public DbSet<CompanyServiceAgreement> CompanyServiceAgreements => Set<CompanyServiceAgreement>();
    public DbSet<CompanyAppointment> CompanyAppointments => Set<CompanyAppointment>();
    public DbSet<CompanyMember> CompanyMembers => Set<CompanyMember>();
    public DbSet<CompanyDepartment> CompanyDepartments => Set<CompanyDepartment>();
    public DbSet<CompanyDepartmentMember> CompanyDepartmentMembers => Set<CompanyDepartmentMember>();
    public DbSet<OwnershipTransfer> OwnershipTransfers => Set<OwnershipTransfer>();
    public DbSet<CompanyProject> CompanyProjects => Set<CompanyProject>();
    public DbSet<CompanyProjectMember> CompanyProjectMembers => Set<CompanyProjectMember>();
    public DbSet<MilestoneAcceptance> MilestoneAcceptances => Set<MilestoneAcceptance>();

    // Đào tạo nội bộ
    public DbSet<CompanyTrainingCourse> CompanyTrainingCourses => Set<CompanyTrainingCourse>();
    public DbSet<CompanyTrainingProgram> CompanyTrainingPrograms => Set<CompanyTrainingProgram>();
    public DbSet<CompanyTrainingProgramTask> CompanyTrainingProgramTasks => Set<CompanyTrainingProgramTask>();
    public DbSet<CompanyCourseLesson> CompanyCourseLessons => Set<CompanyCourseLesson>();
    public DbSet<CompanyCourseTest> CompanyCourseTests => Set<CompanyCourseTest>();
    public DbSet<CompanyEnrollment> CompanyEnrollments => Set<CompanyEnrollment>();
    public DbSet<CompanyLessonCompletion> CompanyLessonCompletions => Set<CompanyLessonCompletion>();

    // Tuyển dụng
    public DbSet<JobPosting> JobPostings => Set<JobPosting>();
    public DbSet<JobSkillRequirement> JobSkillRequirements => Set<JobSkillRequirement>();
    public DbSet<InterviewCriterion> InterviewCriteria => Set<InterviewCriterion>();
    public DbSet<JobPostingReport> JobPostingReports => Set<JobPostingReport>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<Interview> Interviews => Set<Interview>();
    public DbSet<InterviewSlot> InterviewSlots => Set<InterviewSlot>();
    public DbSet<CriterionScore> CriterionScores => Set<CriterionScore>();

    // Dự án và mã nguồn
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMilestone> ProjectMilestones => Set<ProjectMilestone>();
    public DbSet<ProjectMilestoneRequirement> ProjectMilestoneRequirements => Set<ProjectMilestoneRequirement>();
    public DbSet<PersonalProject> PersonalProjects => Set<PersonalProject>();
    public DbSet<PersonalProjectMember> PersonalProjectMembers => Set<PersonalProjectMember>();
    public DbSet<ProjectRepository> ProjectRepositories => Set<ProjectRepository>();
    public DbSet<ProjectEnvironment> ProjectEnvironments => Set<ProjectEnvironment>();
    public DbSet<ProjectRevision> ProjectRevisions => Set<ProjectRevision>();
    public DbSet<RevisionReview> RevisionReviews => Set<RevisionReview>();
    public DbSet<RevisionPromotion> RevisionPromotions => Set<RevisionPromotion>();
    public DbSet<LocalProjectWorkspace> LocalProjectWorkspaces => Set<LocalProjectWorkspace>();
    public DbSet<WorkspaceSyncLog> WorkspaceSyncLogs => Set<WorkspaceSyncLog>();
    public DbSet<ProjectLicense> ProjectLicenses => Set<ProjectLicense>();

    public DbSet<ProjectPublication> ProjectPublications => Set<ProjectPublication>();

    public DbSet<ProjectReport> ProjectReports => Set<ProjectReport>();

    public DbSet<ProjectStaffRequest> ProjectStaffRequests => Set<ProjectStaffRequest>();

    public DbSet<ProjectStaffOffer> ProjectStaffOffers => Set<ProjectStaffOffer>();

    // Hợp đồng, đối tác, phí
    public DbSet<Contract> Contracts => Set<Contract>();
    public DbSet<LaborContract> LaborContracts => Set<LaborContract>();
    public DbSet<EconomicContract> EconomicContracts => Set<EconomicContract>();
    public DbSet<ExchangeItem> ExchangeItems => Set<ExchangeItem>();
    public DbSet<CooperationContract> CooperationContracts => Set<CooperationContract>();
    public DbSet<PlatformContract> PlatformContracts => Set<PlatformContract>();
    public DbSet<PartnershipContract> PartnershipContracts => Set<PartnershipContract>();
    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();
    public DbSet<PlatformFee> PlatformFees => Set<PlatformFee>();
    public DbSet<SupportRequest> SupportRequests => Set<SupportRequest>();
    public DbSet<Secondment> Secondments => Set<Secondment>();
    public DbSet<StudentNomination> StudentNominations => Set<StudentNomination>();

    // Nhà trường
    public DbSet<School> Schools => Set<School>();
    public DbSet<SchoolMember> SchoolMembers => Set<SchoolMember>();
    public DbSet<SchoolDepartment> SchoolDepartments => Set<SchoolDepartment>();
    public DbSet<DepartmentMember> DepartmentMembers => Set<DepartmentMember>();
    public DbSet<ClassManagement> ClassManagements => Set<ClassManagement>();
    public DbSet<ClassManagementMember> ClassManagementMembers => Set<ClassManagementMember>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<SubjectPrerequisite> SubjectPrerequisites => Set<SubjectPrerequisite>();
    public DbSet<ClassRoom> ClassRooms => Set<ClassRoom>();
    public DbSet<ClassRoomMember> ClassRoomMembers => Set<ClassRoomMember>();
    public DbSet<StorageExam> StorageExams => Set<StorageExam>();
    public DbSet<StorageSubmit> StorageSubmits => Set<StorageSubmit>();
    public DbSet<SchoolProject> SchoolProjects => Set<SchoolProject>();
    public DbSet<AcademicTranscript> AcademicTranscripts => Set<AcademicTranscript>();
    public DbSet<SubTable> SubTables => Set<SubTable>();
    public DbSet<TableRow> TableRows => Set<TableRow>();

    // Hội thoại
    public DbSet<Chat> Chats => Set<Chat>();
    public DbSet<ChatMember> ChatMembers => Set<ChatMember>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<AdminChatAccessRequest> AdminChatAccessRequests => Set<AdminChatAccessRequest>();
    public DbSet<AccountAccessAppeal> AccountAccessAppeals => Set<AccountAccessAppeal>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<PartnerChatRequest> PartnerChatRequests => Set<PartnerChatRequest>();

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        Database.BeginTransactionAsync(cancellationToken);

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Npgsql chỉ nhận DateTime UTC và DateTimeOffset có offset 0 cho cột timestamptz.
        builder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        builder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();
        builder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        var citizenIdConverter = new ValueConverter<string, string>(
            value => _citizenIdProtector.Protect(value),
            value => _citizenIdProtector.Unprotect(value));
        foreach (var profile in modelBuilder.Model.GetEntityTypes()
                     .Where(type => type.ClrType == typeof(Profile)))
        {
            profile.FindProperty(nameof(Profile.CitizenId))!.SetValueConverter(citizenIdConverter);
        }

        // Domain tự sinh Id. Nếu để EF coi là khóa do DB sinh, entity con mới thêm vào
        // một aggregate đang được theo dõi sẽ bị hiểu là Modified và lưu thất bại.
        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(type => type.BaseType is null && typeof(EntityBase).IsAssignableFrom(type.ClrType))
            .Select(type => type.ClrType)
            .ToList();
        foreach (var clrType in entityTypes)
        {
            modelBuilder.Entity(clrType).Property(nameof(EntityBase.Id)).ValueGeneratedNever();
            modelBuilder.Entity(clrType).Property(nameof(EntityBase.Version)).IsConcurrencyToken();
        }
        
        foreach (var type in modelBuilder.Model.GetEntityTypes()
             .Where(t => typeof(EntityBase).IsAssignableFrom(t.ClrType)))
        {
            type.FindProperty(nameof(EntityBase.Id))!.ValueGenerated = ValueGenerated.Never;
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        var trails = AddAuditTrails();
        try
        {
            var written = base.SaveChanges(acceptAllChangesOnSuccess);
            CommitChanges();
            return written - trails.Count;
        }
        catch
        {
            Detach(trails);
            throw;
        }
    }

    // Dữ liệu nghiệp vụ và audit trail được lưu trong cùng một SaveChanges nên cùng một transaction.
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        var trails = AddAuditTrails();
        try
        {
            var written = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            CommitChanges();
            return written - trails.Count;
        }
        catch
        {
            Detach(trails);
            throw;
        }
    }

    private void Detach(List<AuditTrail> trails)
    {
        // Tránh ghi trùng audit nếu người gọi lưu lại.
        foreach (var trail in trails)
            Entry(trail).State = EntityState.Detached;
    }

    private readonly List<EntityChange> _staged = new();
    private readonly List<EntityChange> _saved = new();

    public IReadOnlyCollection<EntityChange> DrainChanges()
    {
        var changes = _saved.Distinct().ToList();
        _saved.Clear();
        return changes;
    }

    private void StageChanges()
    {
        _staged.Clear();
        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            var change = ToChange(entry.Entity, entry.State);
            if (change is not null) _staged.Add(change);
        }
    }

    private void CommitChanges()
    {
        _saved.AddRange(_staged);
        _staged.Clear();
    }

    // Bản ghi con báo về gốc, Version để null vì không phải Version của gốc.
    private static EntityChange? ToChange(EntityBase entity, EntityState state)
    {
        var modified = state == EntityState.Modified;
        if (!modified && state != EntityState.Added) return null;

        return entity switch
        {
            Message m when !modified => new("Chat", m.ChatId, null),
            Contract c when modified => new("Contract", c.Id, c.Version),
            ExchangeItem i => new("Contract", i.ContractId, null),
            JobPosting j when modified => new("JobPosting", j.Id, j.Version),
            TestPaper t when modified => new("TestPaper", t.Id, t.Version),
            Question q => new("TestPaper", q.TestPaperId, null),
            Project p when modified => new("Project", p.Id, p.Version),
            ProjectMilestone m => new("Project", m.ProjectId, null),
            ProjectMilestoneRequirement { Milestone: { } m } => new("Project", m.ProjectId, null),
            _ => null
        };
    }

    private void BumpVersions()
    {
        foreach (var entry in ChangeTracker.Entries<EntityBase>().ToList())
        {
            if (entry.State != EntityState.Modified &&
                !(entry.State == EntityState.Unchanged && OwnedDataChanged(entry)))
                continue;

            var version = entry.Property(x => x.Version);
            version.CurrentValue = version.OriginalValue + 1;
        }
    }

    // Profile, Address đổi thì chủ sở hữu cũng đổi phiên bản.
    // Bỏ qua Security để đăng nhập/làm mới token không gây xung đột giả.
    private static bool OwnedDataChanged(EntityEntry entry) =>
        entry.References.Any(reference => reference.TargetEntry is { } target &&
            target.Metadata.IsOwned() && target.Metadata.ClrType != typeof(Security) &&
            (target.State is EntityState.Added or EntityState.Modified || OwnedDataChanged(target)));

    private List<AuditTrail> AddAuditTrails()
    {
        ChangeTracker.DetectChanges();
        BumpVersions();
        StageChanges();
        var userId = _sessionProvider.GetUserId();
        var now = DateTimeOffset.UtcNow;
        var trails = new List<AuditTrail>();

        foreach (EntityEntry entry in ChangeTracker.Entries().ToList())
        {
            if (entry.Entity is AuditTrail ||
                entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            var trail = new AuditTrail
            {
                UserId = userId,
                EntityName = entry.Metadata.ClrType.Name,
                DateUtc = now,
                TrailType = entry.State switch
                {
                    EntityState.Added => TrailType.Create,
                    EntityState.Deleted => TrailType.Delete,
                    _ => TrailType.Update
                },
                PrimaryKey = string.Join(",", entry.Properties
                    .Where(property => property.Metadata.IsPrimaryKey())
                    .Select(property => property.CurrentValue?.ToString()))
            };

            foreach (PropertyEntry property in entry.Properties)
            {
                var name = property.Metadata.Name;
                if (property.Metadata.IsPrimaryKey() || SensitiveFields.Contains(name))
                    continue;

                switch (entry.State)
                {
                    case EntityState.Added:
                        trail.NewValues[name] = property.CurrentValue;
                        break;
                    case EntityState.Deleted:
                        trail.OldValues[name] = property.OriginalValue;
                        break;
                    case EntityState.Modified when property.IsModified &&
                                                   !Equals(property.OriginalValue, property.CurrentValue):
                        trail.ChangedColumns.Add(name);
                        trail.OldValues[name] = property.OriginalValue;
                        trail.NewValues[name] = property.CurrentValue;
                        break;
                }
            }

            // Chỉ đổi trường nhạy cảm (hoặc không đổi gì) thì không ghi.
            if (trail.TrailType != TrailType.Update || trail.ChangedColumns.Count > 0)
                trails.Add(trail);
        }

        AuditTrails.AddRange(trails);
        return trails;
    }

    private sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter() : base(
            value => value.Kind == DateTimeKind.Local
                ? value.ToUniversalTime()
                : DateTime.SpecifyKind(value, DateTimeKind.Utc),
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
        {
        }
    }

    private sealed class UtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
    {
        public UtcDateTimeOffsetConverter() : base(
            value => value.ToUniversalTime(),
            value => value)
        {
        }
    }
}
