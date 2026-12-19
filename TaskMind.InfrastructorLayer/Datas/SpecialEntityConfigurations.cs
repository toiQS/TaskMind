using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.Datas;

public sealed class SpecialEntityConfigurations :
    IEntityTypeConfiguration<User>,
    IEntityTypeConfiguration<AuditTrail>,
    IEntityTypeConfiguration<Admin>,
    IEntityTypeConfiguration<AdminCompany>,
    IEntityTypeConfiguration<AdminSchool>,
    IEntityTypeConfiguration<Staff>,
    IEntityTypeConfiguration<Student>,
    IEntityTypeConfiguration<Teacher>,
    IEntityTypeConfiguration<Chat>,
    IEntityTypeConfiguration<Course>,
    IEntityTypeConfiguration<CourseOffering>,
    IEntityTypeConfiguration<JobPosting>,
    IEntityTypeConfiguration<Project>,
    IEntityTypeConfiguration<ProjectMilestone>,
    IEntityTypeConfiguration<ProjectRepository>,
    IEntityTypeConfiguration<ProjectRevision>,
    IEntityTypeConfiguration<SchoolClassEntity>,
    IEntityTypeConfiguration<SchoolProjectTopic>,
    IEntityTypeConfiguration<ServicePackage>,
    IEntityTypeConfiguration<Skill>,
    IEntityTypeConfiguration<SkillProfile>,
    IEntityTypeConfiguration<Submission>,
    IEntityTypeConfiguration<TestPaper>
{
    public void Configure(EntityTypeBuilder<AuditTrail> builder)
    {
        builder.ToTable("audit_trails");
        builder.HasOne<Account>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(item => item.TrailType).HasConversion<string>();
        builder.Property(item => item.OldValues)
            .HasConversion(
                value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                value => JsonSerializer.Deserialize<Dictionary<string, object?>>(value, (JsonSerializerOptions?)null)!)
            .HasColumnType("jsonb");
        builder.Property(item => item.NewValues)
            .HasConversion(
                value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                value => JsonSerializer.Deserialize<Dictionary<string, object?>>(value, (JsonSerializerOptions?)null)!)
            .HasColumnType("jsonb");
        builder.Property(item => item.ChangedColumns)
            .HasConversion(
                value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                value => JsonSerializer.Deserialize<List<string>>(value, (JsonSerializerOptions?)null)!)
            .HasColumnType("jsonb");
    }

    public void Configure(EntityTypeBuilder<User> builder) => ConfigureAccountOwnedTypes(builder);
    public void Configure(EntityTypeBuilder<Admin> builder) => ConfigureAccountOwnedTypes(builder);
    public void Configure(EntityTypeBuilder<AdminCompany> builder) => ConfigureAccountOwnedTypes(builder);
    public void Configure(EntityTypeBuilder<AdminSchool> builder) => ConfigureAccountOwnedTypes(builder);
    public void Configure(EntityTypeBuilder<Staff> builder) => ConfigureAccountOwnedTypes(builder);
    public void Configure(EntityTypeBuilder<Student> builder) => ConfigureAccountOwnedTypes(builder);
    public void Configure(EntityTypeBuilder<Teacher> builder) => ConfigureAccountOwnedTypes(builder);

    private static void ConfigureAccountOwnedTypes<TEntity>(EntityTypeBuilder<TEntity> builder)
        where TEntity : Account
    {
        builder.OwnsOne(item => item.Profile, profile =>
        {
            profile.WithOwner().HasForeignKey(p => p.Id);
            profile.OwnsOne(p => p.Address);
        });
        builder.OwnsOne(item => item.Security, security =>
        {
            security.Property(item => item.RefreshTokenHash).IsConcurrencyToken();
            security.Property(item => item.EmailVerificationTokenHash).IsConcurrencyToken();
            security.Property(item => item.PasswordResetTokenHash).IsConcurrencyToken();
        });
    }

    public void Configure(EntityTypeBuilder<Chat> builder)
    {
        builder.OwnsMany(item => item.Members, member =>
        {
            member.ToTable("ChatMembers");
            member.WithOwner().HasForeignKey("ChatId");
            member.HasKey("ChatId", nameof(Chat.ChatMember.AccountId));
            member.HasOne<Account>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.HasMany(item => item.Messages)
            .WithOne(item => item.Chat)
            .HasForeignKey(item => item.ChatId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(item => item.Messages).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.OwnsMany(item => item.Students, student =>
        {
            student.ToTable("CourseStudents");
            student.WithOwner().HasForeignKey("CourseId");
            student.HasKey("CourseId", nameof(CourseStudent.StudentId));
            student.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Students).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<CourseOffering> builder)
    {
        builder.OwnsMany(item => item.Enrollments, enrollment =>
        {
            enrollment.ToTable("CourseOfferingEnrollments");
            enrollment.WithOwner().HasForeignKey(item => item.CourseOfferingId);
            enrollment.HasKey(item => item.Id);
            enrollment.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Enrollments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<JobPosting> builder)
    {
        builder.OwnsMany(item => item.RequiredSkills, skill =>
        {
            skill.ToTable("JobPostingSkills");
            skill.WithOwner().HasForeignKey("JobPostingId");
            skill.HasKey("JobPostingId", nameof(JobPosting.JobPostingSkill.SkillId));
            skill.HasOne<Skill>().WithMany().HasForeignKey(item => item.SkillId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.RequiredSkills).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasMany(item => item.Members).WithOne().HasForeignKey("ProjectId").OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(item => item.Milestones).WithOne().HasForeignKey(item => item.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(item => item.Courses).WithOne().HasForeignKey(item => item.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(item => item.Milestones).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(item => item.Courses).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<ProjectMilestone> builder)
    {
        builder.OwnsMany(item => item.Requirements, requirement =>
        {
            requirement.WithOwner().HasForeignKey(item => item.MilestoneId);
            requirement.HasKey(item => item.Id);
            requirement.HasOne<Account>().WithMany().HasForeignKey(item => item.AssigneeAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Requirements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<ProjectRepository> builder)
    {
        builder.OwnsMany(item => item.Environments, environment =>
        {
            environment.WithOwner().HasForeignKey("RepositoryId");
            environment.HasKey(item => item.Id);
            environment.HasOne<ProjectRevision>().WithMany().HasForeignKey(item => item.CurrentRevisionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Environments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<ProjectRevision> builder)
    {
        builder.OwnsMany(item => item.Files, file =>
        {
            file.ToTable("RevisionFileEntries");
            file.WithOwner().HasForeignKey("RevisionId");
            file.HasKey(item => item.Id);
        });
        builder.OwnsMany(item => item.Reviews, review =>
        {
            review.ToTable("RevisionReviews");
            review.WithOwner().HasForeignKey(item => item.RevisionId);
            review.HasKey(item => item.Id);
            review.HasOne<Account>().WithMany().HasForeignKey(item => item.ReviewerAccountId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Files).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(item => item.Reviews).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<SchoolClassEntity> builder)
    {
        builder.OwnsMany(item => item.Members, member =>
        {
            member.WithOwner().HasForeignKey("SchoolClassEntityId");
            member.HasKey(item => item.Id);
            member.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<SchoolProjectTopic> builder)
    {
        builder.OwnsMany(item => item.Teams, team =>
        {
            team.ToTable("SchoolProjectTeams");
            team.WithOwner().HasForeignKey(item => item.TopicId);
            team.HasKey(item => item.Id);
            team.OwnsMany(item => item.Members, member =>
            {
                member.ToTable("SchoolProjectTeamMembers");
                member.WithOwner().HasForeignKey("SchoolProjectTeamId");
                member.HasKey(item => item.Id);
                member.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId).OnDelete(DeleteBehavior.Restrict);
            });
            team.Navigation(item => item.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(item => item.Teams).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<ServicePackage> builder)
    {
        builder.OwnsOne(item => item.Price);
        builder.OwnsMany(item => item.Benefits, benefit =>
        {
            benefit.ToTable("ServicePackageBenefits");
            benefit.WithOwner().HasForeignKey("ServicePackageId");
            benefit.HasKey(item => item.Id);
        });
        builder.Navigation(item => item.Benefits).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.Property(item => item.SkillName).IsRequired();
        builder.Property(item => item.NormalizedName).IsRequired();
        builder.HasMany(item => item.RelatedSkills).WithOne().HasForeignKey(item => item.SkillOwnerId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.RelatedSkills).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<SkillProfile> builder)
    {
        builder.OwnsMany(item => item.Records, record =>
        {
            record.ToTable("UserSkillRecords");
            record.WithOwner().HasForeignKey("SkillProfileId");
            record.HasKey("SkillProfileId", nameof(UserSkillRecord.Id));
            record.HasOne<Skill>().WithMany().HasForeignKey(item => item.SkillId).OnDelete(DeleteBehavior.Restrict);
            record.OwnsMany(item => item.Endorsements, endorsement =>
            {
                endorsement.ToTable("UserSkillEndorsements");
                endorsement.WithOwner().HasForeignKey("SkillProfileId", "UserSkillRecordId");
                endorsement.HasKey("SkillProfileId", "UserSkillRecordId", nameof(SkillEndorsement.AccountId));
                endorsement.HasOne<Account>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Restrict);
            });
            record.Navigation(item => item.Endorsements).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(item => item.Records).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.OwnsMany(item => item.Answers, answer =>
        {
            answer.WithOwner().HasForeignKey("SubmissionId");
            answer.HasKey(item => item.Id);
            answer.HasOne<TestQuestion>().WithMany().HasForeignKey(item => item.QuestionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Answers).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<TestPaper> builder)
    {
        builder.HasMany(item => item.Questions)
            .WithOne(item => item.TestPaper)
            .HasForeignKey(item => item.TestPaperId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Questions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
