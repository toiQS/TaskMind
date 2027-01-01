using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class CompanyFinancialEntryConfiguration : IEntityTypeConfiguration<CompanyFinancialEntry>
{
    public void Configure(EntityTypeBuilder<CompanyFinancialEntry> builder)
    {
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(entry => entry.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(entry => entry.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(entry => new { entry.CompanyId, entry.Date });
        builder.Property(entry => entry.Label).HasMaxLength(200).IsRequired();
        builder.Property(entry => entry.Category).HasMaxLength(100).IsRequired();
        builder.Property(entry => entry.Amount).HasPrecision(18, 2);
    }
}
