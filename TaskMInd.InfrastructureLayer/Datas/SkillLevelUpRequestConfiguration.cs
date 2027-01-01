using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class SkillLevelUpRequestConfiguration
    : IEntityTypeConfiguration<SkillLevelUpRequest>
{
    public void Configure(EntityTypeBuilder<SkillLevelUpRequest> builder)
    {
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(request => request.SkillId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TestAttempt>()
            .WithMany()
            .HasForeignKey(request => request.AssessmentSubmissionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(request => new { request.UserId, request.SkillId, request.Progress });
        builder.Property(request => request.Evidence).HasMaxLength(2000).IsRequired();
        builder.Property(request => request.RejectionReason).HasMaxLength(500);
    }
}
