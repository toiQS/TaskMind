using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities.AccountGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class AccountAccessAppealConfiguration : IEntityTypeConfiguration<AccountAccessAppeal>
{
    public void Configure(EntityTypeBuilder<AccountAccessAppeal> builder)
    {
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(appeal => appeal.SubjectAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(appeal => appeal.RequesterAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Admin>()
            .WithMany()
            .HasForeignKey(appeal => appeal.DecidedByAdminId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(appeal => new { appeal.SubjectAccountId, appeal.Progress });
        builder.Property(appeal => appeal.Reason).HasMaxLength(4000).IsRequired();
        builder.Property(appeal => appeal.DecisionReason).HasMaxLength(500);
    }
}
