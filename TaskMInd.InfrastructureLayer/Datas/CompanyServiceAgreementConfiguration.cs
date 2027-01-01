using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class CompanyServiceAgreementConfiguration : IEntityTypeConfiguration<CompanyServiceAgreement>
{
    public void Configure(EntityTypeBuilder<CompanyServiceAgreement> builder)
    {
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(agreement => agreement.ProposingCompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(agreement => agreement.PartnerCompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(agreement => agreement.ProposedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(agreement => new
        {
            agreement.ProposingCompanyId,
            agreement.PartnerCompanyId,
            agreement.Progress
        });
        builder.Property(agreement => agreement.Title).HasMaxLength(200).IsRequired();
        builder.Property(agreement => agreement.Terms).HasMaxLength(5000).IsRequired();
        builder.Property(agreement => agreement.Amount).HasPrecision(18, 2);
        builder.Property(agreement => agreement.DecisionNote).HasMaxLength(1000);
    }
}
