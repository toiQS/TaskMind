using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.ProjectGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMInd.InfrastructureLayer.Datas;

/// <summary>Công ty, đào tạo nội bộ và tuyển dụng.</summary>
public sealed class CompanyConfigurations :
    IEntityTypeConfiguration<Company>,
    IEntityTypeConfiguration<OwnershipTransfer>,
    IEntityTypeConfiguration<CompanyMember>,
    IEntityTypeConfiguration<CompanyDepartment>,
    IEntityTypeConfiguration<CompanyDepartmentMember>,
    IEntityTypeConfiguration<CompanyProject>,
    IEntityTypeConfiguration<CompanyProjectMember>,
    IEntityTypeConfiguration<MilestoneAcceptance>,
    IEntityTypeConfiguration<CompanyTrainingCourse>,
    IEntityTypeConfiguration<CompanyCourseTest>,
    IEntityTypeConfiguration<CompanyEnrollment>,
    IEntityTypeConfiguration<CompanyLessonCompletion>,
    IEntityTypeConfiguration<JobPosting>,
    IEntityTypeConfiguration<JobSkillRequirement>,
    IEntityTypeConfiguration<JobPostingReport>,
    IEntityTypeConfiguration<JobApplication>,
    IEntityTypeConfiguration<Interview>,
    IEntityTypeConfiguration<InterviewSlot>,
    IEntityTypeConfiguration<CriterionScore>
{
    public void Configure(EntityTypeBuilder<Company> b)
    {
        b.OwnsOne(x => x.Address);
        b.Navigation(x => x.Address).IsRequired();
        b.HasIndex(x => x.TaxCode).IsUnique().HasFilter($"\"Status\" <> {(int)EntityStatus.Deleted}");
        b.HasOne(x => x.RequestedByUser).WithMany()
            .HasForeignKey(x => x.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PendingOwnerUser).WithMany()
            .HasForeignKey(x => x.PendingOwnerUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Members).WithOne(x => x.Company)
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Projects).WithOne(x => x.Company)
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Departments).WithOne(x => x.Company)
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.OwnershipHistory).WithOne(x => x.Company)
            .HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Chats).WithOne().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<OwnershipTransfer> b)
    {
        b.HasOne(x => x.FromUser).WithMany().HasForeignKey(x => x.FromUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ToUser).WithMany().HasForeignKey(x => x.ToUserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ForcedByAdmin).WithMany()
            .HasForeignKey(x => x.ForcedByUserId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<CompanyMember> b)
    {
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.UserId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<CompanyDepartment> b)
    {
        b.HasMany(x => x.Members).WithOne().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.CompanyId, x.Type }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<CompanyDepartmentMember> b) =>
        b.Ref<CompanyMember>(nameof(CompanyDepartmentMember.CompanyMemberId));

    public void Configure(EntityTypeBuilder<CompanyProject> b)
    {
        b.HasOne(x => x.Project).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.ProjectId).IsUnique();
        b.Ref<Company>(nameof(CompanyProject.ProductOwnerCompanyId));
        b.HasMany(x => x.Members).WithOne(x => x.CompanyProject)
            .HasForeignKey(x => x.CompanyProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Acceptances).WithOne()
            .HasForeignKey(x => x.CompanyProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.Repository).WithOne(x => x.CompanyProject)
            .HasForeignKey<ProjectRepository>(x => x.CompanyProjectId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<CompanyProjectMember> b)
    {
        b.HasOne(x => x.CompanyMember).WithMany()
            .HasForeignKey(x => x.CompanyMemberId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyProjectId, x.CompanyMemberId }).IsUnique().HasFilter("\"LeftAt\" IS NULL");
    }

    public void Configure(EntityTypeBuilder<MilestoneAcceptance> b) =>
        b.Ref<ProjectMilestone>(nameof(MilestoneAcceptance.MilestoneId))
            .Ref<User>(nameof(MilestoneAcceptance.ReviewedByUserId));

    public void Configure(EntityTypeBuilder<CompanyTrainingCourse> b)
    {
        b.Ref<Company>(nameof(CompanyTrainingCourse.CompanyId))
            .Ref<User>(nameof(CompanyTrainingCourse.TrainerUserId))
            .Ref<Skill>(nameof(CompanyTrainingCourse.SkillId));
        b.HasMany(x => x.Lessons).WithOne().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Tests).WithOne().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Enrollments).WithOne().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<CompanyCourseTest> b) =>
        b.HasOne(x => x.TestPaper).WithMany().HasForeignKey(x => x.TestPaperId).OnDelete(DeleteBehavior.Restrict);

    public void Configure(EntityTypeBuilder<CompanyEnrollment> b)
    {
        b.Ref<User>(nameof(CompanyEnrollment.UserId))
            .Ref<CompanyProject>(nameof(CompanyEnrollment.CompanyProjectId));
        b.HasMany(x => x.CompletedLessons).WithOne()
            .HasForeignKey(x => x.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Attempts).WithOne().HasForeignKey("EnrollmentId").OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CourseId, x.UserId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<CompanyLessonCompletion> b)
    {
        b.Ref<CompanyCourseLesson>(nameof(CompanyLessonCompletion.LessonId));
        b.HasIndex(x => new { x.EnrollmentId, x.LessonId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<JobPosting> b)
    {
        b.Ref<Company>(nameof(JobPosting.CompanyId));
        b.HasMany(x => x.Applications).WithOne()
            .HasForeignKey(x => x.JobPostingId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.SkillRequirements).WithOne()
            .HasForeignKey(x => x.JobPostingId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Criteria).WithOne().HasForeignKey(x => x.JobPostingId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Reports).WithOne().HasForeignKey(x => x.JobPostingId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<JobSkillRequirement> b)
    {
        b.Ref<Skill>(nameof(JobSkillRequirement.SkillId));
        b.HasIndex(x => new { x.JobPostingId, x.SkillId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<JobPostingReport> b) =>
        b.Ref<User>(nameof(JobPostingReport.ReporterUserId));

    public void Configure(EntityTypeBuilder<JobApplication> b)
    {
        b.Ref<User>(nameof(JobApplication.UserId));
        b.HasMany(x => x.Interviews).WithOne()
            .HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.JobPostingId, x.UserId }).IsUnique()
            .HasFilter($"\"Progress\" <> {(int)ApplicationStatus.Withdrawn}");
    }

    public void Configure(EntityTypeBuilder<Interview> b)
    {
        b.Ref<User>(nameof(Interview.CandidateUserId)).Ref<User>(nameof(Interview.InterviewerUserId));
        b.HasMany(x => x.Slots).WithOne().HasForeignKey(x => x.InterviewId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Scores).WithOne().HasForeignKey(x => x.InterviewId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<InterviewSlot> b) =>
        b.HasIndex(x => new { x.InterviewId, x.StartsAtUtc }).IsUnique();

    public void Configure(EntityTypeBuilder<CriterionScore> b)
    {
        b.Ref<InterviewCriterion>(nameof(CriterionScore.CriterionId));
        b.HasIndex(x => new { x.InterviewId, x.CriterionId }).IsUnique();
    }
}
