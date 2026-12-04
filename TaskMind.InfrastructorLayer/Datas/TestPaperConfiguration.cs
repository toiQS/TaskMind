using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.Datas;

public sealed class TestPaperConfiguration :
    IEntityTypeConfiguration<TestPaper>,
    IEntityTypeConfiguration<TestQuestion>
{
    public void Configure(EntityTypeBuilder<TestPaper> builder)
    {
        builder.HasMany(item => item.Questions)
            .WithOne()
            .HasForeignKey("TestPaperId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Questions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    public void Configure(EntityTypeBuilder<TestQuestion> builder)
    {
        builder.ToTable("TestQuestions");
        builder.Ignore(item => item.Options);
        builder.Property(item => item.Prompt).IsRequired();
        builder.Property(item => item.Option0).IsRequired();
        builder.Property(item => item.Option1).IsRequired();
        builder.Property(item => item.Option2).IsRequired();
        builder.Property(item => item.Option3).IsRequired();
    }
}
