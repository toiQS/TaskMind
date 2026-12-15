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
        var uploaderId = Guid.NewGuid();
        var first = StorageFile.CreateNextVersion(
            Array.Empty<StorageFile>(),
            "storage-v1", "src/file.cs", "v1", "Initial upload",
            ProjectEnvironmentType.Dev, uploaderId, repositoryId);
        Assert.IsTrue(first.IsSuccess);

        var second = StorageFile.CreateNextVersion(
            new[] { first.Data },
            "storage-v2", "src/file.cs", "v2", "Update",
            ProjectEnvironmentType.Dev, uploaderId, repositoryId);

        Assert.IsTrue(second.IsSuccess);
        Assert.IsTrue(first.Data.IsHidden);
        Assert.AreEqual("storage-v1", second.Data.OldFileId);
        Assert.AreEqual(first.Data.LocalFileId, second.Data.LocalFileId);
        Assert.IsFalse(second.Data.IsHidden);
    }

    [TestMethod]
    public void CreateNextVersion_DuplicateVersionDoesNotHideCurrentVersion()
    {
        var repositoryId = Guid.NewGuid();
        var uploaderId = Guid.NewGuid();
        var first = StorageFile.CreateNextVersion(
            Array.Empty<StorageFile>(),
            "storage-v1", "src/file.cs", "v1", "Initial upload",
            ProjectEnvironmentType.Dev, uploaderId, repositoryId);
        var second = StorageFile.CreateNextVersion(
            new[] { first.Data },
            "storage-v2", "src/file.cs", "v2", "Update",
            ProjectEnvironmentType.Dev, uploaderId, repositoryId);

        var duplicate = StorageFile.CreateNextVersion(
            new[] { first.Data, second.Data },
            "storage-v3",
            "src/file.cs",
            "V1",
            "Duplicate",
            ProjectEnvironmentType.Dev,
            uploaderId,
            repositoryId);

        Assert.IsFalse(duplicate.IsSuccess);
        Assert.IsTrue(first.Data.IsHidden);
        Assert.IsFalse(second.Data.IsHidden);
    }

    [TestMethod]
    public void CreateNextVersion_KeepsEnvironmentHistoriesSeparate()
    {
        var repositoryId = Guid.NewGuid();
        var uploaderId = Guid.NewGuid();
        var devVersion = StorageFile.CreateNextVersion(
            Array.Empty<StorageFile>(),
            "dev-object",
            "src/file.cs",
            "v1",
            "Development",
            ProjectEnvironmentType.Dev,
            uploaderId,
            repositoryId).Data!;

        var productVersion = StorageFile.CreateNextVersion(
            new[] { devVersion },
            "product-object",
            "src/file.cs",
            "v1",
            "Production",
            ProjectEnvironmentType.Product,
            uploaderId,
            repositoryId);

        Assert.IsTrue(productVersion.IsSuccess);
        Assert.IsFalse(devVersion.IsHidden);
        Assert.IsNull(productVersion.Data!.OldFileId);
    }

    [TestMethod]
    public async Task SaveVersion_ArchivesPreviousAndListsEnvironmentHistory()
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
                project.Id,
                "Development",
                new SaveStorageFileVersionRequest(
                    "src/file.cs", "storage-v1", "v1", "Initial upload")),
            CancellationToken.None);
        var second = await saveHandler.Handle(
            new SaveStorageFileVersionCommand(
                project.Id,
                "dev",
                new SaveStorageFileVersionRequest(
                    "SRC/file.cs", "storage-v2", "v2", "Update")),
            CancellationToken.None);
        var productVersion = await saveHandler.Handle(
            new SaveStorageFileVersionCommand(
                project.Id,
                "Production",
                new SaveStorageFileVersionRequest(
                    "src/file.cs", "storage-product-v1", "v1", "Release")),
            CancellationToken.None);

        Assert.IsTrue(first.IsSuccess, first.Message);
        Assert.IsTrue(second.IsSuccess, second.Message);
        Assert.IsTrue(productVersion.IsSuccess, productVersion.Message);
        var secondVersion = second.Data!;
        Assert.IsFalse(secondVersion.IsHidden);
        Assert.AreEqual("file.cs", secondVersion.FileName);
        Assert.AreEqual("Update", secondVersion.Description);
        Assert.IsNull(secondVersion.Content);
        Assert.AreEqual("storage-v2", secondVersion.StorageObjectId);

        var history = await new ListStorageFileVersionsHandler(db, session).Handle(
            new ListStorageFileVersionsQuery(project.Id, "Development", 1, 100),
            CancellationToken.None);
        Assert.IsTrue(history.IsSuccess, history.Message);
        var versions = history.Data!.Items;
        Assert.HasCount(2, versions);
        Assert.AreEqual("v2", versions.First().Version);
        Assert.IsFalse(versions.First().IsHidden);
        Assert.IsTrue(versions.Last().IsHidden);

        var productHistory = await new ListStorageFileVersionsHandler(db, session).Handle(
            new ListStorageFileVersionsQuery(project.Id, "prod", 1, 100),
            CancellationToken.None);
        Assert.IsTrue(productHistory.IsSuccess, productHistory.Message);
        Assert.HasCount(1, productHistory.Data!.Items);

        var emptyHistory = await new ListStorageFileVersionsHandler(db, session).Handle(
            new ListStorageFileVersionsQuery(project.Id, "test", 1, 100),
            CancellationToken.None);
        Assert.IsTrue(emptyHistory.IsSuccess, emptyHistory.Message);
        Assert.AreEqual(0, emptyHistory.Data!.TotalCount);
    }

    private static ApplicationLayerTestDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase($"TaskMind.StorageFiles.{Guid.NewGuid()}")
            .Options;
        return new ApplicationLayerTestDbContext(options);
    }
}
