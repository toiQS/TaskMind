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
        builder.OwnsMany(skill => skill.RelatedSkills, related =>
        {
            related.ToTable("RelatedSkills");
            related.WithOwner().HasForeignKey("SkillOwnerId");
            related.HasKey("SkillOwnerId", nameof(Skill.RelatedSkill.SkillId));
            related.HasOne<Skill>()
                .WithMany()
                .HasForeignKey(item => item.SkillId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(skill => skill.RelatedSkills).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}