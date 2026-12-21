using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Commons
{
    /// <summary>
    /// Cung cấp các tập thực thể và thao tác lưu trữ mà Application Layer cần, không phụ thuộc trực tiếp vào DbContext cụ thể.
    /// </summary>
    public interface IApplicationDbContext
    {
        public DbSet<AuditTrail> AuditTrails { get; }
        public DbSet<Account> Accounts { get; }
        public DbSet<Admin> Admins { get; }
        public DbSet<AdminCompany> AdminCompanies { get; }
        public DbSet<AdminSchool> AdminSchools { get; }
        public DbSet<Company> Companies { get; }
        public DbSet<ExchangeContract> ExchangeContracts { get; }
        public DbSet<Invoice> Invoices { get; }
        public DbSet<Notification> Notifications { get; }
        public DbSet<Project> Projects { get; }
        public DbSet<ProjectInvitation> ProjectInvitations { get; }
        public DbSet<ProjectTask> ProjectTasks { get; }
        public DbSet<ProjectMember> ProjectMembers { get; }
        public DbSet<ProjectRepository> ProjectRepositories { get; }
        public DbSet<ProjectRevision> ProjectRevisions { get; }
        public DbSet<LocalProjectWorkspace> LocalProjectWorkspaces { get; }
        public DbSet<RevisionPromotion> RevisionPromotions { get; }
        public DbSet<School> Schools { get; }
        public DbSet<Skill> Skills { get; }
        public DbSet<SkillLevelUpRequest> SkillLevelUpRequests { get; }
        public DbSet<SkillProfile> SkillProfiles { get; }
        public DbSet<Staff> Staffs { get; }
        public DbSet<Student> Students { get; }
        public DbSet<Teacher> Teachers { get; }
        public DbSet<User> Users { get; }
        public DbSet<Chat> Chats { get; }
        public DbSet<JobApplication> JobApplications { get; }
        public DbSet<JobPosting> JobPostings { get; }
        public DbSet<Message> Messages { get; }
        public DbSet<OrganizationInvitation> OrganizationInvitations { get; }
        public DbSet<Course> Courses { get; }
        public DbSet<CourseOffering> CourseOfferings { get; }
        public DbSet<ServicePackage> ServicePackages { get; }
        public DbSet<SchoolProjectTopic> SchoolProjectTopics { get; }
        public DbSet<StudentNomination> StudentNominations { get; }
        public DbSet<CompanyCollaborationRequest> CompanyCollaborationRequests { get; }

        public DbSet<AuditLog> AuditLogs { get; }
        public DbSet<Review> Reviews { get; }
        public DbSet<Certificate> Certificates { get; }
        public DbSet<TestPaper> TestPapers { get; }
        public DbSet<Submission> Submissions { get; }
        public DbSet<StorageFile> StorageFiles { get; }

        // [MỚI] cần cho mục 4.3.2 / 4.3.3
        public DbSet<CompanySkillReflectionRequest> CompanySkillReflectionRequests { get; }
        public DbSet<SkillHistoryEntry> SkillHistoryEntries { get; }
        public DbSet<SchoolDepartment> SchoolDepartments { get; }
        public DbSet<SchoolClassEntity> SchoolClasses { get; }
        public DbSet<StudentEvaluation> StudentEvaluations { get; }
        public DbSet<ScheduleEntry> ScheduleEntries { get; }
        public DbSet<CompanyFinancialEntry> CompanyFinancialEntries { get; }
        public DbSet<AdminCategory> AdminCategories { get; }
        public DbSet<AdminWorkflow> AdminWorkflows { get; }
        public DbSet<AccountAccessAppeal> AccountAccessAppeals { get; }
        public DbSet<CompanyTrainingProgram> CompanyTrainingPrograms { get; }
        IModel Model { get; }
        DatabaseFacade Database { get; }

        /// <summary>Bắt đầu giao dịch cơ sở dữ liệu bất đồng bộ.</summary>
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>Lấy thông tin theo dõi của một thực thể trong DbContext hiện tại.</summary>
        EntityEntry Entry(object entity);

        /// <summary>Lưu các thay đổi đang chờ vào cơ sở dữ liệu.</summary>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}