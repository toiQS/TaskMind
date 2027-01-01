using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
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

namespace TaskMind.ApplicationLayers.Commons;

/// <summary>
/// Cung cấp các tập thực thể và thao tác lưu trữ mà Application Layer cần, không phụ thuộc trực tiếp vào DbContext cụ thể.
/// </summary>
public interface IApplicationDbContext
{
    // Tài khoản và kỹ năng
    DbSet<Account> Accounts { get; }
    DbSet<Admin> Admins { get; }
    DbSet<User> Users { get; }
    DbSet<UserSkill> UserSkills { get; }
    DbSet<UserBranchSkill> UserBranchSkills { get; }
    DbSet<SkillCatalog> SkillCatalogs { get; }
    DbSet<Skill> Skills { get; }
    DbSet<SkillLevelUpRequest> SkillLevelUpRequests { get; }
    DbSet<SkillReflectionRequest> SkillReflectionRequests { get; }
    DbSet<Skill.RelatedSkill> RelatedSkills { get; }
    DbSet<WorkExperience> WorkExperiences { get; }
    DbSet<PersonalExperience> PersonalExperiences { get; }
    DbSet<ProjectExperience> ProjectExperiences { get; }


    // Đề thi
    DbSet<TestPaper> TestPapers { get; }
    DbSet<Question> Questions { get; }
    DbSet<AnswerOption> AnswerOptions { get; }
    DbSet<TestAttempt> TestAttempts { get; }
    DbSet<AttemptAnswer> AttemptAnswers { get; }


    // Công ty
    DbSet<Company> Companies { get; }
    DbSet<CompanyFinancialEntry> CompanyFinancialEntries { get; }
    DbSet<CompanyServiceAgreement> CompanyServiceAgreements { get; }
    DbSet<CompanyAppointment> CompanyAppointments { get; }
    DbSet<CompanyMember> CompanyMembers { get; }
    DbSet<CompanyDepartment> CompanyDepartments { get; }
    DbSet<CompanyDepartmentMember> CompanyDepartmentMembers { get; }
    DbSet<OwnershipTransfer> OwnershipTransfers { get; }
    DbSet<CompanyProject> CompanyProjects { get; }
    DbSet<CompanyProjectMember> CompanyProjectMembers { get; }
    DbSet<MilestoneAcceptance> MilestoneAcceptances { get; }


    // Đào tạo nội bộ
    DbSet<CompanyTrainingCourse> CompanyTrainingCourses { get; }
    DbSet<CompanyTrainingProgram> CompanyTrainingPrograms { get; }
    DbSet<CompanyTrainingProgramTask> CompanyTrainingProgramTasks { get; }
    DbSet<CompanyCourseLesson> CompanyCourseLessons { get; }
    DbSet<CompanyCourseTest> CompanyCourseTests { get; }
    DbSet<CompanyEnrollment> CompanyEnrollments { get; }
    DbSet<CompanyLessonCompletion> CompanyLessonCompletions { get; }


    // Tuyển dụng
    DbSet<JobPosting> JobPostings { get; }
    DbSet<JobSkillRequirement> JobSkillRequirements { get; }
    DbSet<InterviewCriterion> InterviewCriteria { get; }
    DbSet<JobPostingReport> JobPostingReports { get; }
    DbSet<JobApplication> JobApplications { get; }
    DbSet<Interview> Interviews { get; }
    DbSet<InterviewSlot> InterviewSlots { get; }
    DbSet<CriterionScore> CriterionScores { get; }


    // Dự án và mã nguồn
    DbSet<Project> Projects { get; }
    DbSet<ProjectMilestone> ProjectMilestones { get; }
    DbSet<ProjectMilestoneRequirement> ProjectMilestoneRequirements { get; }
    DbSet<PersonalProject> PersonalProjects { get; }
    DbSet<PersonalProjectMember> PersonalProjectMembers { get; }
    DbSet<ProjectRepository> ProjectRepositories { get; }
    DbSet<ProjectEnvironment> ProjectEnvironments { get; }
    DbSet<ProjectRevision> ProjectRevisions { get; }
    DbSet<RevisionReview> RevisionReviews { get; }
    DbSet<RevisionPromotion> RevisionPromotions { get; }
    DbSet<LocalProjectWorkspace> LocalProjectWorkspaces { get; }
    DbSet<WorkspaceSyncLog> WorkspaceSyncLogs { get; }
    DbSet<ProjectLicense> ProjectLicenses { get; }

    DbSet<ProjectPublication> ProjectPublications { get; }

    DbSet<ProjectReport> ProjectReports { get; }

    DbSet<ProjectStaffRequest> ProjectStaffRequests { get; }

    DbSet<ProjectStaffOffer> ProjectStaffOffers { get; }


    // Hợp đồng, đối tác, phí
    DbSet<Contract> Contracts { get; }
    DbSet<LaborContract> LaborContracts { get; }
    DbSet<EconomicContract> EconomicContracts { get; }
    DbSet<ExchangeItem> ExchangeItems { get; }
    DbSet<CooperationContract> CooperationContracts { get; }
    DbSet<PlatformContract> PlatformContracts { get; }
    DbSet<PartnershipContract> PartnershipContracts { get; }
    DbSet<ServicePackage> ServicePackages { get; }
    DbSet<PlatformFee> PlatformFees { get; }
    DbSet<SupportRequest> SupportRequests { get; }
    DbSet<Secondment> Secondments { get; }
    DbSet<StudentNomination> StudentNominations { get; }


    // Nhà trường
    DbSet<School> Schools { get; }
    DbSet<SchoolMember> SchoolMembers { get; }
    DbSet<SchoolDepartment> SchoolDepartments { get; }
    DbSet<DepartmentMember> DepartmentMembers { get; }
    DbSet<ClassManagement> ClassManagements { get; }
    DbSet<ClassManagementMember> ClassManagementMembers { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<SubjectPrerequisite> SubjectPrerequisites { get; }
    DbSet<ClassRoom> ClassRooms { get; }
    DbSet<ClassRoomMember> ClassRoomMembers { get; }
    DbSet<StorageExam> StorageExams { get; }
    DbSet<StorageSubmit> StorageSubmits { get; }
    DbSet<SchoolProject> SchoolProjects { get; }
    DbSet<AcademicTranscript> AcademicTranscripts { get; }
    DbSet<SubTable> SubTables { get; }
    DbSet<TableRow> TableRows { get; }


    // Hội thoại
    DbSet<Chat> Chats { get; }
    DbSet<ChatMember> ChatMembers { get; }
    DbSet<Message> Messages { get; }
    DbSet<AdminChatAccessRequest> AdminChatAccessRequests { get; }
    DbSet<AccountAccessAppeal> AccountAccessAppeals { get; }
    DbSet<PartnerChatRequest> PartnerChatRequests { get; }

    DbSet<Notification> Notifications { get; }

    /// <summary>Lấy và xóa danh sách thay đổi đã lưu, dùng để báo realtime.</summary>
    IReadOnlyCollection<EntityChange> DrainChanges();

    IModel Model { get; }
    DatabaseFacade Database { get; }

    /// <summary>Bắt đầu giao dịch cơ sở dữ liệu bất đồng bộ.</summary>
    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>Lấy thông tin theo dõi của một thực thể trong DbContext hiện tại.</summary>
    EntityEntry Entry(object entity);

    /// <summary>Lưu các thay đổi đang chờ vào cơ sở dữ liệu.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
