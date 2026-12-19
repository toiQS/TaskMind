using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Features.Administration;
using TaskMind.ApplicationLayer.Features.Communication;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class AdminManagementWorkflowTests
{
    private ApplicationLayerTestDbContext _db = null!;

    [TestInitialize]
    public void Initialize()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase($"TaskMind.AdminManagement.{Guid.NewGuid()}")
            .Options;
        _db = new ApplicationLayerTestDbContext(options);
    }

    [TestCleanup]
    public void Cleanup() => _db.Dispose();

    [TestMethod]
    public async Task AdminAccountList_FiltersAndPagesPersistedAccounts()
    {
        var admin = CreateAdmin("admin@example.com");
        var user = User.CreateUser("123456789012", "person@example.com", "password-hash").Data!;
        user.Verify();
        await _db.Admins.AddAsync(admin);
        await _db.Users.AddAsync(user);
        await _db.SaveChangesAsync();

        var handler = new ListAdminAccountsHandler(_db, new TestSessionProvider(admin.Id));
        var result = await handler.Handle(
            new ListAdminAccountsQuery("User", "Active", "person@example.com", 1, 10),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual(1, result.Data!.TotalCount);
        Assert.AreEqual(user.Id, result.Data.Items.Single().Id);
    }

    [TestMethod]
    public async Task AdminAccountUpdate_ChangesStatusAndRecordsReason()
    {
        var admin = CreateAdmin("admin@example.com");
        var target = CreateAdmin("target@example.com");
        await _db.Admins.AddRangeAsync(admin, target);
        await _db.SaveChangesAsync();

        var handler = new UpdateAdminAccountHandler(_db, new TestSessionProvider(admin.Id));
        var result = await handler.Handle(
            new UpdateAdminAccountCommand(target.Id,
                new AdminAccountUpdateRequest("Blocked", Array.Empty<string>(), "Policy violation")),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual(EntityStatus.Blocked.ToString(), result.Data!.Status);
        Assert.AreEqual("Account", (await _db.AuditLogs.SingleAsync()).EntityType);
        StringAssert.Contains((await _db.AuditLogs.SingleAsync()).Action, "Policy violation");
    }

    [TestMethod]
    public async Task AdminChatList_SearchesPersistedGroupsWithoutExposingMessages()
    {
        var admin = CreateAdmin("admin@example.com");
        var user = User.CreateUser("123456789012", "person@example.com", "password-hash").Data!;
        user.Verify();
        var chat = Chat.Create([admin.Id, user.Id]).Data!;
        await _db.Admins.AddAsync(admin);
        await _db.Users.AddAsync(user);
        await _db.Chats.AddAsync(chat);
        await _db.SaveChangesAsync();

        var handler = new ListAdminChatGroupsHandler(_db, new TestSessionProvider(admin.Id));
        var result = await handler.Handle(
            new ListAdminChatGroupsQuery("person@example.com", 1, 20), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        var item = result.Data!.Items.Single();
        Assert.AreEqual(chat.Id, item.Id);
        Assert.AreEqual(2, item.Participants.Count);
        Assert.IsNull(item.LastMessageAtUtc);
    }

    [TestMethod]
    public async Task AdminChatDeletion_RequiresReasonAndRecordsModerationAudit()
    {
        var admin = CreateAdmin("admin@example.com");
        var user = User.CreateUser("123456789012", "person@example.com", "password-hash").Data!;
        user.Verify();
        var chat = Chat.Create([admin.Id, user.Id]).Data!;
        await _db.Admins.AddAsync(admin);
        await _db.Users.AddAsync(user);
        await _db.Chats.AddAsync(chat);
        await _db.SaveChangesAsync();

        var handler = new DeleteChatGroupHandler(_db, new TestSessionProvider(admin.Id));
        var invalid = await handler.Handle(
            new DeleteChatGroupCommand(chat.Id, " "), CancellationToken.None);
        var deleted = await handler.Handle(
            new DeleteChatGroupCommand(chat.Id, "Policy violation"), CancellationToken.None);

        Assert.IsTrue(invalid.IsFailed);
        Assert.IsTrue(deleted.IsSuccess, deleted.Message);
        Assert.AreEqual(EntityStatus.Deleted, (await _db.Chats.SingleAsync()).Status);
        StringAssert.Contains((await _db.AuditLogs.SingleAsync()).Action, "Policy violation");
    }

    [TestMethod]
    public async Task AdminOrganizationList_FiltersPersistedOrganizationsByTypeAndStatus()
    {
        var admin = CreateAdmin("admin@example.com");
        var owner = User.CreateUser("123456789012", "owner@example.com", "password-hash").Data!;
        var company = Company.Create("Northwind", "1234567890", "Software",
            "northwind@example.com", "0123456789", owner.Id).Data!;
        await _db.Admins.AddAsync(admin);
        await _db.Users.AddAsync(owner);
        await _db.Companies.AddAsync(company);
        await _db.SaveChangesAsync();

        var handler = new ListAdminOrganizationsHandler(_db, new TestSessionProvider(admin.Id));
        var result = await handler.Handle(
            new ListAdminOrganizationsQuery("Company", "Paused", 1, 10), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual(1, result.Data!.TotalCount);
        Assert.AreEqual("Northwind", result.Data.Items.Single().Name);
        Assert.AreEqual("Company", result.Data.Items.Single().OrganizationType);
    }

    [TestMethod]
    public async Task SchoolManagementAudit_OnlyReturnsRecordsForTheManagedSchool()
    {
        var owner = User.CreateUser("123456789012", "owner@example.com", "password-hash").Data!;
        var school = School.Create("Northwind School", "Software", "school@example.com",
            "0123456789", owner.Id).Data!;
        school.Verify();
        var schoolAdmin = AdminSchool.CreateAdminSchool(
            "234567890123", "school-admin@example.com", "password-hash", school.Id, owner.Id).Data!;
        schoolAdmin.Verify();
        var audit = AuditLog.Record(schoolAdmin.Id, "SchoolUpdated", "School", school.Id).Data!;
        await _db.Users.AddAsync(owner);
        await _db.Schools.AddAsync(school);
        await _db.AdminSchools.AddAsync(schoolAdmin);
        await _db.AuditLogs.AddAsync(audit);
        await _db.SaveChangesAsync();

        var handler = new ListSchoolManagementAuditHandler(_db, new TestSessionProvider(schoolAdmin.Id));
        var result = await handler.Handle(
            new ListSchoolManagementAuditQuery(school.Id, 1, 10), CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual("SchoolUpdated", result.Data!.Items.Single().Action);
        Assert.AreEqual(school.Id, result.Data.Items.Single().EntityId);
    }

    private static Admin CreateAdmin(string email)
    {
        var admin = Admin.Create("123456789012", email, "password-hash").Data!;
        admin.Verify();
        return admin;
    }
}
