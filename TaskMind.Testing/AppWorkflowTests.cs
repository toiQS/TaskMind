using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Features.Billing;
using TaskMind.ApplicationLayer.Features.Courses;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class AppWorkflowTests
{
    private ApplicationLayerTestDbContext _db = null!;

    [TestInitialize]
    public void Initialize()
    {
        var options = new DbContextOptionsBuilder<ApplicationLayerTestDbContext>()
            .UseInMemoryDatabase($"TaskMind.Workflows.{Guid.NewGuid()}")
            .Options;
        _db = new ApplicationLayerTestDbContext(options);
    }

    [TestCleanup]
    public void Cleanup() => _db.Dispose();

    [TestMethod]
    public async Task Admin_CanCreateAndListServicePackages()
    {
        var admin = Admin.Create("123456789012", "admin@example.com", "password-hash").Data!;
        admin.Verify();
        await _db.Admins.AddAsync(admin);
        await _db.SaveChangesAsync();
        var handler = new ServicePackageHandlers(_db, new TestSessionProvider(admin.Id));

        var created = await handler.Handle(
            new CreateServicePackageCommand(new CreateServicePackageRequest(
                "PKG-GROWTH", "Growth", "Company", 1490000m, "Monthly",
                ["Advanced project management"])),
            CancellationToken.None);
        var updated = await handler.Handle(
            new UpdateServicePackageCommand(created.Data!, new UpdateServicePackageRequest(
                "Growth Plus", "Company", 1790000m, "Quarterly",
                ["Advanced project management", "Priority support"])),
            CancellationToken.None);
        var listed = await handler.Handle(new ListServicePackagesQuery(), CancellationToken.None);

        Assert.IsTrue(created.IsSuccess, created.Message);
        Assert.IsTrue(updated.IsSuccess, updated.Message);
        Assert.IsTrue(listed.IsSuccess, listed.Message);
        Assert.AreEqual("PKG-GROWTH", listed.Data!.Items.Single().PackageCode);
        Assert.AreEqual("Growth Plus", listed.Data.Items.Single().Name);
        Assert.HasCount(2, listed.Data.Items.Single().Benefits);
    }

    [TestMethod]
    public async Task CourseOffering_RejectsConflictsAndEnforcesRegistrationCapacity()
    {
        var owner = User.CreateUser("234567890123", "owner@example.com", "password-hash").Data!;
        var school = School.Create(
            "TaskMind School", "Software", "school@example.com", "0123456789", owner.Id).Data!;
        school.Verify();
        var schoolAdmin = AdminSchool.CreateAdminSchool(
            "345678901234", "school-admin@example.com", "password-hash", school.Id, owner.Id).Data!;
        schoolAdmin.Verify();
        var teacher = Teacher.Create(
            "456789012345", "teacher@example.com", "password-hash", owner.Id, school.Id).Data!;
        teacher.Verify();
        var course = Course.Create("Software Development", teacher, school).Data!;
        var secondCourse = Course.Create("Database Design", teacher, school).Data!;
        await _db.Users.AddAsync(owner);
        await _db.Schools.AddAsync(school);
        await _db.AdminSchools.AddAsync(schoolAdmin);
        await _db.Teachers.AddAsync(teacher);
        await _db.Courses.AddRangeAsync(course, secondCourse);
        await _db.SaveChangesAsync();

        var adminSession = new TestSessionProvider(schoolAdmin.Id);
        var handler = new CourseOfferingHandlers(_db, adminSession);
        var created = await handler.Handle(
            new CreateCourseOfferingCommand(school.Id, new CourseOfferingRequest(
                course.Id, teacher.Id, "Monday", "09:00", "10:00", "Room 1", 1)),
            CancellationToken.None);
        Assert.IsTrue(created.IsSuccess, created.Message);
        var conflicting = await handler.Handle(
            new CreateCourseOfferingCommand(school.Id, new CourseOfferingRequest(
                secondCourse.Id, teacher.Id, "Monday", "09:30", "10:30", "Room 2", 10)),
            CancellationToken.None);
        Assert.IsTrue(conflicting.IsFailed);

        var opened = await handler.Handle(
            new SetCourseOfferingRegistrationCommand(school.Id, created.Data!, true),
            CancellationToken.None);
        Assert.IsTrue(opened.IsSuccess, opened.Message);
        var student = Student.Create(
            "567890123456", "student@example.com", "password-hash", owner.Id, school.Id).Data!;
        student.Verify();
        await _db.Students.AddAsync(student);
        await _db.SaveChangesAsync();
        var registrationHandler = new CourseOfferingHandlers(
            _db, new TestSessionProvider(student.Id));
        var registered = await registrationHandler.Handle(
            new RegisterCourseOfferingCommand(created.Data!),
            CancellationToken.None);
        Assert.IsTrue(registered.IsSuccess, registered.Message);

        var secondStudent = Student.Create(
            "678901234567", "student2@example.com", "password-hash", owner.Id, school.Id).Data!;
        secondStudent.Verify();
        await _db.Students.AddAsync(secondStudent);
        await _db.SaveChangesAsync();
        var fullRegistrationHandler = new CourseOfferingHandlers(
            _db, new TestSessionProvider(secondStudent.Id));
        var full = await fullRegistrationHandler.Handle(
            new RegisterCourseOfferingCommand(created.Data!),
            CancellationToken.None);

        Assert.IsTrue(full.IsFailed);
        var savedOffering = await _db.CourseOfferings
            .Include(item => item.Enrollments)
            .SingleAsync(item => item.Id == created.Data);
        Assert.HasCount(1, savedOffering.Enrollments);
    }

    [TestMethod]
    public async Task ProjectProgressHandler_PersistsMilestonesAndNewRequirements()
    {
        var owner = User.CreateUser("789012345678", "project-owner@example.com", "password-hash").Data!;
        owner.Verify();
        var project = Project.Create("Project", "", ProjectSourceType.OpenSource, owner.Id).Data!;
        await _db.Users.AddAsync(owner);
        await _db.Projects.AddAsync(project);
        await _db.SaveChangesAsync();
        var handler = new ProjectProgressHandlers(_db, new TestSessionProvider(owner.Id));

        var created = await handler.Handle(
            new CreateProjectMilestoneCommand(project.Id,
                new CreateProjectMilestoneRequest("Release 1", null,
                    [new ProjectMilestoneRequirementRequest("Design", 2)])),
            CancellationToken.None);
        Assert.IsTrue(created.IsSuccess, created.Message);
        var added = await handler.Handle(
            new AddProjectMilestoneRequirementCommand(
                project.Id, created.Data!,
                new AddProjectMilestoneRequirementRequest("Implementation", 3, null, true)),
            CancellationToken.None);

        Assert.IsTrue(added.IsSuccess, added.Message);
        var savedProject = await _db.Projects
            .Include(item => item.Milestones)
            .ThenInclude(item => item.Requirements)
            .SingleAsync(item => item.Id == project.Id);
        Assert.HasCount(2, savedProject.Milestones.Single().Requirements);
        Assert.IsTrue(savedProject.Milestones.Single().Requirements
            .Single(item => item.Title == "Implementation").IsCompleted);
    }

    [TestMethod]
    public async Task StudentNominationHandlers_RequireSchoolForwardingBeforeCompanyDecision()
    {
        var owner = User.CreateUser("890123456789", "school-owner@example.com", "password-hash").Data!;
        owner.Verify();
        var school = School.Create(
            "TaskMind School", "Software", "school-nom@example.com", "0123456789", owner.Id).Data!;
        school.Verify();
        var schoolAdmin = AdminSchool.CreateAdminSchool(
            "901234567890", "school-admin-nom@example.com", "password-hash", school.Id, owner.Id).Data!;
        schoolAdmin.Verify();
        var teacher = Teacher.Create(
            "012345678901", "teacher-nom@example.com", "password-hash", owner.Id, school.Id).Data!;
        teacher.Verify();
        var student = Student.Create(
            "112345678901", "student-nom@example.com", "password-hash", owner.Id, school.Id).Data!;
        student.Verify();
        var course = Course.Create("Backend", teacher, school).Data!;
        Assert.IsTrue(course.AddStudent(student).IsSuccess);
        var company = Company.Create(
            "Acme", "1234567890", "Software", "company-nom@example.com",
            "0987654321", owner.Id).Data!;
        company.Verify();
        var companyAdmin = AdminCompany.CreateAdminCompany(
            "212345678901", "company-admin-nom@example.com", "password-hash",
            company.Id, owner.Id).Data!;
        companyAdmin.Verify();
        await _db.Users.AddAsync(owner);
        await _db.Schools.AddAsync(school);
        await _db.AdminSchools.AddAsync(schoolAdmin);
        await _db.Teachers.AddAsync(teacher);
        await _db.Students.AddAsync(student);
        await _db.Courses.AddAsync(course);
        await _db.Companies.AddAsync(company);
        await _db.AdminCompanies.AddAsync(companyAdmin);
        await _db.SaveChangesAsync();

        var nomination = await new StudentNominationHandlers(
                _db, new TestSessionProvider(teacher.Id))
            .Handle(
                new CreateStudentNominationCommand(school.Id, new CreateStudentNominationRequest(
                    student.Id, null, null, "Teacher", "Backend Developer", ".NET, SQL",
                    "Completed a course project", true)),
                CancellationToken.None);
        Assert.IsTrue(nomination.IsSuccess, nomination.Message);
        var notYetForwarded = await new StudentNominationHandlers(
                _db, new TestSessionProvider(companyAdmin.Id))
            .Handle(
                new DecideStudentNominationCommand(
                    company.Id, nomination.Data!,
                    new DecideStudentNominationRequest("InterviewInvited", null)),
                CancellationToken.None);
        Assert.IsTrue(notYetForwarded.IsNotFound);

        var forwarded = await new StudentNominationHandlers(
                _db, new TestSessionProvider(schoolAdmin.Id))
            .Handle(
                new ForwardStudentNominationCommand(school.Id, nomination.Data!, company.Id),
                CancellationToken.None);
        Assert.IsTrue(forwarded.IsSuccess, forwarded.Message);
        var decision = await new StudentNominationHandlers(
                _db, new TestSessionProvider(companyAdmin.Id))
            .Handle(
                new DecideStudentNominationCommand(
                    company.Id, nomination.Data!,
                    new DecideStudentNominationRequest("InterviewInvited", null)),
                CancellationToken.None);

        Assert.IsTrue(decision.IsSuccess, decision.Message);
    }

    [TestMethod]
    public async Task Student_CanSubmitTeamAndTeacherCanReviewIt()
    {
        var owner = User.CreateUser("312345678901", "topic-owner@example.com", "password-hash").Data!;
        owner.Verify();
        var school = School.Create(
            "Topic School", "Software", "topic-school@example.com", "0123456789", owner.Id).Data!;
        school.Verify();
        var teacher = Teacher.Create(
            "412345678901", "topic-teacher@example.com", "password-hash", owner.Id, school.Id).Data!;
        teacher.Verify();
        var leader = Student.Create(
            "512345678901", "leader@example.com", "password-hash", owner.Id, school.Id).Data!;
        leader.Verify();
        var teammate = Student.Create(
            "612345678901", "teammate@example.com", "password-hash", owner.Id, school.Id).Data!;
        teammate.Verify();
        leader.Profile.UpdatePersonalInfo("Alex", "Leader", null, null);
        var course = Course.Create("Team Projects", teacher, school).Data!;
        Assert.IsTrue(course.AddStudent(leader).IsSuccess);
        Assert.IsTrue(course.AddStudent(teammate).IsSuccess);
        var topic = SchoolProjectTopic.Create(
            course, teacher, "Build an app", "Create a learning app", 2,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))).Data!;
        await _db.Users.AddAsync(owner);
        await _db.Schools.AddAsync(school);
        await _db.Teachers.AddAsync(teacher);
        await _db.Students.AddRangeAsync(leader, teammate);
        await _db.Courses.AddAsync(course);
        await _db.SchoolProjectTopics.AddAsync(topic);
        await _db.SaveChangesAsync();

        var submitted = await new SchoolProjectTopicHandlers(
                _db, new TestSessionProvider(leader.Id))
            .Handle(
                new SubmitSchoolProjectTeamCommand(
                    topic.Id, new SubmitSchoolProjectTeamRequest([leader.Id, teammate.Id])),
                CancellationToken.None);
        Assert.IsTrue(submitted.IsSuccess, submitted.Message);
        var reviewed = await new SchoolProjectTopicHandlers(
                _db, new TestSessionProvider(teacher.Id))
            .Handle(
                new ReviewSchoolProjectTeamCommand(
                    topic.Id, submitted.Data!,
                    new ReviewSchoolProjectTeamRequest("Approved", "Looks good")),
                CancellationToken.None);

        Assert.IsTrue(reviewed.IsSuccess, reviewed.Message);
        var savedTopic = await _db.SchoolProjectTopics
            .Include(item => item.Teams)
            .ThenInclude(item => item.Members)
            .SingleAsync(item => item.Id == topic.Id);
        Assert.AreEqual(ProjectTopicTeamStatus.Approved, savedTopic.Teams.Single().Status);
        Assert.HasCount(2, savedTopic.Teams.Single().Members);
    }

    [TestMethod]
    public async Task CompanyCollaborationRequest_IsVisibleToRecipientAndPendingOnlyDecision()
    {
        var owner = User.CreateUser("712345678901", "collaboration-owner@example.com", "password-hash").Data!;
        var sender = Company.Create(
            "Sender Company", "7123456789", "Software", "sender@example.com",
            "0123456789", owner.Id).Data!;
        sender.Verify();
        var recipient = Company.Create(
            "Recipient Company", "8123456789", "Software", "recipient@example.com",
            "0123456788", owner.Id).Data!;
        recipient.Verify();
        var senderAdmin = AdminCompany.CreateAdminCompany(
            "912345678901", "sender-admin@example.com", "password-hash",
            sender.Id, owner.Id).Data!;
        senderAdmin.Verify();
        var recipientAdmin = AdminCompany.CreateAdminCompany(
            "012345678912", "recipient-admin@example.com", "password-hash",
            recipient.Id, owner.Id).Data!;
        recipientAdmin.Verify();
        await _db.Users.AddAsync(owner);
        await _db.Companies.AddRangeAsync(sender, recipient);
        await _db.AdminCompanies.AddRangeAsync(senderAdmin, recipientAdmin);
        await _db.SaveChangesAsync();

        var created = await new CompanyCollaborationRequestHandlers(
                _db, new TestSessionProvider(senderAdmin.Id))
            .Handle(
                new CreateCompanyCollaborationRequestCommand(recipient.Id,
                    new CreateCompanyCollaborationRequest(
                        null, "ExternalRequest", "Discuss partnership", "Explore a joint project")),
                CancellationToken.None);
        Assert.IsTrue(created.IsSuccess, created.Message);
        var recipientHandler = new CompanyCollaborationRequestHandlers(
            _db, new TestSessionProvider(recipientAdmin.Id));
        var listed = await recipientHandler.Handle(
            new ListCompanyCollaborationRequestsQuery(recipient.Id), CancellationToken.None);
        Assert.IsTrue(listed.IsSuccess, listed.Message);
        Assert.AreEqual("Sender Company", listed.Data!.Items.Single().SenderCompanyName);
        var decided = await recipientHandler.Handle(
            new DecideCompanyCollaborationRequestCommand(
                recipient.Id, created.Data!,
                new DecideCompanyCollaborationRequest("Accepted")),
            CancellationToken.None);
        var repeatedDecision = await recipientHandler.Handle(
            new DecideCompanyCollaborationRequestCommand(
                recipient.Id, created.Data!,
                new DecideCompanyCollaborationRequest("Rejected")),
            CancellationToken.None);

        Assert.IsTrue(decided.IsSuccess, decided.Message);
        Assert.IsTrue(repeatedDecision.IsFailed);
    }
}
