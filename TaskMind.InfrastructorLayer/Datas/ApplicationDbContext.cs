using MediatR;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Logging;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Events;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.InfrastructorLayer.Datas
{
    public class ApplicationDbContext : DbContext, IApplicationDbContext
    {
        private readonly ICurrentSessionProvider _sessionProvider;
        private readonly IPublisher _publisher;
        private readonly ILogger<ApplicationDbContext> _logger;
        private readonly IDataProtector _citizenIdProtector;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ICurrentSessionProvider sessionProvider,
            IPublisher publisher,
            IDataProtectionProvider dataProtectionProvider,
            ILogger<ApplicationDbContext> logger) : base(options)
        {
            _sessionProvider = sessionProvider;
            _publisher = publisher;
            _logger = logger;
            _citizenIdProtector = dataProtectionProvider.CreateProtector("TaskMind.Profile.CitizenId.v1");
        }

        // ... (giữ nguyên toàn bộ DbSet<> như cũ) ...
        public DbSet<AuditTrail> AuditTrails { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<AdminCompany> AdminCompanies { get; set; }
        public DbSet<AdminSchool> AdminSchools { get; set; }
        public DbSet<Company> Companies { get; set; }
        public DbSet<ExchangeContract> ExchangeContracts { get; set; }
        public DbSet<Invoice> Invoices { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<ProjectInvitation> ProjectInvitations { get; set; }
        public DbSet<ProjectTask> ProjectTasks { get; set; }
        public DbSet<ProjectMember> ProjectMembers { get; set; }
        public DbSet<ProjectRepository> ProjectRepositories { get; set; }
        public DbSet<ProjectRevision> ProjectRevisions { get; set; }
        public DbSet<LocalProjectWorkspace> LocalProjectWorkspaces { get; set; }
        public DbSet<RevisionPromotion> RevisionPromotions { get; set; }
        public DbSet<School> Schools { get; set; }
        public DbSet<Skill> Skills { get; set; }
        public DbSet<SkillLevelUpRequest> SkillLevelUpRequests { get; set; }
        public DbSet<SkillProfile> SkillProfiles { get; set; }
        public DbSet<Staff> Staffs { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Chat> Chats { get; set; }
        public DbSet<JobApplication> JobApplications { get; set; }
        public DbSet<JobPosting> JobPostings { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<OrganizationInvitation> OrganizationInvitations { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<CourseOffering> CourseOfferings { get; set; }
        public DbSet<ServicePackage> ServicePackages { get; set; }
        public DbSet<SchoolProjectTopic> SchoolProjectTopics { get; set; }
        public DbSet<StudentNomination> StudentNominations { get; set; }
        public DbSet<CompanyCollaborationRequest> CompanyCollaborationRequests { get; set; }
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<Review> Reviews => Set<Review>();
        public DbSet<Certificate> Certificates => Set<Certificate>();
        public DbSet<TestPaper> TestPapers => Set<TestPaper>();
        public DbSet<Submission> Submissions => Set<Submission>();
        public DbSet<CompanySkillReflectionRequest> CompanySkillReflectionRequests { get; set; }
        public DbSet<SkillHistoryEntry> SkillHistoryEntries { get; set; }
        public DbSet<StorageFile> StorageFiles { get; set; }
        public DbSet<SchoolDepartment> SchoolDepartments { get; set; }
        public DbSet<SchoolClassEntity> SchoolClasses { get; set; }
        public DbSet<StudentEvaluation> StudentEvaluations { get; set; }
        public DbSet<ScheduleEntry> ScheduleEntries { get; set; }
        public DbSet<CompanyFinancialEntry> CompanyFinancialEntries { get; set; }
        public DbSet<AdminCategory> AdminCategories { get; set; }
        public DbSet<AdminWorkflow> AdminWorkflows { get; set; }
        public DbSet<AccountAccessAppeal> AccountAccessAppeals { get; set; }
        public DbSet<CompanyTrainingProgram> CompanyTrainingPrograms { get; set; }

        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
            Database.BeginTransactionAsync(cancellationToken);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Ignore<DomainEvent>();
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

            var citizenIdConverter = new ValueConverter<string, string>(
                citizenId => _citizenIdProtector.Protect(citizenId),
                protectedCitizenId => _citizenIdProtector.Unprotect(protectedCitizenId));
            foreach (var profileType in modelBuilder.Model.GetEntityTypes()
                         .Where(entityType => entityType.ClrType == typeof(Profile)))
            {
                profileType.FindProperty(nameof(Profile.CitizenId))?.SetValueConverter(citizenIdConverter);
            }
        }

        // [CẬP NHẬT - fix] Toàn bộ quy trình (lưu nghiệp vụ + audit trail + N vòng publish event, mỗi
        // vòng có thể tạo thêm aggregate mới) giờ chạy trong MỘT transaction DB duy nhất. Trước đây
        // mỗi base.SaveChangesAsync() bên trong vòng lặp tự commit ngay lập tức — nếu publish domain
        // event ở vòng sau lỗi (ví dụ handler ném exception do bug/timeout), dữ liệu nghiệp vụ chính
        // và các Notification/AuditLog đã sinh ở các vòng trước đó vẫn nằm lại trong DB dù toàn bộ
        // thao tác coi như thất bại (throw ra ngoài) — không đảm bảo atomicity.
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            if (Database.CurrentTransaction is not null)
                return await SaveChangesInternalAsync(cancellationToken);

            await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var result = await SaveChangesInternalAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private async Task<int> SaveChangesInternalAsync(CancellationToken cancellationToken)
        {
            Guid? userId = _sessionProvider.GetUserId();
            List<AuditEntry> auditEntries = OnBeforeSaveChanges(userId);

            int result = await base.SaveChangesAsync(cancellationToken);
            await OnAfterSaveChanges(auditEntries, cancellationToken);

            // [FIX] Giới hạn số vòng publish domain event. Nếu một handler lỡ raise lại cùng loại
            // event (bug logic, hoặc một chuỗi event móc xích vô tình khép vòng), vòng lặp cũ có thể
            // chạy vô hạn, giữ transaction/connection mở mãi. maxRounds = 10 dư sức cho các chuỗi
            // event dài nhất hiện tại (vd. CompanySkillReflection: Requested -> AdminAccepted ->
            // AssignTestPaper -> SubmissionGraded -> Applied/Rejected chỉ ~3-4 tầng).
            const int maxRounds = 10;
            int round = 0;

            while (true)
            {
                List<AggregateRoot> aggregates = ChangeTracker.Entries<AggregateRoot>()
                    .Where(e => e.Entity.DomainEvents.Any())
                    .Select(e => e.Entity)
                    .ToList();

                if (aggregates.Count == 0)
                    break;

                round++;
                if (round > maxRounds)
                {
                    _logger.LogError(
                        "Domain event publish loop vượt quá {MaxRounds} vòng — có khả năng một handler đang " +
                        "raise lại event tạo vòng lặp vô hạn. Dừng để tránh treo transaction. Aggregates còn lại: {Types}",
                        maxRounds,
                        string.Join(", ", aggregates.Select(a => a.GetType().Name).Distinct()));

                    throw new InvalidOperationException(
                        $"Domain event publish loop exceeded {maxRounds} rounds — possible infinite event cycle.");
                }

                var eventsByAggregate = aggregates.ToDictionary(a => a, a => a.DomainEvents.ToList());

                foreach (AggregateRoot aggregate in aggregates)
                    aggregate.ClearDomainEvents();

                foreach (var (aggregate, events) in eventsByAggregate)
                {
                    foreach (DomainEvent domainEvent in events)
                    {
                        try
                        {
                            await _publisher.Publish(domainEvent, cancellationToken);
                            _logger.LogInformation("Successfully published domain event {EventType}", domainEvent.GetType().Name);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Failed to publish domain event {EventType}", domainEvent.GetType().Name);
                            throw;
                        }
                    }
                }

                result += await base.SaveChangesAsync(cancellationToken);
            }

            return result;
        }

        // Hàm chuẩn bị log Audit Trail trước khi lưu dữ liệu
        private List<AuditEntry> OnBeforeSaveChanges(Guid? userId)
        {
            ChangeTracker.DetectChanges();
            List<AuditEntry> auditEntries = [];

            // [MỚI - fix] Ngoài PasswordHash, loại thêm RefreshToken (bí mật phiên đăng nhập) và
            // CitizenId (số định danh công dân — dữ liệu cá nhân nhạy cảm, tài liệu mục 2.2 yêu cầu
            // mã hoá/giới hạn truy cập) khỏi audit trail — trước đây cả hai bị dump nguyên văn vào
            // cột jsonb của audit_trails.
            var sensitiveFieldNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "PasswordHash",
                "RefreshToken",
                "RefreshTokenHash",
                "EmailVerificationTokenHash",
                "PasswordResetTokenHash",
                "CitizenId"
            };

            foreach (EntityEntry entry in ChangeTracker.Entries())
            {
                if (entry.Entity is AuditTrail || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                {
                    continue;
                }

                AuditEntry auditEntry = new(entry)
                {
                    EntityName = entry.Entity.GetType().Name,
                    UserId = userId,
                    DateUtc = DateTimeOffset.UtcNow
                };

                auditEntries.Add(auditEntry);

                foreach (PropertyEntry prop in entry.Properties)
                {
                    if (prop.Metadata.IsPrimaryKey())
                    {
                        auditEntry.PrimaryKey = prop.CurrentValue?.ToString();
                        continue;
                    }

                    if (sensitiveFieldNames.Contains(prop.Metadata.Name))
                    {
                        continue;
                    }

                    string name = prop.Metadata.Name;

                    switch (entry.State)
                    {
                        case EntityState.Added:
                            auditEntry.TrailType = TrailType.Create;
                            auditEntry.NewValues[name] = prop.CurrentValue;
                            break;
                        case EntityState.Deleted:
                            auditEntry.TrailType = TrailType.Delete;
                            auditEntry.OldValues[name] = prop.OriginalValue;
                            break;
                        case EntityState.Modified:
                            if (!Equals(prop.OriginalValue, prop.CurrentValue))
                            {
                                auditEntry.TrailType = TrailType.Update;
                                auditEntry.ChangedColumns.Add(name);
                                auditEntry.OldValues[name] = prop.OriginalValue;
                                auditEntry.NewValues[name] = prop.CurrentValue;
                            }
                            break;
                    }
                }
            }

            return auditEntries.Where(x => x.TrailType != TrailType.None).ToList();
        }

        private async Task OnAfterSaveChanges(List<AuditEntry> auditEntries, CancellationToken cancellationToken)
        {
            if (auditEntries == null || !auditEntries.Any())
            {
                return;
            }

            foreach (AuditEntry entry in auditEntries)
            {
                if (entry.TrailType == TrailType.Create)
                {
                    foreach (PropertyEntry prop in entry.Entry.Properties)
                    {
                        if (prop.Metadata.IsPrimaryKey())
                        {
                            entry.PrimaryKey = prop.CurrentValue?.ToString();
                            break;
                        }
                    }
                }

                _ = AuditTrails.Add(entry.ToAuditTrail());
            }

            _ = await base.SaveChangesAsync(cancellationToken);
        }
    }
}