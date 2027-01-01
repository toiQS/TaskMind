using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ExperienceGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class PersonalExperienceConfiguration : IEntityTypeConfiguration<PersonalExperience>
{
    public void Configure(EntityTypeBuilder<PersonalExperience> builder)
    {
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(experience => experience.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(experience => new { experience.UserId, experience.Status });
        builder.Property(experience => experience.Title).HasMaxLength(100).IsRequired();
        builder.Property(experience => experience.Organization).HasMaxLength(150).IsRequired();
        builder.Property(experience => experience.Description).HasMaxLength(2000).IsRequired();
    }
}
