using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MediatR;
using System.Text.RegularExpressions;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.ApplicationLayer.Features.Administration;
using TaskMind.ApplicationLayer.Features.Billing;
using TaskMind.ApplicationLayer.Features.Communication;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Models.Companies;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.ApplicationLayer.Models.Organizations;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.ApplicationLayer.Features.Recruitment;
using TaskMind.ApplicationLayer.Features.Skills;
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
    public async Task Organization_AssignStaffDepartmentRole_RequiresCompanyAdministrator()
    {
        var handler = new AssignStaffDepartmentRoleHandler(
            _db,
            new TestSessionProvider(null));

        var result = await handler.Handle(
            new AssignStaffDepartmentRoleCommand(
                Guid.NewGuid(),
                Guid.NewGuid(),
                StaffDepartmentRole.ProjectManagement),
            CancellationToken.None);

        Assert.IsTrue(result.IsForbidden);
    }

    [TestMethod]
    public async Task Organization_AssignStaffDepartmentRole_CompanyAdminAssignsHrAndGrantsRecruitmentAccess()
    {
        var (company, admin) = await CreateCompanyWithAdmin();
        var user = User.CreateUser("234567890123", "staff@example.com", "password-hash").Data!;
        await _db.Users.AddAsync(user);
        var staff = Staff.Create(
            "234567890123",
            "staff@example.com",
            "password-hash",
            user.Id,
            company.Id).Data!;
        staff.Verify();
        await _db.Staffs.AddAsync(staff);
        await _db.SaveChangesAsync();

        var handler = new AssignStaffDepartmentRoleHandler(
            _db,
            new TestSessionProvider(admin.Id));

        var result = await handler.Handle(
            new AssignStaffDepartmentRoleCommand(
                company.Id,
                staff.Id,
                StaffDepartmentRole.HumanResources),
            CancellationToken.None);

        Assert.IsTrue(result.IsSuccess, result.Message);
        Assert.AreEqual(StaffDepartmentRole.HumanResources, staff.DepartmentRole);
        Assert.IsTrue(staff.CanManageRecruitment);
    }

    [TestMethod]
    public void AddTaskMindApplication_RegistersFeatureHandlers()
    {
        var services = new ServiceCollection();

        services.AddTaskMindApplication();

        Assert.IsTrue(services.Any(descriptor =>
            descriptor.ServiceType ==
            typeof(IRequestHandler<CreateTestPaperCommand, ServiceResult<TestPaperDto>>)));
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
    public async Task Assessment_PlatformPaperRequiresAdminAndAppearsInAvailableLists()
    {
        var admin = Admin.Create("890123456789", "platform-admin@example.com", "hash").Data!;
        admin.Verify();
        await _db.Admins.AddAsync(admin);
        await _db.SaveChangesAsync();
        var dueAt = DateTimeOffset.UtcNow.AddDays(1);
        var create = await new CreateTestPaperHandler(_db, new TestSessionProvider(admin.Id))
            .Handle(new CreateTestPaperCommand(TestOwnerType.Platform, Guid.Empty,
                "Platform paper", 60, "Instructions", "Safety", dueAt), CancellationToken.None);
        Assert.IsTrue(create.IsSuccess, create.Message);
        Assert.AreEqual("Safety", create.Data!.Category);
        Assert.AreEqual("Instructions", create.Data.Description);
        Assert.AreEqual(dueAt, create.Data.DueAtUtc);

        var platformList = await new ListPlatformTestPapersHandler(
                _db, new TestSessionProvider(admin.Id))
            .Handle(new ListPlatformTestPapersQuery("Active"), CancellationToken.None);
        var available = await new ListAvailableTestPapersHandler(_db)
            .Handle(new ListAvailableTestPapersQuery(Category: "Safety"), CancellationToken.None);
        Assert.IsTrue(platformList.IsSuccess, platformList.Message);
        Assert.IsTrue(available.IsSuccess, available.Message);
        Assert.AreEqual(create.Data.Id, platformList.Data!.Items.Single().Id);
        Assert.AreEqual(create.Data.Id, available.Data!.Items.Single().Id);

        var user = User.CreateUser("901234567890", "learner@example.com", "hash").Data!;
        user.Verify();
        await _db.Users.AddAsync(user);
        await _db.SaveChangesAsync();
        var denied = await new CreateTestPaperHandler(_db, new TestSessionProvider(user.Id))
            .Handle(new CreateTestPaperCommand(TestOwnerType.Platform, Guid.Empty,
                "Not allowed", 30), CancellationToken.None);
        Assert.IsTrue(denied.IsForbidden);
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
    public async Task ProjectTask_CreateAndUpdate_RequiresProjectLeadAndActiveAssignees()
    {
        var owner = User.CreateUser("234567890123", "project-owner@example.com", "hash").Data!;
        owner.Verify();
        await _db.Users.AddAsync(owner);
        var project = Project.Create("Task API", "", ProjectSourceType.OpenSource, owner.Id).Data!;
        await _db.Projects.AddAsync(project);
        await _db.SaveChangesAsync();

        var handlers = new ManageProjectTaskHandlers(_db, new TestSessionProvider(owner.Id));
        var created = await handlers.Handle(new CreateProjectTaskCommand(project.Id,
            new TaskMind.ApplicationLayer.Models.Projects.ProjectTaskRequest(
                "First task", "Description", owner.Id, new DateOnly(2027, 1, 1), "InProgress")),
            CancellationToken.None);

        Assert.IsTrue(created.IsSuccess, created.Message);
        Assert.AreEqual("InProgress", created.Data!.Status);
        var updated = await handlers.Handle(new UpdateProjectTaskCommand(project.Id, created.Data.Id,
            new TaskMind.ApplicationLayer.Models.Projects.ProjectTaskRequest(
                "Updated task", "", null, null, "Completed")),
            CancellationToken.None);
        Assert.IsTrue(updated.IsSuccess, updated.Message);
        Assert.AreEqual("Completed", updated.Data!.Status);

        var outsider = User.CreateUser("345678901234", "outsider@example.com", "hash").Data!;
        outsider.Verify();
        await _db.Users.AddAsync(outsider);
        await _db.SaveChangesAsync();
        var invalidAssignee = await handlers.Handle(new CreateProjectTaskCommand(project.Id,
            new TaskMind.ApplicationLayer.Models.Projects.ProjectTaskRequest(
                "Invalid assignment", "", outsider.Id, null, "Pending")),
            CancellationToken.None);
        Assert.IsTrue(invalidAssignee.IsFailed);
    }

    [TestMethod]
    public async Task ProjectEnvironment_ManageCommandsConfigureFixedEnvironmentMetadata()
    {
        var owner = User.CreateUser("456789012345", "environment-owner@example.com", "hash").Data!;
        owner.Verify();
        await _db.Users.AddAsync(owner);
        var project = Project.Create("Environment API", "", ProjectSourceType.OpenSource, owner.Id).Data!;
        await _db.Projects.AddAsync(project);
        var repository = ProjectRepository.Create(project.Id, ProjectStorageProvider.Local, "root").Data!;
        await _db.ProjectRepositories.AddAsync(repository);
        await _db.SaveChangesAsync();

        var handlers = new ManageProjectEnvironmentHandlers(_db, new TestSessionProvider(owner.Id));
        var created = await handlers.Handle(new CreateProjectEnvironmentCommand(project.Id,
            new TaskMind.ApplicationLayer.Models.Projects.ProjectEnvironmentRequest(
                "Dev", "src/api", "main")), CancellationToken.None);

        Assert.IsTrue(created.IsSuccess, created.Message);
        Assert.AreEqual("src/api", created.Data!.RepositoryPath);
        Assert.AreEqual("main", created.Data.Branch);
        var updated = await handlers.Handle(new UpdateProjectEnvironmentCommand(
            project.Id, created.Data.Id,
            new TaskMind.ApplicationLayer.Models.Projects.ProjectEnvironmentRequest(
                "Dev", "src/server", "release")),
            CancellationToken.None);
        Assert.IsTrue(updated.IsSuccess, updated.Message);
        Assert.AreEqual("release", updated.Data!.Branch);

        var removed = await handlers.Handle(
            new DeleteProjectEnvironmentCommand(project.Id, created.Data.Id), CancellationToken.None);
        Assert.IsTrue(removed.IsSuccess, removed.Message);
        Assert.IsFalse(repository.GetEnvironment(ProjectEnvironmentType.Dev)!.IsConfigured);
    }

    [TestMethod]
    public async Task ProjectInvitation_SendsTokenAndAddsOnlyTheInvitedAccount()
    {
        var owner = User.CreateUser("567890123456", "invite-owner@example.com", "hash").Data!;
        owner.Verify();
        var invited = User.CreateUser("678901234567", "invitee@example.com", "hash").Data!;
        invited.Verify();
        await _db.Users.AddRangeAsync(owner, invited);
        var project = Project.Create("Invitation API", "", ProjectSourceType.OpenSource, owner.Id).Data!;
        await _db.Projects.AddAsync(project);
        await _db.SaveChangesAsync();

        var emailSender = new RecordingEmailSender();
        var handlers = new ProjectInvitationHandlers(_db, new TestSessionProvider(owner.Id), emailSender);
        var invitation = await handlers.Handle(new InviteProjectCollaboratorCommand(project.Id,
            new TaskMind.ApplicationLayer.Models.Projects.ProjectInvitationRequest(
                invited.Profile.Email, "Developer", "Join this project")),
            CancellationToken.None);
        var match = Regex.Match(emailSender.LastBody, "<p><strong>([A-F0-9]{64})</strong></p>$");
        Assert.IsTrue(invitation.IsSuccess, invitation.Message);
        Assert.IsTrue(match.Success);

        _db.ChangeTracker.Clear();
        var accepted = await new ProjectInvitationHandlers(
                _db, new TestSessionProvider(invited.Id), emailSender)
            .Handle(new AcceptProjectInvitationCommand(match.Groups[1].Value), CancellationToken.None);
        Assert.IsTrue(accepted.IsSuccess, accepted.Message);
        Assert.AreEqual(invited.Id, accepted.Data!.UserId);
        Assert.IsTrue(await _db.ProjectMembers.AnyAsync(item =>
            EF.Property<Guid>(item, "ProjectId") == project.Id &&
            item.AccountId == invited.Id && item.LeftAt == null));
    }

    [TestMethod]
    public async Task ProjectRevision_SubmitUsesWorkspaceMetadataAndCanBeReadBack()
    {
        var owner = User.CreateUser("789012345678", "revision-owner@example.com", "hash").Data!;
        owner.Verify();
        await _db.Users.AddAsync(owner);
        var project = Project.Create("Revision API", "", ProjectSourceType.OpenSource, owner.Id).Data!;
        await _db.Projects.AddAsync(project);
        var repository = ProjectRepository.Create(project.Id, ProjectStorageProvider.Local, "root").Data!;
        await _db.ProjectRepositories.AddAsync(repository);
        var workspace = LocalProjectWorkspace.Create(
            repository.Id, owner.Id, "dev machine", ProjectEnvironmentType.Dev, null).Data!;
        await _db.LocalProjectWorkspaces.AddAsync(workspace);
        await _db.SaveChangesAsync();

        var pushed = await new PushProjectRevisionHandler(_db, new TestSessionProvider(owner.Id))
            .Handle(new PushProjectRevisionCommand(project.Id,
                new PushProjectRevisionRequest(workspace.Id, null, "Initial snapshot",
                    [new RevisionFileEntryInput("src/app.cs", "storage-object-1",
                        new string('A', 64), 100)])),
                CancellationToken.None);
        Assert.IsTrue(pushed.IsSuccess, pushed.Message);

        var loaded = await new GetProjectRevisionHandler(_db, new TestSessionProvider(owner.Id))
            .Handle(new GetProjectRevisionQuery(project.Id, pushed.Data!), CancellationToken.None);
        Assert.IsTrue(loaded.IsSuccess, loaded.Message);
        Assert.AreEqual("Initial snapshot", loaded.Data!.Message);
        Assert.AreEqual(owner.Id, loaded.Data.AuthorAccountId);
        Assert.AreEqual("src/app.cs", loaded.Data.Files.Single().Path);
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

    [TestMethod]
    public async Task CompanyFinancialEntry_IsPersistedAndIncludedInReport()
    {
        var (company, admin) = await CreateCompanyWithAdmin();
        var occurredAt = DateTimeOffset.UtcNow;
        var handler = new CreateCompanyFinancialEntryHandler(_db, new TestSessionProvider(admin.Id));
        var created = await handler.Handle(new CreateCompanyFinancialEntryCommand(company.Id,
            new CreateCompanyFinancialEntryRequest(FinancialEntryType.Expense, "Operations",
                "Cloud hosting", 125m, "VND", occurredAt)), CancellationToken.None);

        Assert.IsTrue(created.IsSuccess, created.Message);
        Assert.AreEqual(1, await _db.CompanyFinancialEntries.CountAsync());
        var reportHandler = new GetCompanyFinancialReportHandler(_db, new TestSessionProvider(admin.Id));
        var reportDate = DateOnly.FromDateTime(occurredAt.UtcDateTime);
        var report = await reportHandler.Handle(new GetCompanyFinancialReportQuery(
            company.Id, reportDate, reportDate, "Operations"), CancellationToken.None);

        Assert.IsTrue(report.IsSuccess, report.Message);
        Assert.AreEqual(-125m, report.Data!.Total);
        Assert.AreEqual("Cloud hosting", report.Data.Rows.Single().Label);
    }

    [TestMethod]
    public async Task CompanyAppointment_IsPersistedAndListedForItsCompany()
    {
        var (company, admin) = await CreateCompanyWithAdmin();
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var handler = new CreateCompanyAppointmentHandler(_db, new TestSessionProvider(admin.Id));
        var created = await handler.Handle(new CreateCompanyAppointmentCommand(company.Id,
            new ScheduleEntryRequest("Interview", startsAt, startsAt.AddHours(1), "Online", "Interview", null)),
            CancellationToken.None);

        Assert.IsTrue(created.IsSuccess, created.Message);
        Assert.AreEqual(1, await _db.ScheduleEntries.CountAsync());
        var listHandler = new ListCompanyAppointmentsHandler(_db, new TestSessionProvider(admin.Id));
        var day = DateOnly.FromDateTime(startsAt.UtcDateTime);
        var appointments = await listHandler.Handle(
            new ListCompanyAppointmentsQuery(company.Id, day, day), CancellationToken.None);

        Assert.IsTrue(appointments.IsSuccess, appointments.Message);
        Assert.AreEqual(created.Data!.Id, appointments.Data!.Items.Single().Id);
    }

    [TestMethod]
    public async Task CompanyProject_PmCanCreateAndManageProjectsButHrCannotCreate()
    {
        var (company, admin) = await CreateCompanyWithAdmin();
        var pm = await CreateStaffForCompany(company.Id, StaffDepartmentRole.ProjectManagement);
        var hr = await CreateStaffForCompany(company.Id, StaffDepartmentRole.HumanResources);
        var project = Project.Create(
            "Existing project", "Company work", ProjectSourceType.Company, admin.Id, company.Id).Data!;
        await _db.Projects.AddAsync(project);
        await _db.SaveChangesAsync();

        var createHandler = new CreateProjectHandler(_db, new TestSessionProvider(pm.Id));
        var created = await createHandler.Handle(new CreateProjectCommand(
            new ProjectRequest("PM project", "Managed by PM", "Company", company.Id)), CancellationToken.None);
        var updateHandler = new UpdateProjectHandler(_db, new TestSessionProvider(pm.Id));
        var updated = await updateHandler.Handle(
            new UpdateProjectCommand(project.Id, "Updated by PM", "Updated description"),
            CancellationToken.None);
        var hrCreateHandler = new CreateProjectHandler(_db, new TestSessionProvider(hr.Id));
        var hrCreated = await hrCreateHandler.Handle(new CreateProjectCommand(
            new ProjectRequest("HR project", "Not allowed", "Company", company.Id)), CancellationToken.None);

        Assert.IsTrue(created.IsSuccess, created.Message);
        Assert.IsTrue(updated.IsSuccess, updated.Message);
        Assert.IsTrue(hrCreated.IsForbidden);
    }

    [TestMethod]
    public async Task CompanyHrCanManageStaffAndCompanyNominations()
    {
        var (company, _) = await CreateCompanyWithAdmin();
        var hr = await CreateStaffForCompany(company.Id, StaffDepartmentRole.HumanResources);
        var employee = await CreateStaffForCompany(company.Id, StaffDepartmentRole.Employee);

        var staffHandler = new ListCompanyStaffHandler(_db, new TestSessionProvider(hr.Id));
        var staff = await staffHandler.Handle(
            new ListCompanyStaffQuery(company.Id, null, 1, 20), CancellationToken.None);
        var deactivateHandler = new DeactivateOrganizationMemberHandler(
            _db, new TestSessionProvider(hr.Id));
        var deactivated = await deactivateHandler.Handle(
            new DeactivateOrganizationMemberCommand(company.Id, employee.Id, "Staff"),
            CancellationToken.None);
        var nominationHandlers = new StudentNominationHandlers(_db, new TestSessionProvider(hr.Id));
        var nominations = await nominationHandlers.Handle(
            new ListCompanyStudentNominationsQuery(company.Id), CancellationToken.None);
        var missingDecision = await nominationHandlers.Handle(
            new DecideStudentNominationCommand(
                company.Id,
                Guid.NewGuid(),
                new DecideStudentNominationRequest("InterviewInvited", null)),
            CancellationToken.None);

        Assert.IsTrue(staff.IsSuccess, staff.Message);
        Assert.IsTrue(deactivated.IsSuccess, deactivated.Message);
        Assert.IsFalse(employee.IsActive);
        Assert.IsTrue(nominations.IsSuccess, nominations.Message);
        Assert.IsTrue(missingDecision.IsNotFound);
    }

    [TestMethod]
    public async Task StaffAppointmentAccessIsRoleScopedAndStatusCanOnlyChangeOnce()
    {
        var (company, _) = await CreateCompanyWithAdmin();
        var pm = await CreateStaffForCompany(company.Id, StaffDepartmentRole.ProjectManagement);
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var createHandler = new CreateCompanyAppointmentHandler(_db, new TestSessionProvider(pm.Id));
        var appointment = await createHandler.Handle(
            new CreateCompanyAppointmentCommand(company.Id,
                new ScheduleEntryRequest("Project sync", startsAt, startsAt.AddHours(1),
                    "Online", "Appointment", null)),
            CancellationToken.None);
        var interview = await createHandler.Handle(
            new CreateCompanyAppointmentCommand(company.Id,
                new ScheduleEntryRequest("Interview", startsAt, startsAt.AddHours(1),
                    "Online", "Interview", null)),
            CancellationToken.None);
        var listHandler = new ListCompanyAppointmentsHandler(_db, new TestSessionProvider(pm.Id));
        var listed = await listHandler.Handle(
            new ListCompanyAppointmentsQuery(company.Id, null, null), CancellationToken.None);
        var statusHandler = new UpdateCompanyAppointmentStatusHandler(
            _db, new TestSessionProvider(pm.Id));
        var completed = await statusHandler.Handle(
            new UpdateCompanyAppointmentStatusCommand(
                company.Id, appointment.Data!.Id,
                new CompanyAppointmentStatusRequest { Status = "Completed" }),
            CancellationToken.None);
        var changedAgain = await statusHandler.Handle(
            new UpdateCompanyAppointmentStatusCommand(
                company.Id, appointment.Data.Id,
                new CompanyAppointmentStatusRequest { Status = "Cancelled" }),
            CancellationToken.None);

        Assert.IsTrue(appointment.IsSuccess, appointment.Message);
        Assert.IsTrue(interview.IsForbidden || interview.IsFailed);
        Assert.IsTrue(listed.IsSuccess, listed.Message);
        Assert.AreEqual(1, listed.Data!.Items.Count);
        Assert.AreEqual("Completed", completed.Data!.Status);
        Assert.IsTrue(changedAgain.IsFailed);
    }

    [TestMethod]
    public async Task CompanyHrCanOnlyManageInterviewAppointments()
    {
        var (company, _) = await CreateCompanyWithAdmin();
        var hr = await CreateStaffForCompany(company.Id, StaffDepartmentRole.HumanResources);
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var createHandler = new CreateCompanyAppointmentHandler(_db, new TestSessionProvider(hr.Id));
        var interview = await createHandler.Handle(
            new CreateCompanyAppointmentCommand(company.Id,
                new ScheduleEntryRequest("Candidate interview", startsAt, startsAt.AddHours(1),
                    "Online", "Interview", null)),
            CancellationToken.None);
        var projectAppointment = await createHandler.Handle(
            new CreateCompanyAppointmentCommand(company.Id,
                new ScheduleEntryRequest("Project sync", startsAt, startsAt.AddHours(1),
                    "Online", "Appointment", null)),
            CancellationToken.None);
        var listHandler = new ListCompanyAppointmentsHandler(_db, new TestSessionProvider(hr.Id));
        var listed = await listHandler.Handle(
            new ListCompanyAppointmentsQuery(company.Id, null, null), CancellationToken.None);

        Assert.IsTrue(interview.IsSuccess, interview.Message);
        Assert.IsTrue(projectAppointment.IsFailed);
        Assert.IsTrue(listed.IsSuccess, listed.Message);
        Assert.AreEqual("Interview", listed.Data!.Items.Single().Category);
    }

    [TestMethod]
    public async Task RestrictedAccountCanSubmitAppealWithCredentialsWithoutAnActiveSession()
    {
        const string password = "appeal-password-123";
        var user = User.CreateUser(
            "123456789012",
            $"appeal-{Guid.NewGuid():N}@example.com",
            BCrypt.Net.BCrypt.HashPassword(password)).Data!;
        Assert.IsTrue(user.Verify().IsSuccess);
        user.UpdateStatus(EntityStatus.Blocked);
        await _db.Users.AddAsync(user);
        await _db.SaveChangesAsync();

        var handler = new AccountAccessAppealHandlers(_db, new TestSessionProvider(null));
        var submitted = await handler.Handle(
            new SubmitRestrictedAccountAccessAppealCommand(
                new SubmitRestrictedAccountAccessAppealRequest
                {
                    Email = user.Profile.Email,
                    Password = password,
                    Reason = "Please review the account restriction."
                }),
            CancellationToken.None);
        var invalidCredentials = await handler.Handle(
            new SubmitRestrictedAccountAccessAppealCommand(
                new SubmitRestrictedAccountAccessAppealRequest
                {
                    Email = user.Profile.Email,
                    Password = "incorrect-password",
                    Reason = "Please review the account restriction."
                }),
            CancellationToken.None);
        var status = await handler.Handle(
            new GetRestrictedAccountAccessAppealQuery(
                submitted.Data!.Id,
                new AccountAccessAppealCredentialRequest
                {
                    Email = user.Profile.Email,
                    Password = password
                }),
            CancellationToken.None);

        Assert.IsTrue(submitted.IsSuccess, submitted.Message);
        Assert.AreEqual(user.Id, submitted.Data!.SubjectAccountId);
        Assert.IsTrue(invalidCredentials.IsUnauthorized);
        Assert.IsTrue(status.IsSuccess, status.Message);
        Assert.AreEqual("Pending", status.Data!.Status);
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

    private async Task<Staff> CreateStaffForCompany(Guid companyId, StaffDepartmentRole role)
    {
        var email = $"staff-{Guid.NewGuid():N}@example.com";
        var user = User.CreateUser("234567890123", email, "password-hash").Data!;
        await _db.Users.AddAsync(user);
        var staff = Staff.Create(
            "234567890123", email, "password-hash", user.Id, companyId).Data!;
        Assert.IsTrue(staff.Verify().IsSuccess);
        Assert.IsTrue(staff.AssignDepartmentRole(role).IsSuccess);
        await _db.Staffs.AddAsync(staff);
        await _db.SaveChangesAsync();
        return staff;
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

    private sealed class RecordingEmailSender : IEmailSender
    {
        public string LastBody { get; private set; } = string.Empty;

        public Task<bool> SendAsync(
            string to, string subject, string htmlBody,
            CancellationToken cancellationToken = default)
        {
            LastBody = htmlBody;
            return Task.FromResult(true);
        }
    }
}
