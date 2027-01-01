namespace TaskMind.DomainLayers.Enums
{
    public enum CourseStatus { Draft, PendingApproval, Open, Closed, Cancelled }

    public enum EnrollmentStatus { Enrolled, Learning, Passed, Failed }

    public enum CompanyTrainingProgramStatus
    {
        PendingApproval,
        Approved,
        Rejected,
        Assigned,
        InProgress,
        Completed
    }
}