using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.Testing;

[TestClass]
public sealed class StaffDepartmentRoleTests
{
    [TestMethod]
    public void AssignDepartmentRole_HumanResources_GrantsRecruitmentAccess()
    {
        var staff = CreateStaff();

        var result = staff.AssignDepartmentRole(StaffDepartmentRole.HumanResources);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(StaffDepartmentRole.HumanResources, staff.DepartmentRole);
        Assert.IsTrue(staff.CanManageRecruitment);
    }

    [TestMethod]
    public void AssignDepartmentRole_ProjectManagement_RevokesRecruitmentAccess()
    {
        var staff = CreateStaff();
        Assert.IsTrue(staff.AssignDepartmentRole(StaffDepartmentRole.HumanResources).IsSuccess);

        var result = staff.AssignDepartmentRole(StaffDepartmentRole.ProjectManagement);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual(StaffDepartmentRole.ProjectManagement, staff.DepartmentRole);
        Assert.IsFalse(staff.CanManageRecruitment);
    }

    [TestMethod]
    public void AssignDepartmentRole_Trainer_EnablesTrainingAssignment()
    {
        var staff = CreateStaff();

        var result = staff.AssignDepartmentRole(StaffDepartmentRole.Trainer);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsTrue(staff.IsTrainingAssignee);
        Assert.IsFalse(staff.CanManageRecruitment);
    }

    [TestMethod]
    public void AssignDepartmentRole_AwayFromTrainer_RevokesTrainingAssignment()
    {
        var staff = CreateStaff();
        Assert.IsTrue(staff.AssignDepartmentRole(StaffDepartmentRole.Trainer).IsSuccess);

        var result = staff.AssignDepartmentRole(StaffDepartmentRole.ProjectManagement);

        Assert.IsTrue(result.IsSuccess);
        Assert.IsFalse(staff.IsTrainingAssignee);
    }

    [TestMethod]
    public void SetRecruitmentPermission_RequiresHumanResourcesDepartment()
    {
        var staff = CreateStaff();

        var result = staff.SetRecruitmentPermission(true);

        Assert.IsFalse(result.IsSuccess);
        Assert.IsFalse(staff.CanManageRecruitment);
    }

    [TestMethod]
    public void AssignDepartmentRole_RejectsInvalidOrInactiveStaff()
    {
        var staff = CreateStaff();

        Assert.IsFalse(staff.AssignDepartmentRole((StaffDepartmentRole)999).IsSuccess);
        Assert.IsTrue(staff.Deactivate().IsSuccess);
        Assert.IsFalse(staff.AssignDepartmentRole(StaffDepartmentRole.HumanResources).IsSuccess);
    }

    private static Staff CreateStaff()
    {
        var result = Staff.Create(
            "123456789012",
            "staff@example.com",
            "password-hash",
            Guid.NewGuid(),
            Guid.NewGuid());

        Assert.IsTrue(result.IsSuccess);
        Assert.IsNotNull(result.Data);
        return result.Data;
    }
}
