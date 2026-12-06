using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.Testing;

[TestClass]
public sealed class EntityRelationshipTests
{
    [TestMethod]
    public void RelationalCollectionsExposeForeignKeysToTheirReferencedEntities()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        using var db = new ApplicationLayerTestDbContext(options);
        var model = db.Model;

        AssertCollectionForeignKeys<Chat.ChatMember>(model, typeof(Account), typeof(Chat));
        AssertCollectionForeignKeys<CourseStudent>(model, typeof(Student), typeof(Course));
        AssertCollectionForeignKeys<JobPosting.JobPostingSkill>(model, typeof(Skill), typeof(JobPosting));
        AssertCollectionForeignKeys<ProjectCourse>(model, typeof(Course), typeof(Project));
        AssertCollectionForeignKeys<Skill.RelatedSkill>(model, typeof(Skill), typeof(Skill));
        var relatedSkillType = model.FindEntityType(typeof(Skill.RelatedSkill));
        Assert.IsNotNull(relatedSkillType);
        Assert.IsFalse(relatedSkillType.GetForeignKeys().Any(foreignKey => foreignKey.IsOwnership));
        AssertCollectionForeignKeys<SkillEndorsement>(model, typeof(Account), typeof(UserSkillRecord));
        AssertForeignKey<AdminCompany>(model, nameof(AdminCompany.LinkedUserId), typeof(User));
        AssertForeignKey<Staff>(model, nameof(Staff.CompanyId), typeof(Company));
        AssertForeignKey<Student>(model, nameof(Student.LinkedUserId), typeof(User));
        AssertForeignKey<Course>(model, nameof(Course.TeacherId), typeof(Teacher));
        AssertForeignKey<AuditTrail>(model, nameof(AuditTrail.UserId), typeof(Account));
        AssertForeignKey<ProjectRevision>(model, nameof(ProjectRevision.AuthorAccountId), typeof(Account));
        AssertForeignKey<SubmissionAnswer>(model, nameof(SubmissionAnswer.QuestionId), typeof(TestQuestion));
        AssertForeignKey<TestQuestion>(model, "TestPaperId", typeof(TestPaper));
    }

    [TestMethod]
    public void DemoSeedAccountEmailQueriesTranslateForPostgreSql()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseNpgsql("Host=localhost;Database=TaskMind")
            .Options;
        using var db = new ApplicationLayerTestDbContext(options);
        var demoEmails = new[] { "admin@taskmind.test" };

        _ = db.Users
            .Where(account => demoEmails.Contains(account.Profile.Email))
            .Select(account => account.Profile.Email)
            .ToQueryString();
    }

    private static void AssertCollectionForeignKeys<TRelated>(
        Microsoft.EntityFrameworkCore.Metadata.IModel model,
        Type referencedType,
        Type ownerType)
    {
        var entityType = model.FindEntityType(typeof(TRelated));
        Assert.IsNotNull(entityType);
        Assert.IsTrue(entityType.GetForeignKeys().Any(foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == referencedType));
        Assert.IsTrue(entityType.GetForeignKeys().Any(foreignKey =>
            foreignKey.PrincipalEntityType.ClrType == ownerType));
    }

    private static void AssertForeignKey<TEntity>(
        Microsoft.EntityFrameworkCore.Metadata.IModel model,
        string propertyName,
        Type principalType)
    {
        var entityType = model.FindEntityType(typeof(TEntity));
        Assert.IsNotNull(entityType);
        Assert.IsTrue(entityType.GetForeignKeys().Any(foreignKey =>
            foreignKey.Properties.Any(property => property.Name == propertyName) &&
            foreignKey.PrincipalEntityType.ClrType == principalType));
    }
}
