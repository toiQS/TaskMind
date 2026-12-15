using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.InfrastructorLayer.Datas;

public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasMany(item => item.Members)
            .WithOne()
            .HasForeignKey("ProjectId")
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(item => item.Milestones)
            .WithOne()
            .HasForeignKey(item => item.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Milestones).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(item => item.Courses)
            .WithOne()
            .HasForeignKey(item => item.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(item => item.Courses).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class ProjectCourseConfiguration : IEntityTypeConfiguration<ProjectCourse>
{
    public void Configure(EntityTypeBuilder<ProjectCourse> builder)
    {
        builder.ToTable("ProjectCourses");
        builder.HasKey(item => new { item.ProjectId, item.CourseId });
        builder.HasOne<Course>().WithMany()
            .HasForeignKey(item => item.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        builder.ToTable("ProjectMembers");
        builder.HasOne<Account>().WithMany()
            .HasForeignKey(item => item.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex("ProjectId", nameof(ProjectMember.AccountId))
            .IsUnique()
            .HasFilter("\"LeftAt\" IS NULL")
            .HasDatabaseName("IX_ProjectMembers_ActiveProject_Account");
    }
}

public sealed class ExchangeInvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.HasIndex(item => item.SourceRefId)
            .IsUnique()
            .HasFilter("\"SourceType\" = 0")
            .HasDatabaseName("IX_Invoices_ExchangeFee_SourceRefId");
    }
}

public sealed class ProjectRepositoryConfiguration : IEntityTypeConfiguration<ProjectRepository>
{
    public void Configure(EntityTypeBuilder<ProjectRepository> builder)
    {
        builder.ToTable("ProjectRepositories");
        builder.Property(item => item.StorageRootRef).IsRequired();
        builder.HasOne<Project>().WithMany().HasForeignKey(item => item.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.OwnsMany(item => item.Environments, environment =>
        {
            environment.ToTable("ProjectEnvironments");
            environment.WithOwner().HasForeignKey("RepositoryId");
            environment.HasKey(item => item.Id);
            environment.HasIndex("RepositoryId", nameof(ProjectEnvironment.Environment)).IsUnique();
            environment.Property(item => item.CurrentRevisionId).IsConcurrencyToken();
            environment.HasOne<ProjectRevision>().WithMany()
                .HasForeignKey(item => item.CurrentRevisionId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Environments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class StorageFileConfiguration : IEntityTypeConfiguration<StorageFile>
{
    public void Configure(EntityTypeBuilder<StorageFile> builder)
    {
        builder.ToTable("StorageFiles");
        builder.Property(item => item.LocalFileId).HasMaxLength(2048).IsRequired();
        builder.Property(item => item.StorageObjectRef).HasMaxLength(2048).IsRequired();
        builder.Property(item => item.Path).HasMaxLength(2048).IsRequired();
        builder.Property(item => item.OldFileId).HasMaxLength(2048);
        builder.Property(item => item.Version).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(2000).HasDefaultValue(string.Empty);
        builder.Property(item => item.Environment).HasDefaultValue(ProjectEnvironmentType.Dev);
        builder.Property(item => item.IsHidden).IsConcurrencyToken();
        builder.HasOne<ProjectRepository>().WithMany().HasForeignKey(item => item.RepositoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(item => item.UploadedByAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(item => new
            {
                item.RepositoryId, item.Environment, item.LocalFileId, item.Version
            })
            .IsUnique();
        builder.HasIndex(item => new { item.RepositoryId, item.Environment, item.LocalFileId })
            .IsUnique()
            .HasFilter("\"IsHidden\" = FALSE")
            .HasDatabaseName("IX_StorageFiles_CurrentVersion");
    }
}

public sealed class ProjectRevisionConfiguration : IEntityTypeConfiguration<ProjectRevision>
{
    public void Configure(EntityTypeBuilder<ProjectRevision> builder)
    {
        builder.ToTable("ProjectRevisions");
        builder.Property(item => item.ManifestHash).IsRequired();
        builder.Property(item => item.Message).IsRequired();
        builder.HasOne<ProjectRepository>().WithMany().HasForeignKey(item => item.RepositoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Project>().WithMany().HasForeignKey(item => item.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProjectRevision>().WithMany().HasForeignKey(item => item.ParentRevisionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(item => item.AuthorAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(item => item.RedactedByAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.OwnsMany(item => item.Files, file =>
        {
            file.ToTable("RevisionFileEntries");
            file.WithOwner().HasForeignKey("RevisionId");
            file.HasKey(item => item.Id);
            file.Property(item => item.Path).IsRequired();
            file.Property(item => item.StorageObjectRef).IsRequired();
            file.Property(item => item.ContentHash).IsRequired();
            file.HasIndex("RevisionId", nameof(RevisionFileEntry.Path)).IsUnique();
        });
        builder.OwnsMany(item => item.Reviews, review =>
        {
            review.ToTable("RevisionReviews");
            review.WithOwner().HasForeignKey(item => item.RevisionId);
            review.HasKey(item => item.Id);
            review.HasIndex(item => new { item.RevisionId, item.ReviewerAccountId }).IsUnique();
            review.HasOne<Account>().WithMany().HasForeignKey(item => item.ReviewerAccountId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Files).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(item => item.Reviews).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class LocalProjectWorkspaceConfiguration : IEntityTypeConfiguration<LocalProjectWorkspace>
{
    public void Configure(EntityTypeBuilder<LocalProjectWorkspace> builder)
    {
        builder.ToTable("LocalProjectWorkspaces");
        builder.HasOne<ProjectRepository>().WithMany().HasForeignKey(item => item.RepositoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProjectRevision>().WithMany().HasForeignKey(item => item.BaseRevisionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(item => item.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class RevisionPromotionConfiguration : IEntityTypeConfiguration<RevisionPromotion>
{
    public void Configure(EntityTypeBuilder<RevisionPromotion> builder)
    {
        builder.ToTable("RevisionPromotions");
        builder.HasOne<ProjectRepository>().WithMany().HasForeignKey(item => item.RepositoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProjectRevision>().WithMany().HasForeignKey(item => item.RevisionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(item => item.ResponsibleAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
