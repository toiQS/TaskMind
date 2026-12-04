using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.Datas;

public sealed class CourseOfferingConfiguration : IEntityTypeConfiguration<CourseOffering>
{
    public void Configure(EntityTypeBuilder<CourseOffering> builder)
    {
        builder.ToTable("CourseOfferings");
        builder.HasIndex(item => new { item.SchoolId, item.TeacherId });
        builder.HasOne<Course>().WithMany().HasForeignKey(item => item.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<School>().WithMany().HasForeignKey(item => item.SchoolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Teacher>().WithMany().HasForeignKey(item => item.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.OwnsMany(item => item.Enrollments, enrollment =>
        {
            enrollment.ToTable("CourseOfferingEnrollments");
            enrollment.WithOwner().HasForeignKey(item => item.CourseOfferingId);
            enrollment.HasKey(item => item.Id);
            enrollment.HasIndex(item => new { item.CourseOfferingId, item.StudentId }).IsUnique();
            enrollment.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Navigation(item => item.Enrollments).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class ServicePackageConfiguration : IEntityTypeConfiguration<ServicePackage>
{
    public void Configure(EntityTypeBuilder<ServicePackage> builder)
    {
        builder.ToTable("ServicePackages");
        builder.OwnsOne(item => item.Price);
        builder.OwnsMany(item => item.Benefits, benefits =>
        {
            benefits.ToTable("ServicePackageBenefits");
            benefits.WithOwner().HasForeignKey("ServicePackageId");
            benefits.HasKey(item => item.Id);
            benefits.Property(item => item.Description).IsRequired();
        });
        builder.Navigation(item => item.Benefits).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class SchoolProjectTopicConfiguration : IEntityTypeConfiguration<SchoolProjectTopic>
{
    public void Configure(EntityTypeBuilder<SchoolProjectTopic> builder)
    {
        builder.ToTable("SchoolProjectTopics");
        builder.HasOne<School>().WithMany().HasForeignKey(item => item.SchoolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Course>().WithMany().HasForeignKey(item => item.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Teacher>().WithMany().HasForeignKey(item => item.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.OwnsMany(item => item.Teams, team =>
        {
            team.ToTable("SchoolProjectTeams");
            team.WithOwner().HasForeignKey(item => item.TopicId);
            team.HasKey(item => item.Id);
            team.OwnsMany(item => item.Members, member =>
            {
                member.ToTable("SchoolProjectTeamMembers");
                member.WithOwner().HasForeignKey("SchoolProjectTeamId");
                member.HasKey(item => item.Id);
                member.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            team.Navigation(item => item.Members).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(item => item.Teams).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class StudentNominationConfiguration : IEntityTypeConfiguration<StudentNomination>
{
    public void Configure(EntityTypeBuilder<StudentNomination> builder)
    {
        builder.ToTable("StudentNominations");
        builder.HasOne<School>().WithMany().HasForeignKey(item => item.SchoolId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(item => item.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Teacher>().WithMany().HasForeignKey(item => item.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.TargetCompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Account>().WithMany().HasForeignKey(item => item.CreatedByAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class CompanyCollaborationRequestConfiguration :
    IEntityTypeConfiguration<CompanyCollaborationRequest>
{
    public void Configure(EntityTypeBuilder<CompanyCollaborationRequest> builder)
    {
        builder.ToTable("CompanyCollaborationRequests");
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.SenderCompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Company>().WithMany().HasForeignKey(item => item.RecipientCompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Project>().WithMany().HasForeignKey(item => item.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
