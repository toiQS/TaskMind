using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class CompanyAppointmentConfiguration : IEntityTypeConfiguration<CompanyAppointment>
{
    public void Configure(EntityTypeBuilder<CompanyAppointment> builder)
    {
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(appointment => appointment.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(appointment => appointment.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(appointment => new { appointment.CompanyId, appointment.StartsAtUtc });
        builder.Property(appointment => appointment.Title).HasMaxLength(200).IsRequired();
        builder.Property(appointment => appointment.Location).HasMaxLength(500).IsRequired();
        builder.Property(appointment => appointment.Category).HasMaxLength(50).IsRequired();
    }
}
