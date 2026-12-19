using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Events;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.InfrastructorLayer.Datas;

namespace TaskMind.Testing;

internal sealed class ApplicationLayerTestDbContext : DbContext, IApplicationDbContext
{
    public ApplicationLayerTestDbContext(DbContextOptions<ApplicationLayerTestDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Ignore<DomainEvent>();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }

    public DbSet<AuditTrail> AuditTrails => Set<AuditTrail>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<AdminCompany> AdminCompanies => Set<AdminCompany>();
    public DbSet<AdminSchool> AdminSchools => Set<AdminSchool>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<ExchangeContract> ExchangeContracts => Set<ExchangeContract>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectInvitation> ProjectInvitations => Set<ProjectInvitation>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<ProjectRepository> ProjectRepositories => Set<ProjectRepository>();
    public DbSet<ProjectRevision> ProjectRevisions => Set<ProjectRevision>();
    public DbSet<LocalProjectWorkspace> LocalProjectWorkspaces => Set<LocalProjectWorkspace>();
    public DbSet<RevisionPromotion> RevisionPromotions => Set<RevisionPromotion>();
    public DbSet<StorageFile> StorageFiles => Set<StorageFile>();
    public DbSet<School> Schools => Set<School>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<SkillLevelUpRequest> SkillLevelUpRequests => Set<SkillLevelUpRequest>();
    public DbSet<SkillProfile> SkillProfiles => Set<SkillProfile>();
    public DbSet<Staff> Staffs => Set<Staff>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Chat> Chats => Set<Chat>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<JobPosting> JobPostings => Set<JobPosting>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<OrganizationInvitation> OrganizationInvitations => Set<OrganizationInvitation>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseOffering> CourseOfferings => Set<CourseOffering>();
    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();
    public DbSet<SchoolProjectTopic> SchoolProjectTopics => Set<SchoolProjectTopic>();
    public DbSet<StudentNomination> StudentNominations => Set<StudentNomination>();
    public DbSet<CompanyCollaborationRequest> CompanyCollaborationRequests => Set<CompanyCollaborationRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Certificate> Certificates => Set<Certificate>();
    public DbSet<TestPaper> TestPapers => Set<TestPaper>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<CompanySkillReflectionRequest> CompanySkillReflectionRequests => Set<CompanySkillReflectionRequest>();
    public DbSet<SkillHistoryEntry> SkillHistoryEntries => Set<SkillHistoryEntry>();
    public DbSet<SchoolDepartment> SchoolDepartments => Set<SchoolDepartment>();
    public DbSet<SchoolClassEntity> SchoolClasses => Set<SchoolClassEntity>();
    public DbSet<StudentEvaluation> StudentEvaluations => Set<StudentEvaluation>();
    public DbSet<ScheduleEntry> ScheduleEntries => Set<ScheduleEntry>();
    public DbSet<CompanyFinancialEntry> CompanyFinancialEntries => Set<CompanyFinancialEntry>();
    public DbSet<AdminCategory> AdminCategories => Set<AdminCategory>();
    public DbSet<AdminWorkflow> AdminWorkflows => Set<AdminWorkflow>();
    public DbSet<AccountAccessAppeal> AccountAccessAppeals => Set<AccountAccessAppeal>();
    public DbSet<CompanyTrainingProgram> CompanyTrainingPrograms => Set<CompanyTrainingProgram>();

    public Task<IDbContextTransaction> BeginTransactionAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IDbContextTransaction>(new StubTransaction());

    private sealed class StubTransaction : IDbContextTransaction
    {
        public Guid TransactionId { get; } = Guid.NewGuid();
        public void Commit() { }
        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public void Rollback() { }
        public Task RollbackAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
        public void Dispose() { }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

internal sealed class TestSessionProvider(Guid? userId) : ICurrentSessionProvider
{
    public Guid? GetUserId() => userId;
}
