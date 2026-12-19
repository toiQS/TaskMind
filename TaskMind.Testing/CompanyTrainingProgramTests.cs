using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class CompanyTrainingProgramTests
{
    [TestMethod]
    public void SubmitApproveAssignAndComplete_TracksTrainingWorkflow()
    {
        var setup = CreateSetup();
        var submittedAt = DateTimeOffset.UtcNow.AddMinutes(-4);
        var program = Submit(setup, submittedAt);

        var approveResult = program.Approve(setup.CompanyAdmin, 1, submittedAt.AddMinutes(1));
        var assignResult = program.AssignToNewHire(setup.NewHire, setup.Trainer, submittedAt.AddMinutes(2));
        var task = program.Tasks.Single();
        var completionResult = program.SetTaskCompletion(
            task.Id, setup.NewHire.Id, true, submittedAt.AddMinutes(3));

        Assert.IsTrue(approveResult.IsSuccess);
        Assert.IsTrue(assignResult.IsSuccess);
        Assert.IsTrue(completionResult.IsSuccess);
        Assert.AreEqual(CompanyTrainingProgramStatus.Assigned, program.WorkflowStatus);
        Assert.IsTrue(program.IsComplete);
        Assert.AreEqual(100, program.ProgressPercent);
        Assert.AreEqual(setup.NewHire.Id, program.AssignedStaffId);
    }

    [TestMethod]
    public void Submit_RequiresTrainerAndSameCompanyActiveProjects()
    {
        var setup = CreateSetup();
        var employee = CreateStaff(setup.User.Id, setup.Company.Id, StaffDepartmentRole.Employee);
        var otherCompanyProject = CreateOtherCompanyProject();

        var nonTrainerResult = CompanyTrainingProgram.Submit(
            setup.Company, employee, "Onboarding", "Topic", "Requirements",
            [new CompanyTrainingTaskInput(setup.Project, "Finish task.")]);
        var crossCompanyProjectResult = CompanyTrainingProgram.Submit(
            setup.Company, setup.Trainer, "Onboarding", "Topic", "Requirements",
            [new CompanyTrainingTaskInput(otherCompanyProject, "Finish task.")]);

        Assert.IsFalse(nonTrainerResult.IsSuccess);
        Assert.IsFalse(crossCompanyProjectResult.IsSuccess);
    }

    [TestMethod]
    public void RejectRequiresSameCompanyAdminAndReason()
    {
        var setup = CreateSetup();
        var program = Submit(setup, DateTimeOffset.UtcNow.AddMinutes(-1));
        var otherCompanyAdmin = CreateCompanyAdmin(CreateVerifiedCompany(CreateUser()));
        var now = DateTimeOffset.UtcNow;

        Assert.IsFalse(program.Reject(otherCompanyAdmin, "Rejected.", now).IsSuccess);
        Assert.IsFalse(program.Reject(setup.CompanyAdmin, " ", now).IsSuccess);
        Assert.AreEqual(CompanyTrainingProgramStatus.PendingReview, program.WorkflowStatus);
    }

    [TestMethod]
    public void AssignedStaffOnlyCanUpdateTasks()
    {
        var setup = CreateSetup();
        var submittedAt = DateTimeOffset.UtcNow.AddMinutes(-3);
        var program = Submit(setup, submittedAt);
        Assert.IsTrue(program.Approve(setup.CompanyAdmin, 1, submittedAt.AddMinutes(1)).IsSuccess);
        Assert.IsTrue(program.AssignToNewHire(setup.NewHire, setup.Trainer, submittedAt.AddMinutes(2)).IsSuccess);
        var task = program.Tasks.Single();

        var otherStaffResult = program.SetTaskCompletion(
            task.Id, setup.Trainer.Id, true, submittedAt.AddMinutes(3));
        var assignedStaffResult = program.SetTaskCompletion(
            task.Id, setup.NewHire.Id, true, submittedAt.AddMinutes(3));

        Assert.IsFalse(otherStaffResult.IsSuccess);
        Assert.IsTrue(assignedStaffResult.IsSuccess);
    }

    private static CompanyTrainingProgram Submit(Setup setup, DateTimeOffset submittedAt) =>
        CompanyTrainingProgram.Submit(
            setup.Company,
            setup.Trainer,
            "Onboarding",
            "Product workflow",
            "Complete onboarding outcomes.",
            [new CompanyTrainingTaskInput(setup.Project, "Read project docs.")],
            submittedAt).Data!;

    private static Setup CreateSetup()
    {
        var user = CreateUser();
        var company = CreateVerifiedCompany(user);
        var trainer = CreateStaff(user.Id, company.Id, StaffDepartmentRole.Trainer);
        var newHire = CreateStaff(Guid.NewGuid(), company.Id, StaffDepartmentRole.Employee);
        var companyAdminResult = AdminCompany.CreateAdminCompany(
            "123456789012", $"company-admin-{Guid.NewGuid():N}@example.com",
            "password-hash", company.Id, user.Id);
        Assert.IsTrue(companyAdminResult.IsSuccess);
        Assert.IsTrue(companyAdminResult.Data!.Verify().IsSuccess);
        var projectResult = Project.Create(
            "Project", "Training project", ProjectSourceType.Company, trainer.Id, company.Id);
        Assert.IsTrue(projectResult.IsSuccess);
        return new Setup(user, company, trainer, newHire, companyAdminResult.Data!, projectResult.Data!);
    }

    private static User CreateUser()
    {
        var result = User.CreateUser(
            "123456789012", $"user-{Guid.NewGuid():N}@example.com", "password-hash");
        Assert.IsTrue(result.IsSuccess);
        return result.Data!;
    }

    private static Company CreateVerifiedCompany(User user)
    {
        var result = Company.Create(
            "Example Company", "123456789012", "Software",
            $"company-{Guid.NewGuid():N}@example.com", "0123456789", user.Id);
        Assert.IsTrue(result.IsSuccess);
        Assert.IsTrue(result.Data!.Verify().IsSuccess);
        return result.Data;
    }

    private static Staff CreateStaff(Guid linkedUserId, Guid companyId, StaffDepartmentRole role)
    {
        var result = Staff.Create(
            "123456789012", $"staff-{Guid.NewGuid():N}@example.com",
            "password-hash", linkedUserId, companyId);
        Assert.IsTrue(result.IsSuccess);
        Assert.IsTrue(result.Data!.Verify().IsSuccess);
        Assert.IsTrue(result.Data.AssignDepartmentRole(role).IsSuccess);
        return result.Data;
    }

    private static Project CreateOtherCompanyProject()
    {
        var user = CreateUser();
        var company = CreateVerifiedCompany(user);
        var result = Project.Create(
            "Other project", "Different company", ProjectSourceType.Company, user.Id, company.Id);
        Assert.IsTrue(result.IsSuccess);
        return result.Data!;
    }

    private static AdminCompany CreateCompanyAdmin(Company company)
    {
        var user = CreateUser();
        var result = AdminCompany.CreateAdminCompany(
            "123456789012", $"company-admin-{Guid.NewGuid():N}@example.com",
            "password-hash", company.Id, user.Id);
        Assert.IsTrue(result.IsSuccess);
        Assert.IsTrue(result.Data!.Verify().IsSuccess);
        return result.Data;
    }

    private sealed record Setup(
        User User,
        Company Company,
        Staff Trainer,
        Staff NewHire,
        AdminCompany CompanyAdmin,
        Project Project);
}
