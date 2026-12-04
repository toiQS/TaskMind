using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.Datas;

public sealed class SkillConfiguration : IEntityTypeConfiguration<Skill>
{
    public void Configure(EntityTypeBuilder<Skill> builder)
    {
        builder.Property(skill => skill.SkillName).IsRequired();
        builder.Property(skill => skill.NormalizedName).IsRequired();
        builder.HasIndex(skill => skill.NormalizedName).IsUnique();
        builder.HasMany(skill => skill.RelatedSkills)
            .WithOne()
            .HasForeignKey(related => related.SkillOwnerId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(skill => skill.RelatedSkills)
            .HasField("_relatedSkills")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class RelatedSkillConfiguration : IEntityTypeConfiguration<Skill.RelatedSkill>
{
    public void Configure(EntityTypeBuilder<Skill.RelatedSkill> builder)
    {
        builder.ToTable("RelatedSkills");
        builder.HasKey(related => new { related.SkillOwnerId, related.SkillId });
        builder.HasIndex(related => related.SkillId);
        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(related => related.SkillId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}