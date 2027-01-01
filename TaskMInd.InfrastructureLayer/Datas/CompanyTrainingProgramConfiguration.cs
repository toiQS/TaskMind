using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;

namespace TaskMInd.InfrastructureLayer.Datas;

public sealed class CompanyTrainingProgramConfiguration : IEntityTypeConfiguration<CompanyTrainingProgram>
{
    public void Configure(EntityTypeBuilder<CompanyTrainingProgram> builder)
    {
        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(program => program.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(program => program.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(program => program.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(program => program.AssignedStaffId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(program => program.Tasks)
            .WithOne()
            .HasForeignKey(task => task.ProgramId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(program => new { program.CompanyId, program.Progress, program.CreateAt });
        builder.Property(program => program.Title).HasMaxLength(200).IsRequired();
        builder.Property(program => program.Topic).HasMaxLength(200).IsRequired();
        builder.Property(program => program.Requirements).HasMaxLength(4000).IsRequired();
        builder.Property(program => program.ReviewNote).HasMaxLength(500);
    }
}

public sealed class CompanyTrainingProgramTaskConfiguration
    : IEntityTypeConfiguration<CompanyTrainingProgramTask>
{
    public void Configure(EntityTypeBuilder<CompanyTrainingProgramTask> builder)
    {
        builder.HasOne<CompanyProject>()
            .WithMany()
            .HasForeignKey(task => task.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(task => task.Requirement).HasMaxLength(1000).IsRequired();
    }
}
