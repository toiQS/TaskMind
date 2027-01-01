using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class SkillReflectionRequestConfiguration : IEntityTypeConfiguration<SkillReflectionRequest>
{
    public void Configure(EntityTypeBuilder<SkillReflectionRequest> builder)
    {
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(request => request.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(request => request.StaffUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(request => request.RequestedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Skill>()
            .WithMany()
            .HasForeignKey(request => request.SkillId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TestPaper>()
            .WithMany()
            .HasForeignKey(request => request.AssessmentTestPaperId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(request => new { request.CompanyId, request.StaffUserId, request.Progress });
        builder.Property(request => request.Evidence).HasMaxLength(2000).IsRequired();
        builder.Property(request => request.Message).HasMaxLength(1000).IsRequired();
        builder.Property(request => request.RejectionReason).HasMaxLength(500);
    }
}
