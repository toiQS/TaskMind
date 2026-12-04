using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.Datas;

public sealed class SkillProfileConfiguration : IEntityTypeConfiguration<SkillProfile>
{
    public void Configure(EntityTypeBuilder<SkillProfile> builder)
    {
        builder.HasIndex(profile => profile.UserId).IsUnique();
        builder.OwnsMany(profile => profile.Records, record =>
        {
            record.ToTable("UserSkillRecords");
            record.WithOwner().HasForeignKey("SkillProfileId");
            record.HasKey("SkillProfileId", nameof(UserSkillRecord.Id));
            record.HasOne<Skill>()
                .WithMany()
                .HasForeignKey(item => item.SkillId)
                .OnDelete(DeleteBehavior.Restrict);
            record.OwnsMany(item => item.Endorsements, endorser =>
            {
                endorser.ToTable("UserSkillEndorsements");
                endorser.WithOwner().HasForeignKey("SkillProfileId", "UserSkillRecordId");
                endorser.HasKey(
                    "SkillProfileId",
                    "UserSkillRecordId",
                    nameof(SkillEndorsement.AccountId));
                endorser.HasOne<Account>()
                    .WithMany()
                    .HasForeignKey(item => item.AccountId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            record.Navigation(item => item.Endorsements)
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(profile => profile.Records)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}