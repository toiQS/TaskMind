using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.ApplicationLayer.Features.Billing;
using TaskMind.ApplicationLayer.Features.Communication;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.ApplicationLayer.Features.Recruitment;
using TaskMind.ApplicationLayer.Features.Skills;
using TaskMind.Apps.Services;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class ApplicationLayerFlowTests
{
    private ApplicationLayerTestDbContext _db = null!;

    [TestInitialize]
    public void Initialize()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase($"TaskMind.{Guid.NewGuid()}")
            .Options;
        _db = new ApplicationLayerTestDbContext(options);
    }

    [TestCleanup]
    public void Cleanup() => _db.Dispose();

    [TestMethod]
    public async Task Auth_LoginCompanyAdministrator_ReturnsActualOrganizationId()
    {
        const string password = "ValidPassword123";
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 4);
        var owner = User.CreateUser("123456789012", "company-owner@example.com", "owner-hash").Data!;
        owner.Verify();
        var company = Company.Create(
            "TaskMind Company",
            "1234567890",
            "Software",
            "company@example.com",
            "0123456789",
            owner.Id).Data!;
        company.Verify();
        var admin = AdminCompany.CreateAdminCompany(
            "234567890123",
            "company-admin@example.com",
            passwordHash,
            company.Id,
            owner.Id).Data!;
        admin.Verify();

        await _db.Users.AddAsync(owner);
        await _db.Companies.AddAsync(company);
        await _db.AdminCompanies.AddAsync(admin);
        await _db.SaveChangesAsync();

        var handler = new LoginHandler(_db, new StubTokenService(), new TestLoginSelectionTokenService());
        var result = await handler.Handle(
            new LoginCommand("company-admin@example.com", password),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual(company.Id, result.Data!.Authentication!.OrganizationId);
        Assert.AreEqual(admin.Id, result.Data.Authentication.AccountId);
        var apiJson = JsonSerializer.Serialize(
            result.Data.Authentication,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        var clientResponse = JsonSerializer.Deserialize<TaskMindApiClient.LoginResultResponse>(
            apiJson,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.AreEqual(company.Id, clientResponse!.OrganizationId);
    }

    [TestMethod]
    public async Task Auth_LoginSchoolAdministrator_ReturnsActualOrganizationId()
    {
        const string password = "ValidPassword123";
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 4);
        var owner = User.CreateUser("345678901234", "school-owner@example.com", "owner-hash").Data!;
        owner.Verify();
        var school = School.Create(
            "TaskMind School",
            "Education",
            "school@example.com",
            "0123456789",
            owner.Id).Data!;
        school.Verify();
        var admin = AdminSchool.CreateAdminSchool(
            "456789012345",
            "school-admin@example.com",
            passwordHash,
            school.Id,
            owner.Id).Data!;
        admin.Verify();

        await _db.Users.AddAsync(owner);
        await _db.Schools.AddAsync(school);
        await _db.AdminSchools.AddAsync(admin);
        await _db.SaveChangesAsync();

        var handler = new LoginHandler(_db, new StubTokenService(), new TestLoginSelectionTokenService());
        var result = await handler.Handle(
            new LoginCommand("school-admin@example.com", password),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual(school.Id, result.Data!.Authentication!.OrganizationId);
        Assert.AreEqual(admin.Id, result.Data.Authentication.AccountId);
    }

    [TestMethod]
    public async Task Auth_LoginOrganizationMembers_ReturnsAssociatedOrganizationId()
    {
        const string password = "ValidPassword123";
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password, workFactor: 4);
        var owner = User.CreateUser("678901234567", "member-owner@example.com", "owner-hash").Data!;
        owner.Verify();
        var member = User.CreateUser("789012345678", "member-user@example.com", "member-hash").Data!;
        member.Verify();
        var company = Company.Create(
            "TaskMind Company",
            "2345678901",
            "Software",
            "member-company@example.com",
            "0123456789",
            owner.Id).Data!;
        company.Verify();
        var school = School.Create(
            "TaskMind School",
            "Education",
            "member-school@example.com",
            "0123456789",
            owner.Id).Data!;
        school.Verify();
        var staff = Staff.Create(
            "890123456789",
            "staff-member@example.com",
            passwordHash,
            member.Id,
            company.Id).Data!;
        staff.Verify();
        var teacher = Teacher.Create(
            "901234567890",
            "teacher-member@example.com",
            passwordHash,
            member.Id,
            school.Id).Data!;
        teacher.Verify();
        var student = Student.Create(
            "012345678901",
            "student-member@example.com",
            passwordHash,
            member.Id,
            school.Id).Data!;
        student.Verify();

        await _db.Users.AddRangeAsync(owner, member);
        await _db.Companies.AddAsync(company);
        await _db.Schools.AddAsync(school);
        await _db.Staffs.AddAsync(staff);
        await _db.Teachers.AddAsync(teacher);
        await _db.Students.AddAsync(student);
        await _db.SaveChangesAsync();

        var handler = new LoginHandler(_db, new StubTokenService(), new TestLoginSelectionTokenService());
        var staffLogin = await handler.Handle(
            new LoginCommand("staff-member@example.com", password),
            CancellationToken.None);
        var teacherLogin = await handler.Handle(
            new LoginCommand("teacher-member@example.com", password),
            CancellationToken.None);
        var studentLogin = await handler.Handle(
            new LoginCommand("student-member@example.com", password),
            CancellationToken.None);

        Assert.IsTrue(staffLogin.IsSuccess, staffLogin.Message);
        Assert.AreEqual(company.Id, staffLogin.Data!.Authentication!.OrganizationId);
        Assert.IsTrue(teacherLogin.IsSuccess, teacherLogin.Message);
        Assert.AreEqual(school.Id, teacherLogin.Data!.Authentication!.OrganizationId);
        Assert.IsTrue(studentLogin.IsSuccess, studentLogin.Message);
        Assert.AreEqual(school.Id, studentLogin.Data!.Authentication!.OrganizationId);
    }

    [TestMethod]
    public async Task Auth_LoginUser_ReturnsNullOrganizationId()
    {
        const string password = "ValidPassword123";
        var user = User.CreateUser(
            "567890123456",
            "user-login@example.com",
            BCrypt.Net.BCrypt.HashPassword(password, workFactor: 4)).Data!;
        user.Verify();
        await _db.Users.AddAsync(user);
        await _db.SaveChangesAsync();

        var handler = new LoginHandler(_db, new StubTokenService(), new TestLoginSelectionTokenService());
        var result = await handler.Handle(
            new LoginCommand("user-login@example.com", password),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.IsNull(result.Data!.Authentication!.OrganizationId);
    }

    [TestMethod]
    [DataRow(-1, "")]
    [DataRow(0, "Test")]
    [DataRow(30, "   ")]
    public async Task Assessment_Create_WithInvalidInput_ReturnsFailure(
        int duration,
        string title)
    {
        var handler = new CreateTestPaperHandler(
            _db,
            new TestSessionProvider(Guid.NewGuid()));

        var result = await handler.Handle(
            new CreateTestPaperCommand(TestOwnerType.Company, Guid.NewGuid(), title, duration),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task Assessment_Update_WithUnknownPaper_ReturnsNotFound()
    {
        var handler = new UpdateTestPaperHandler(
            _db,
            new TestSessionProvider(Guid.NewGuid()));

        var result = await handler.Handle(
            new UpdateTestPaperCommand(Guid.NewGuid(), "New title", 60),
            CancellationToken.None);

        Assert.IsTrue(result.IsNotFound);
    }

    [TestMethod]
    public async Task Assessment_AddQuestion_WithUnknownPaper_ReturnsNotFound()
    {
        var handler = new AddTestQuestionHandler(
            _db,
            new TestSessionProvider(Guid.NewGuid()));

        var result = await handler.Handle(
            new AddTestQuestionCommand(
                Guid.NewGuid(),
                "Question?",
                new[] { "A", "B", "C", "D" },
                0,
                5m),
            CancellationToken.None);

        Assert.IsTrue(result.IsNotFound);
    }

    [TestMethod]
    [DataRow(0, 10)]
    [DataRow(-1, 10)]
    [DataRow(1, 0)]
    [DataRow(1, -1)]
    [DataRow(1, 101)]
    public async Task Project_List_WithInvalidPaging_ReturnsFailure(int page, int pageSize)
    {
        var handler = new ListProjectsHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new ListProjectsQuery(null, null, null, page, pageSize),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task Project_ListMine_ReturnsOnlyProjectsOwnedByCurrentUser()
    {
        var owner = User.CreateUser(
            "123456789012", "owner@example.com", "password-hash").Data!;
        owner.Verify();
        var otherOwner = User.CreateUser(
            "234567890123", "other-owner@example.com", "password-hash").Data!;
        otherOwner.Verify();
        var ownedProject = Project.Create(
            "My project", "Description", ProjectSourceType.OpenSource, owner.Id).Data!;
        var otherProject = Project.Create(
            "Other project", "Description", ProjectSourceType.OpenSource, otherOwner.Id).Data!;
        await _db.Users.AddRangeAsync(owner, otherOwner);
        await _db.Projects.AddRangeAsync(ownedProject, otherProject);
        await _db.SaveChangesAsync();

        var handler = new ListProjectsHandler(_db, new TestSessionProvider(owner.Id));
        var result = await handler.Handle(
            new ListProjectsQuery("OpenSource", null, null, 1, 100, OnlyOwnedByCurrentUser: true),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual(1, result.Data!.TotalCount);
        Assert.AreEqual(ownedProject.Id, result.Data.Items.Single().Id);
    }

    [TestMethod]
    public async Task Project_ListMine_WithoutSession_ReturnsUnauthorized()
    {
        var handler = new ListProjectsHandler(_db, new TestSessionProvider(null));

        var result = await handler.Handle(
            new ListProjectsQuery("OpenSource", null, null, 1, 100, OnlyOwnedByCurrentUser: true),
            CancellationToken.None);

        Assert.IsTrue(result.IsUnauthorized);
    }

    [TestMethod]
    [DataRow("invalid")]
    [DataRow("")]
    [DataRow("BackedByRemote")]
    public async Task Project_Create_WithInvalidSource_ReturnsFailure(string source)
    {
        var handler = new CreateProjectHandler(
            _db,
            new TestSessionProvider(Guid.NewGuid()));

        var result = await handler.Handle(
            new CreateProjectCommand(
                new ProjectRequest("Project", "Description", source, null)),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task Project_OwnerCanLinkAndUnlinkCourseFromSameSchool()
    {
        var (owner, project, course) = await CreateSchoolProjectAndCourse();
        var handler = new CourseManagementHandlers(_db, new TestSessionProvider(owner.Id));

        var linked = await handler.Handle(
            new LinkCourseCommand(project.Id, course.Id),
            CancellationToken.None);

        Assert.IsTrue(linked.IsSuccess, linked.Message);
        var linkedProject = await _db.Projects
            .Include(item => item.Courses)
            .SingleAsync(item => item.Id == project.Id);
        Assert.AreEqual(course.Id, linkedProject.Courses.Single().CourseId);

        var duplicate = await handler.Handle(
            new LinkCourseCommand(project.Id, course.Id),
            CancellationToken.None);
        Assert.IsTrue(duplicate.IsFailed);

        var otherSchool = School.Create(
            "Other School",
            "Training",
            "other-school@example.com",
            "0987654321",
            owner.Id).Data!;
        otherSchool.Verify();
        await _db.Schools.AddAsync(otherSchool);
        var otherTeacher = Teacher.Create(
            "345678901234",
            "other-teacher@example.com",
            "password-hash",
            owner.Id,
            otherSchool.Id).Data!;
        await _db.Teachers.AddAsync(otherTeacher);
        var foreignCourse = Course.Create("Foreign Course", otherTeacher, otherSchool).Data!;
        await _db.Courses.AddAsync(foreignCourse);
        await _db.SaveChangesAsync();
        var crossSchoolLink = await handler.Handle(
            new LinkCourseCommand(project.Id, foreignCourse.Id),
            CancellationToken.None);
        Assert.IsTrue(crossSchoolLink.IsFailed);

        var unlinked = await handler.Handle(
            new UnlinkCourseCommand(project.Id, course.Id),
            CancellationToken.None);
        Assert.IsTrue(unlinked.IsSuccess, unlinked.Message);
        Assert.IsEmpty(linkedProject.Courses);
    }

    [TestMethod]
    public async Task Project_NonManagerCannotLinkCourse()
    {
        var (_, project, course) = await CreateSchoolProjectAndCourse();
        var otherUser = User.CreateUser(
            "987654321098", "other@example.com", "password-hash").Data!;
        otherUser.Verify();
        await _db.Users.AddAsync(otherUser);
        await _db.SaveChangesAsync();
        var handler = new CourseManagementHandlers(_db, new TestSessionProvider(otherUser.Id));

        var result = await handler.Handle(
            new LinkCourseCommand(project.Id, course.Id),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
    }

    private async Task<(User Owner, Project Project, Course Course)> CreateSchoolProjectAndCourse()
    {
        var owner = User.CreateUser(
            "123456789012", "school-owner@example.com", "password-hash").Data!;
        owner.Verify();
        await _db.Users.AddAsync(owner);

        var school = School.Create(
            "TaskMind School",
            "Training",
            "school@example.com",
            "0123456789",
            owner.Id).Data!;
        school.Verify();
        await _db.Schools.AddAsync(school);

        var teacher = Teacher.Create(
            "234567890123",
            "teacher@example.com",
            "password-hash",
            owner.Id,
            school.Id).Data!;
        teacher.Verify();
        await _db.Teachers.AddAsync(teacher);

        var project = Project.Create(
            "School Project",
            "Description",
            ProjectSourceType.School,
            owner.Id,
            school.Id).Data!;
        await _db.Projects.AddAsync(project);

        var course = Course.Create("Course", teacher, school).Data!;
        await _db.Courses.AddAsync(course);
        await _db.SaveChangesAsync();
        return (owner, project, course);
    }

    [TestMethod]
    public async Task Organization_RequestCompany_WithMissingUser_ReturnsForbidden()
    {
        var handler = new RequestCompanyRegistrationHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new RequestCompanyRegistrationCommand(
                new CompanyRegistrationDto(
                    "Acme",
                    "0123456789",
                    "IT",
                    "company@example.com",
                    "0123456789",
                    new OrganizationAddressDto("1 Street", "Hanoi", "Vietnam"))),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
    }

    [TestMethod]
    public async Task Organization_RequestSchool_WithMissingUser_ReturnsForbidden()
    {
        var handler = new RequestSchoolRegistrationHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new RequestSchoolRegistrationCommand(
                new SchoolRegistrationDto(
                    "TaskMind School",
                    "Training",
                    "school@example.com",
                    "0123456789",
                    new OrganizationAddressDto("1 Street", "Hanoi", "Vietnam"))),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
    }

    [TestMethod]
    public async Task Organization_UpdateCompany_OriginalCompanyAdmin_CanUpdateDetails()
    {
        var (company, initialAdmin) = await CreateCompanyWithAdmin();
        var handler = new UpdateCompanyHandler(_db, new TestSessionProvider(initialAdmin.Id));

        var result = await handler.Handle(
            new UpdateCompanyCommand(company.Id, new OrganizationUpdateDto(
                "Acme Updated",
                "Software",
                "updated@example.com",
                "0123456789",
                new OrganizationAddressDto("2 Street", "Hanoi", "Vietnam"))),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual("Acme Updated", (await _db.Companies.SingleAsync(item => item.Id == company.Id)).CompanyName);
    }

    [TestMethod]
    public async Task Organization_UpdateCompany_AdditionalCompanyAdmin_IsForbidden()
    {
        var (company, _) = await CreateCompanyWithAdmin();
        var addedUser = User.CreateUser("234567890123", "added@example.com", "password-hash").Data!;
        await _db.Users.AddAsync(addedUser);
        var addedAdmin = AdminCompany.CreateAdminCompany(
            "234567890123", "added@example.com", "password-hash", company.Id, addedUser.Id).Data!;
        addedAdmin.Verify();
        await _db.AdminCompanies.AddAsync(addedAdmin);
        await _db.SaveChangesAsync();

        var handler = new UpdateCompanyHandler(_db, new TestSessionProvider(addedAdmin.Id));
        var result = await handler.Handle(
            new UpdateCompanyCommand(company.Id, new OrganizationUpdateDto(
                "Unauthorized Update",
                "Software",
                "updated@example.com",
                "0123456789",
                new OrganizationAddressDto("2 Street", "Hanoi", "Vietnam"))),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
        Assert.AreEqual("Acme", (await _db.Companies.SingleAsync(item => item.Id == company.Id)).CompanyName);
    }

    private async Task<(TaskMind.DomainLayer.TaskMind.Domain.Entities.Company Company, AdminCompany Admin)>
        CreateCompanyWithAdmin()
    {
        var owner = User.CreateUser("123456789012", "owner@example.com", "password-hash").Data!;
        await _db.Users.AddAsync(owner);
        var company = TaskMind.DomainLayer.TaskMind.Domain.Entities.Company.Create(
            "Acme",
            "0123456789",
            "Software",
            "company@example.com",
            "0123456789",
            owner.Id,
            new TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues.Address("1 Street", "Hanoi", "Vietnam")).Data!;
        company.Verify();
        await _db.Companies.AddAsync(company);
        var admin = AdminCompany.CreateAdminCompany(
            "123456789012", "owner@example.com", "password-hash", company.Id, owner.Id).Data!;
        admin.Verify();
        await _db.AdminCompanies.AddAsync(admin);
        await _db.SaveChangesAsync();
        return (company, admin);
    }

    [TestMethod]
    [DataRow(0, 10)]
    [DataRow(-1, 10)]
    [DataRow(1, 0)]
    [DataRow(1, 101)]
    public async Task Billing_ListContracts_WithInvalidPaging_ReturnsFailure(
        int page,
        int pageSize)
    {
        var handler = new ListExchangeContractsHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new ListExchangeContractsQuery(Guid.NewGuid(), page, pageSize),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task Billing_CreateContract_WithInvalidCurrency_ReturnsFailure()
    {
        var handler = new CreateExchangeContractHandler(
            _db,
            new TestSessionProvider(Guid.NewGuid()));

        var result = await handler.Handle(
            new CreateExchangeContractCommand(
                Guid.NewGuid(),
                new CreateExchangeContractRequest(
                    Guid.NewGuid(),
                    100m,
                    "BankTransfer",
                    5m,
                    "US")),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task Skill_CreateByAdmin_WithMissingSession_ReturnsForbidden()
    {
        var handler = new CreateSkillByAdminHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new CreateSkillByAdminCommand(
                new SkillProposalRequest("C#", "Technology")),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
    }

    [TestMethod]
    public async Task Chat_CreateGroup_WithMissingSession_ReturnsForbidden()
    {
        var handler = new CreateChatGroupHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new CreateChatGroupCommand(new[] { Guid.NewGuid() }),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
    }

    [TestMethod]
    [DataRow(0, 10)]
    [DataRow(-1, 10)]
    [DataRow(1, 0)]
    [DataRow(1, 101)]
    public async Task Recruitment_ListJobPostings_WithInvalidPaging_ReturnsFailure(
        int page,
        int pageSize)
    {
        var handler = new ListCompanyJobPostingsHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new ListCompanyJobPostingsQuery(Guid.NewGuid(), null, page, pageSize),
            CancellationToken.None);

        Assert.IsTrue(result.IsFailed);
    }

    [TestMethod]
    public async Task Recruitment_CreatePosting_WithMissingOwner_ReturnsForbidden()
    {
        var handler = new CreateJobPostingHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new CreateJobPostingCommand(
                Guid.NewGuid(),
                new JobPostingRequest("Backend Developer", Array.Empty<Guid>())),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
    }

    [TestMethod]
    public async Task Recruitment_AdminGrantsAndRevokesStaffPermission_ControlsApplicationAccess()
    {
        var (company, admin, staff) = await SeedRecruitmentCompanyAsync();
        var session = new TestSessionProvider(staff.Id);
        var listHandler = new ListCompanyJobApplicationsHandler(_db, session);

        var denied = await listHandler.Handle(
            new ListCompanyJobApplicationsQuery(company.Id, null, 1, 20),
            CancellationToken.None);
        Assert.IsTrue(denied.IsForbidden);

        var grantHandler = new SetStaffRecruitmentPermissionHandler(
            _db, new TestSessionProvider(admin.Id));
        var granted = await grantHandler.Handle(
            new SetStaffRecruitmentPermissionCommand(company.Id, staff.Id, true),
            CancellationToken.None);
        Assert.IsTrue(granted.IsSuccess, granted.Message);

        var access = await new GetRecruitmentAccessHandler(_db, session).Handle(
            new GetRecruitmentAccessQuery(),
            CancellationToken.None);
        Assert.IsTrue(access.IsSuccess);
        Assert.AreEqual(company.Id, access.Data!.CompanyId);
        Assert.IsTrue(access.Data.CanManageRecruitment);
        Assert.IsTrue((await listHandler.Handle(
            new ListCompanyJobApplicationsQuery(company.Id, null, 1, 20),
            CancellationToken.None)).IsSuccess);

        var revoked = await grantHandler.Handle(
            new SetStaffRecruitmentPermissionCommand(company.Id, staff.Id, false),
            CancellationToken.None);
        Assert.IsTrue(revoked.IsSuccess, revoked.Message);
        Assert.IsFalse(staff.CanManageRecruitment);
        Assert.IsTrue((await listHandler.Handle(
            new ListCompanyJobApplicationsQuery(company.Id, null, 1, 20),
            CancellationToken.None)).IsForbidden);
    }

    [TestMethod]
    public async Task Recruitment_AdminCannotGrantPermissionAcrossCompanies()
    {
        var (company, _, staff) = await SeedRecruitmentCompanyAsync();
        var otherOwner = User.CreateUser("567890123456", "other-owner@example.com", "owner-hash").Data!;
        otherOwner.Verify();
        var otherCompany = Company.Create(
            "Other Company", "9876543210", "Software", "other-company@example.com",
            "0123456789", otherOwner.Id).Data!;
        otherCompany.Verify();
        var otherAdmin = AdminCompany.CreateAdminCompany(
            "678901234567", "other-admin@example.com", "admin-hash",
            otherCompany.Id, otherOwner.Id).Data!;
        otherAdmin.Verify();
        await _db.Users.AddAsync(otherOwner);
        await _db.Companies.AddAsync(otherCompany);
        await _db.AdminCompanies.AddAsync(otherAdmin);
        await _db.SaveChangesAsync();

        var result = await new SetStaffRecruitmentPermissionHandler(
                _db, new TestSessionProvider(otherAdmin.Id))
            .Handle(
                new SetStaffRecruitmentPermissionCommand(company.Id, staff.Id, true),
                CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
        Assert.IsFalse(staff.CanManageRecruitment);
    }

    [TestMethod]
    public async Task Logout_WithUnknownAccount_ReturnsNotFound()
    {
        var handler = new LogoutHandler(
            _db);

        var result = await handler.Handle(
            new LogoutCommand(Guid.NewGuid()),
            CancellationToken.None);

        Assert.IsTrue(result.IsNotFound);
    }

    private sealed class StubTokenService : IAuthenticationTokenService
    {
        public AuthenticationTokenPair CreateTokenPair(
            Guid accountId,
            string email,
            AccountRole role) =>
            new("access", DateTimeOffset.UtcNow.AddMinutes(15),
                "refresh", DateTimeOffset.UtcNow.AddDays(7));

        public string CreateOpaqueToken() => "opaque";
        public string HashToken(string token) => $"hash:{token}";
    }

    private async Task<(Company Company, AdminCompany Admin, Staff Staff)> SeedRecruitmentCompanyAsync()
    {
        var owner = User.CreateUser("789012345678", "recruitment-owner@example.com", "owner-hash").Data!;
        owner.Verify();
        var company = Company.Create(
            "Recruitment Company", "1234509876", "Software", "recruitment-company@example.com",
            "0123456789", owner.Id).Data!;
        company.Verify();
        var admin = AdminCompany.CreateAdminCompany(
            "890123456789", "recruitment-admin@example.com", "admin-hash",
            company.Id, owner.Id).Data!;
        admin.Verify();
        var linkedUser = User.CreateUser(
            "901234567890", "recruiter@example.com", "user-hash").Data!;
        linkedUser.Verify();
        var staff = Staff.Create(
            "012345678901", "recruiter-account@example.com", "staff-hash",
            linkedUser.Id, company.Id).Data!;
        staff.Verify();

        await _db.Users.AddAsync(owner);
        await _db.Users.AddAsync(linkedUser);
        await _db.Companies.AddAsync(company);
        await _db.AdminCompanies.AddAsync(admin);
        await _db.Staffs.AddAsync(staff);
        await _db.SaveChangesAsync();
        return (company, admin, staff);
    }

    private sealed class TestLoginSelectionTokenService : ILoginSelectionTokenService
    {
        public string Create(Guid userId, IReadOnlyCollection<AccountRole> roles) => "selection-token";

        public bool TryValidate(string token, out LoginSelection selection)
        {
            selection = new LoginSelection(Guid.Empty, Array.Empty<AccountRole>());
            return false;
        }
    }
}
