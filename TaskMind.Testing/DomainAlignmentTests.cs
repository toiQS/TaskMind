using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class DomainAlignmentTests
{
    [TestMethod]
    public void SkillLevel_SupportsTheFiveLevelsShownInTheApp()
    {
        var profile = SkillProfile.Create(Guid.NewGuid()).Data!;
        var skillId = Guid.NewGuid();

        Assert.AreEqual(2, SkillLevel.Basic.GetRank());
        Assert.IsTrue(profile.DeclareSkill(skillId, SkillLevel.Beginner).IsSuccess);
        for (var step = 1; step < 5; step++)
        {
            var request = profile.RequestLevelUp(skillId, Guid.NewGuid()).Data!;
            Assert.IsTrue(request.Approve(request.ApproverAccountId!.Value).IsSuccess);
            Assert.IsTrue(profile.ApplyLevelUp(request).IsSuccess);
        }

        Assert.AreEqual(SkillLevel.Expert, profile.Records.Single().Level);
        Assert.HasCount(5, Enum.GetValues<SkillLevel>());
    }

    [TestMethod]
    public void ProjectProgress_UsesCompletedRequirementWeights()
    {
        var ownerId = Guid.NewGuid();
        var project = Project.Create("Course project", "", ProjectSourceType.OpenSource, ownerId).Data!;
        var milestone = project.AddMilestone(ownerId, "First milestone", null,
        [
            new("Design", 2),
            new("Implementation", 3)
        ]).Data!;
        var design = milestone.Requirements.Single(item => item.Title == "Design");

        Assert.IsTrue(project.SetMilestoneRequirementCompletion(ownerId, milestone.Id, design.Id, true).IsSuccess);
        Assert.AreEqual(40, milestone.ProgressPercent);
        Assert.AreEqual(40, project.ProgressPercent);
    }

    [TestMethod]
    public void ProjectRepository_SupportsLocalStorageUsedByTheApp()
    {
        var repositoryId = Guid.NewGuid();
        const string localRoot = @"C:\TaskMind\Projects\sample";

        var result = ProjectRepository.Create(repositoryId, ProjectStorageProvider.Local, localRoot);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(ProjectStorageProvider.Local, result.Data!.StorageProvider);
        Assert.AreEqual(localRoot, result.Data.StorageRootRef);
    }

    [TestMethod]
    public void ProjectProgress_RequiresAnActiveProjectLeadToManageMilestones()
    {
        var ownerId = Guid.NewGuid();
        var developerId = Guid.NewGuid();
        var project = Project.Create("Course project", "", ProjectSourceType.OpenSource, ownerId).Data!;
        Assert.IsTrue(project.AssignMember(developerId, ProjectRole.Developer).IsSuccess);

        var result = project.AddMilestone(developerId, "Unauthorized", null);

        Assert.IsFalse(result.IsSuccess);
        Assert.IsEmpty(project.Milestones);
    }

    [TestMethod]
    public void JobPosting_StoresRecruitmentDetailsAndRestrictsDraftUpdates()
    {
        var details = new JobPostingDetails(
            "Backend Developer",
            "Build and maintain platform APIs.",
            "Hybrid",
            "Full-time",
            "Backend",
            "Monday to Friday",
            18_000_000m,
            28_000_000m,
            "Health insurance",
            "Three years of .NET experience");

        var posting = JobPosting.Create(Guid.NewGuid(), details).Data!;

        Assert.AreEqual(details.Title, posting.Title);
        Assert.AreEqual(details.Description, posting.Description);
        Assert.AreEqual(details.Location, posting.Location);
        Assert.AreEqual(details.EmploymentType, posting.EmploymentType);
        Assert.AreEqual(details.Position, posting.Position);
        Assert.AreEqual(details.WorkingTime, posting.WorkingTime);
        Assert.AreEqual(details.SalaryMin, posting.SalaryMin);
        Assert.AreEqual(details.SalaryMax, posting.SalaryMax);
        Assert.AreEqual(details.Benefits, posting.Benefits);
        Assert.AreEqual(details.Requirements, posting.Requirements);

        Assert.IsTrue(posting.Open().IsSuccess);
        Assert.IsFalse(posting.UpdateDraft(details with { Title = "Changed after publishing" }).IsSuccess);
        Assert.IsFalse(JobPosting.Create(
            Guid.NewGuid(),
            details with { SalaryMax = details.SalaryMin }).IsSuccess);
        Assert.IsFalse(JobPosting.Create(
            Guid.NewGuid(),
            details with { Benefits = string.Empty }).IsSuccess);
    }

    [TestMethod]
    public void JobApplication_StoresResumeAndOptionalCoverLetter()
    {
        var posting = JobPosting.Create(
            Guid.NewGuid(),
            new JobPostingDetails(
                "Backend Developer",
                "Build platform APIs.",
                "Hybrid",
                "Full-time",
                "Backend",
                "Monday to Friday",
                18_000_000m,
                28_000_000m,
                "Health insurance",
                "Three years of .NET experience")).Data!;
        Assert.IsTrue(posting.Open().IsSuccess);

        var application = JobApplication.Apply(
            posting, Guid.NewGuid(), "https://resume.example/candidate", null);

        Assert.IsTrue(application.IsSuccess);
        Assert.AreEqual("https://resume.example/candidate", application.Data!.ResumeReference);
        Assert.IsNull(application.Data.CoverLetter);
        Assert.IsFalse(JobApplication.Apply(posting, Guid.NewGuid(), " ", null).IsSuccess);
    }

    [TestMethod]
    public void ProjectMilestone_CannotAssignRequirementsToNonMembers()
    {
        var ownerId = Guid.NewGuid();
        var project = Project.Create("Course project", "", ProjectSourceType.OpenSource, ownerId).Data!;

        var result = project.AddMilestone(ownerId, "First milestone", null,
        [
            new("Design", 1, Guid.NewGuid())
        ]);

        Assert.IsFalse(result.IsSuccess);
        Assert.IsEmpty(project.Milestones);
    }

    [TestMethod]
    public void CourseOffering_EnforcesRegistrationCapacityAndScheduleConflicts()
    {
        var school = CreateActiveSchool();
        var teacher = CreateTeacher(school.Id);
        var course = Course.Create("Software Development", teacher, school).Data!;
        var days = CourseScheduleDays.Monday | CourseScheduleDays.Wednesday;
        var offering = CourseOffering.Create(
            course, teacher, days, new TimeOnly(9, 0), new TimeOnly(10, 30), "Room 1", 1).Data!;
        var conflictingOffering = CourseOffering.Create(
            course, teacher, CourseScheduleDays.Monday,
            new TimeOnly(10, 0), new TimeOnly(11, 0), "Room 2", 10).Data!;
        var student = CreateStudent(school.Id);

        Assert.IsTrue(offering.ConflictsWith(conflictingOffering));
        Assert.IsTrue(offering.SetRegistrationOpen(true).IsSuccess);
        Assert.IsTrue(offering.Enroll(student).IsSuccess);
        Assert.IsFalse(offering.SetRegistrationOpen(true).IsSuccess);
        Assert.IsFalse(offering.Enroll(CreateStudent(school.Id)).IsSuccess);
    }

    [TestMethod]
    public void Organization_CannotUseInactiveOrWrongScopeServicePackage()
    {
        var company = Company.Create(
            "Example company", "1234567890", "Software", "company@example.com",
            "0123456789", Guid.NewGuid()).Data!;
        var schoolPackage = ServicePackage.Create(
            "SCHOOL-STARTER", "School Starter", ServicePackageScope.School,
            Money.Of(0), ServiceBillingCycle.Monthly).Data!;

        var result = company.ChangeMembershipPackage(schoolPackage);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Starter", company.MembershipPackage);
    }

    [TestMethod]
    public void SchoolProjectTopic_EnforcesTeamMembershipAndPendingOnlyReview()
    {
        var school = CreateActiveSchool();
        var teacher = CreateTeacher(school.Id);
        var course = Course.Create("Software Development", teacher, school).Data!;
        var topic = SchoolProjectTopic.Create(
            course, teacher, "TaskMind project", "Build an app", 3,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10))).Data!;
        var leaderId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var team = topic.SubmitTeam(
            leaderId, "STUDENT01", "Student One", [leaderId, memberId]).Data!;

        Assert.IsTrue(topic.ReviewTeam(team.Id, ProjectTopicTeamStatus.Approved, "Approved").IsSuccess);
        Assert.IsFalse(topic.ReviewTeam(team.Id, ProjectTopicTeamStatus.Rejected, "Revise").IsSuccess);
        Assert.IsFalse(topic.SubmitTeam(
            memberId, "STUDENT02", "Student Two", [memberId]).IsSuccess);
    }

    [TestMethod]
    public void StudentNomination_RequiresConsentAndTransitionsThroughSchoolReview()
    {
        var schoolId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var nomination = StudentNomination.Create(
            schoolId, studentId, teacherId, null, teacherId,
            "Backend Developer", ".NET, SQL", "Completed a course project",
            StudentNominationSource.Teacher, StudentNominationStatus.AwaitingSchoolReview,
            studentConsentConfirmed: false);
        Assert.IsFalse(nomination.IsSuccess);

        var accepted = StudentNomination.Create(
            schoolId, studentId, teacherId, null, teacherId,
            "Backend Developer", ".NET, SQL", "Completed a course project",
            StudentNominationSource.Teacher, StudentNominationStatus.AwaitingSchoolReview,
            studentConsentConfirmed: true).Data!;
        Assert.IsTrue(accepted.ForwardToCompany(companyId).IsSuccess);
        Assert.IsFalse(accepted.Decide(StudentNominationStatus.Rejected, null).IsSuccess);
        Assert.IsTrue(accepted.Decide(
            StudentNominationStatus.Rejected, "No open role at this time").IsSuccess);
        Assert.IsFalse(accepted.Decide(
            StudentNominationStatus.InterviewInvited, null).IsSuccess);
    }

    [TestMethod]
    public void CompanyCollaborationRequest_CanOnlyBeDecidedOnce()
    {
        var request = CompanyCollaborationRequest.Create(
            Guid.NewGuid(), Guid.NewGuid(), null,
            CompanyCollaborationType.ExternalRequest,
            "Discuss collaboration", "Coordinate project scope and timeline").Data!;

        Assert.IsTrue(request.Decide(CompanyCollaborationStatus.Accepted).IsSuccess);
        Assert.IsFalse(request.Decide(CompanyCollaborationStatus.Rejected).IsSuccess);
    }

    private static School CreateActiveSchool()
    {
        var school = School.Create(
            "Example school", "Software", "school@example.com",
            "0123456789", Guid.NewGuid()).Data!;
        Assert.IsTrue(school.Verify().IsSuccess);
        return school;
    }

    private static Teacher CreateTeacher(Guid schoolId)
    {
        var teacher = Teacher.Create(
            "123456789012", "teacher@example.com", "password-hash",
            Guid.NewGuid(), schoolId).Data!;
        Assert.IsTrue(teacher.Verify().IsSuccess);
        return teacher;
    }

    private static Student CreateStudent(Guid schoolId)
    {
        var student = Student.Create(
            "123456789013", $"student-{Guid.NewGuid():N}@example.com", "password-hash",
            Guid.NewGuid(), schoolId).Data!;
        Assert.IsTrue(student.Verify().IsSuccess);
        return student;
    }
}
