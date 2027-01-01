using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMInd.InfrastructureLayer.Datas;

/// <summary>Hợp đồng (TPH), phí và hợp tác.</summary>
public sealed class ContractConfigurations :
    IEntityTypeConfiguration<Contract>,
    IEntityTypeConfiguration<LaborContract>,
    IEntityTypeConfiguration<EconomicContract>,
    IEntityTypeConfiguration<ExchangeItem>,
    IEntityTypeConfiguration<CooperationContract>,
    IEntityTypeConfiguration<PlatformContract>,
    IEntityTypeConfiguration<PartnershipContract>,
    IEntityTypeConfiguration<ServicePackage>,
    IEntityTypeConfiguration<PlatformFee>,
    IEntityTypeConfiguration<SupportRequest>,
    IEntityTypeConfiguration<Secondment>,
    IEntityTypeConfiguration<StudentNomination>
{
    public void Configure(EntityTypeBuilder<Contract> b)
    {
        b.HasDiscriminator<string>("ContractType")
            .HasValue<LaborContract>("Labor")
            .HasValue<EconomicContract>("Economic")
            .HasValue<CooperationContract>("Cooperation")
            .HasValue<PlatformContract>("Platform")
            .HasValue<PartnershipContract>("Partnership");
        b.HasIndex(x => x.ContractNumber);
    }

    public void Configure(EntityTypeBuilder<LaborContract> b)
    {
        b.Property(x => x.CompanyId).HasColumnName("CompanyId");
        b.Ref<Company>(nameof(LaborContract.CompanyId))
            .Ref<User>(nameof(LaborContract.UserId))
            .Ref<JobApplication>(nameof(LaborContract.ApplicationId));
    }

    public void Configure(EntityTypeBuilder<EconomicContract> b)
    {
        b.Property(x => x.CompanyAId).HasColumnName("CompanyAId");
        b.Property(x => x.CompanyBId).HasColumnName("CompanyBId");
        b.Property<decimal>("Value"); // thuộc tính internal, phải khai báo tường minh
        b.Ref<Company>(nameof(EconomicContract.CompanyAId)).Ref<Company>(nameof(EconomicContract.CompanyBId));
        b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Cascade);
    }

    public void Configure(EntityTypeBuilder<ExchangeItem> b)
    {
        b.Property<decimal>("Value");
        b.Ref<Company>(nameof(ExchangeItem.ProviderCompanyId));
    }

    public void Configure(EntityTypeBuilder<CooperationContract> b)
    {
        b.Property(x => x.CompanyAId).HasColumnName("CompanyAId");
        b.Property(x => x.CompanyBId).HasColumnName("CompanyBId");
        b.Property(x => x.Scope).HasColumnName("Scope");
        b.Ref<Company>(nameof(CooperationContract.CompanyAId)).Ref<Company>(nameof(CooperationContract.CompanyBId));
    }

    public void Configure(EntityTypeBuilder<PlatformContract> b)
    {
        b.Property(x => x.CompanyId).HasColumnName("CompanyId");
        b.Property(x => x.TransactionRatePercent).HasPrecision(9, 4);
        b.Ref<Company>(nameof(PlatformContract.CompanyId))
            .Ref<ServicePackage>(nameof(PlatformContract.ServicePackageId));
    }

    public void Configure(EntityTypeBuilder<PartnershipContract> b)
    {
        b.Property(x => x.CompanyId).HasColumnName("CompanyId");
        b.Property(x => x.Scope).HasColumnName("Scope");
        b.Ref<Company>(nameof(PartnershipContract.CompanyId)).Ref<School>(nameof(PartnershipContract.SchoolId));
    }

    public void Configure(EntityTypeBuilder<ServicePackage> b)
    {
        b.Property(x => x.TransactionRatePercent).HasPrecision(9, 4);
        b.HasIndex(x => x.Name).IsUnique().HasFilter($"\"Status\" <> {(int)EntityStatus.Deleted}");
    }

    public void Configure(EntityTypeBuilder<PlatformFee> b)
    {
        b.Ref<PlatformContract>(nameof(PlatformFee.ContractId));
        b.HasIndex(x => new { x.ContractId, x.Kind, x.Reference }).IsUnique()
            .HasFilter($"\"Progress\" <> {(int)FeeStatus.Cancelled}");
    }

    public void Configure(EntityTypeBuilder<SupportRequest> b) =>
        b.Ref<Contract>(nameof(SupportRequest.ContractId))
            .Ref<Company>(nameof(SupportRequest.FromCompanyId))
            .Ref<Company>(nameof(SupportRequest.ToCompanyId));

    public void Configure(EntityTypeBuilder<Secondment> b) =>
        b.Ref<EconomicContract>(nameof(Secondment.ContractId))
            .Ref<ExchangeItem>(nameof(Secondment.ItemId))
            .Ref<Company>(nameof(Secondment.FromCompanyId))
            .Ref<Company>(nameof(Secondment.ToCompanyId))
            .Ref<User>(nameof(Secondment.UserId))
            .Ref<CompanyProject>(nameof(Secondment.CompanyProjectId));

    public void Configure(EntityTypeBuilder<StudentNomination> b) =>
        b.Ref<PartnershipContract>(nameof(StudentNomination.ContractId))
            .Ref<School>(nameof(StudentNomination.SchoolId))
            .Ref<Company>(nameof(StudentNomination.CompanyId))
            .Ref<User>(nameof(StudentNomination.StudentUserId))
            .Ref<User>(nameof(StudentNomination.AdviserUserId))
            .Ref<JobApplication>(nameof(StudentNomination.ApplicationId));
}
