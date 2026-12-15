using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class StorageFileVersionTests
{
    [TestMethod]
    public void CreateNextVersion_HidesPreviousAndLinksItsStorageId()
    {
        var repositoryId = Guid.NewGuid();
        var first = StorageFile.CreateNextVersion(
            Array.Empty<StorageFile>(), "local-file", "storage-v1", "src/file.cs", "1", repositoryId);
        Assert.IsTrue(first.IsSuccess);

        var second = StorageFile.CreateNextVersion(
            new[] { first.Data }, "local-file", "storage-v2", "src/file.cs", "2", repositoryId);

        Assert.IsTrue(second.IsSuccess);
        Assert.IsTrue(first.Data.IsHidden);
        Assert.AreEqual("storage-v1", second.Data.OldFileId);
        Assert.IsFalse(second.Data.IsHidden);
    }

    [TestMethod]
    public void CreateNextVersion_DuplicateVersionDoesNotHideCurrentVersion()
    {
        var repositoryId = Guid.NewGuid();
        var first = StorageFile.CreateNextVersion(
            Array.Empty<StorageFile>(), "local-file", "storage-v1", "src/file.cs", "1", repositoryId);
        var second = StorageFile.CreateNextVersion(
            new[] { first.Data }, "local-file", "storage-v2", "src/file.cs", "2", repositoryId);

        var duplicate = StorageFile.CreateNextVersion(
            new[] { first.Data, second.Data },
            "local-file",
            "storage-v3",
            "src/file.cs",
            "1",
            repositoryId);

        Assert.IsFalse(duplicate.IsSuccess);
        Assert.IsTrue(first.Data.IsHidden);
        Assert.IsFalse(second.Data.IsHidden);
    }

    [TestMethod]
    public async Task SaveVersion_ArchivesPreviousAndListsHistory()
    {
        var owner = User.CreateUser("123456789012", "owner@example.com", "password-hash").Data!;
        owner.Verify();
        var project = Project.Create(
            "Project", "Description", ProjectSourceType.OpenSource, owner.Id).Data!;
        var repository = ProjectRepository.Create(
            project.Id, ProjectStorageProvider.Local, "root").Data!;
        await using var db = CreateDbContext();
        await db.Users.AddAsync(owner);
        await db.Projects.AddAsync(project);
        await db.ProjectRepositories.AddAsync(repository);
        await db.SaveChangesAsync();

        var session = new TestSessionProvider(owner.Id);
        var saveHandler = new SaveStorageFileVersionHandler(db, session);
        var first = await saveHandler.Handle(
            new SaveStorageFileVersionCommand(
                project.Id, "local-file",
                new SaveStorageFileVersionRequest("storage-v1", "src/file.cs", "1")),
            CancellationToken.None);
        var second = await saveHandler.Handle(
            new SaveStorageFileVersionCommand(
                project.Id, "local-file",
                new SaveStorageFileVersionRequest("storage-v2", "src/file.cs", "2")),
            CancellationToken.None);

        Assert.IsTrue(first.IsSuccess, first.Message);
        Assert.IsTrue(second.IsSuccess, second.Message);
        Assert.IsTrue(second.Data!.IsCurrent);
        Assert.AreEqual(first.Data!.FileId, second.Data.OldFileId);

        var history = await new ListStorageFileVersionsHandler(db, session).Handle(
            new ListStorageFileVersionsQuery(project.Id, "local-file"),
            CancellationToken.None);
        Assert.IsTrue(history.IsSuccess, history.Message);
        var versions = history.Data!;
        Assert.HasCount(2, versions);
        Assert.AreEqual("2", versions.First().Version);
        Assert.IsTrue(versions.First().IsCurrent);
        Assert.IsFalse(versions.Last().IsCurrent);
    }

    private static ApplicationLayerTestDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase($"TaskMind.StorageFiles.{Guid.NewGuid()}")
            .Options;
        return new ApplicationLayerTestDbContext(options);
    }
}
