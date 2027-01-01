using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Text.Json;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.ExperienceGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMInd.InfrastructureLayer.Datas;

// Quy ước xóa: entity con thuộc aggregate dùng Cascade (để EF xóa được khi bị gỡ khỏi collection),
// tham chiếu sang aggregate khác dùng Restrict.
internal static class ReferenceExtensions
{
    public static EntityTypeBuilder Ref<TPrincipal>(this EntityTypeBuilder builder, string foreignKey)
        where TPrincipal : class
    {
        builder.HasOne(typeof(TPrincipal)).WithMany().HasForeignKey(foreignKey).OnDelete(DeleteBehavior.Restrict);
        return builder;
    }
}

public sealed class SpecialEntityConfigurations :
    IEntityTypeConfiguration<AuditTrail>,
    IEntityTypeConfiguration<Account>,
    IEntityTypeConfiguration<User>,
    IEntityTypeConfiguration<UserSkill>,
    IEntityTypeConfiguration<UserBranchSkill>,
    IEntityTypeConfiguration<SkillCatalog>,
    IEntityTypeConfiguration<Skill>,
    IEntityTypeConfiguration<Skill.RelatedSkill>,
    IEntityTypeConfiguration<WorkExperience>,
    IEntityTypeConfiguration<ProjectExperience>,
    IEntityTypeConfiguration<TestPaper>,
    IEntityTypeConfiguration<Question>,
    IEntityTypeConfiguration<TestAttempt>,
    IEntityTypeConfiguration<AttemptAnswer>
{
    public void Configure(EntityTypeBuilder<AuditTrail> b)
    {
        b.ToTable("audit_trails");
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Ref<Account>(nameof(AuditTrail.UserId));
        b.Property(x => x.TrailType).HasConversion<string>();
        b.Property(x => x.OldValues)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<Dictionary<string, object?>>(v, (JsonSerializerOptions?)null)!)
            .HasColumnType("jsonb");
        b.Property(x => x.NewValues)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<Dictionary<string, object?>>(v, (JsonSerializerOptions?)null)!)
            .HasColumnType("jsonb");
        b.Property(x => x.ChangedColumns)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<string>>(v, (JsonSerializerOptions?)null)!)
            .HasColumnType("jsonb");
    }

    public void Configure(EntityTypeBuilder<Account> b)
    {
        b.HasDiscriminator<string>("AccountType").HasValue<Admin>("Admin").HasValue<User>("User");
        b.OwnsOne(x => x.Profile, profile =>
        {
            profile.WithOwner().HasForeignKey(p => p.Id);
            profile.HasIndex(p => p.Email).IsUnique();
            profile.OwnsOne(p => p.Address);
        });
        b.OwnsOne(x => x.Security, security =>
        {
            security.WithOwner().HasForeignKey(s => s.Id);
            security.Property(s => s.RefreshTokenHash).IsConcurrencyToken();
            security.Property(s => s.EmailVerificationTokenHash).IsConcurrencyToken();
            security.Property(s => s.PasswordResetTokenHash).IsConcurrencyToken();
        });
        b.Navigation(x => x.Profile).IsRequired();
        b.Navigation(x => x.Security).IsRequired();
    }

    public void Configure(EntityTypeBuilder<User> b)
    {
        b.HasMany(x => x.Skills).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.BranchSkills).WithOne().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<UserSkill> b)
    {
        b.Ref<Skill>(nameof(UserSkill.SkillId));
        b.HasIndex(x => new { x.UserId, x.SkillId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<UserBranchSkill> b)
    {
        b.Ref<Skill>(nameof(UserBranchSkill.SkillId))
            .Ref<Skill>(nameof(UserBranchSkill.RootSkillId));
        b.HasIndex(x => new { x.UserId, x.SkillId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<SkillCatalog> b) =>
        b.HasMany(x => x.Skills).WithOne().HasForeignKey("SkillCatalogId").OnDelete(DeleteBehavior.Restrict);

    public void Configure(EntityTypeBuilder<Skill> b)
    {
        b.HasOne(x => x.ParentSkill).WithMany().HasForeignKey(x => x.ParentSkillId).OnDelete(DeleteBehavior.Restrict);
        // Kỹ năng đã xóa (Status = 3) không giữ tên.
        b.HasIndex(x => x.NormalizedName).IsUnique().HasFilter($"\"Status\" <> {(int)EntityStatus.Deleted}");
    }

    public void Configure(EntityTypeBuilder<Skill.RelatedSkill> b)
    {
        b.HasKey(x => new { x.SkillOwnerId, x.SkillId });
        b.HasOne(x => x.SkillOwner).WithMany(x => x.RelatedSkills)
            .HasForeignKey(x => x.SkillOwnerId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne(x => x.SkillReference).WithMany()
            .HasForeignKey(x => x.SkillId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<WorkExperience> b)
    {
        b.Ref<User>(nameof(WorkExperience.UserId))
            .Ref<LaborContract>(nameof(WorkExperience.ContractId))
            .Ref<Company>(nameof(WorkExperience.CompanyId));
        b.HasIndex(x => x.ContractId).IsUnique();
    }

    public void Configure(EntityTypeBuilder<ProjectExperience> b)
    {
        b.Ref<User>(nameof(ProjectExperience.UserId))
            .Ref<CompanyProjectMember>(nameof(ProjectExperience.ProjectMemberId))
            .Ref<Company>(nameof(ProjectExperience.CompanyId));
        b.HasIndex(x => x.ProjectMemberId).IsUnique();
    }

    public void Configure(EntityTypeBuilder<TestPaper> b)
    {
        b.Ref<Skill>(nameof(TestPaper.SkillId)).Ref<Account>(nameof(TestPaper.AuthorId));
        b.Property(x => x.PassPercent).HasPrecision(9, 4);
        b.HasMany(x => x.Questions).WithOne().HasForeignKey(x => x.TestPaperId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<Question> b)
    {
        b.Ref<Skill>(nameof(Question.BranchSkillId));
        b.HasMany(x => x.Options).WithOne().HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<TestAttempt> b)
    {
        b.Ref<User>(nameof(TestAttempt.UserId));
        b.Property(x => x.ScorePercent).HasPrecision(9, 4);
        b.HasOne(x => x.TestPaper).WithMany().HasForeignKey(x => x.TestPaperId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(x => x.Answers).WithOne().HasForeignKey(x => x.AttemptId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<AttemptAnswer> b)
    {
        b.Ref<Question>(nameof(AttemptAnswer.QuestionId));
        b.HasIndex(x => new { x.AttemptId, x.QuestionId }).IsUnique();
    }
}
