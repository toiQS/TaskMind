namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffUserContext(
    string Name,
    string Email,
    string PositionTitle,
    StaffPositionLevel PositionLevel,
    string CompanyName)
{
    public StaffDepartmentRole DepartmentRole { get; init; } =
        (int)PositionLevel >= (int)StaffPositionLevel.Manager
            ? StaffDepartmentRole.HumanResources
            : StaffDepartmentRole.Employee;
    public bool IsTrainingAssignee { get; init; }
    public bool? RecruitmentPermissionGranted { get; init; }

    public bool CanManageRecruitment =>
        DepartmentRole == StaffDepartmentRole.HumanResources &&
        (RecruitmentPermissionGranted ?? (int)PositionLevel >= (int)StaffPositionLevel.Manager);
    public string PositionLevelLabel => PositionLevel switch
    {
        StaffPositionLevel.Staff => "Nhân viên",
        StaffPositionLevel.TeamLead => "Trưởng nhóm",
        StaffPositionLevel.Manager => "Quản lý",
        StaffPositionLevel.Director => "Giám đốc",
        StaffPositionLevel.Executive => "Ban điều hành",
        _ => throw new ArgumentOutOfRangeException(nameof(PositionLevel), PositionLevel, "Cấp bậc nhân sự không được hỗ trợ.")
    };
}

