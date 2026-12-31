namespace TaskMind.DomainLayers.Enums
{
    /// <summary>Vai trò trong phạm vi một dự án (mục 3 - Vai trò chi tiết trong dự án).</summary>
    public enum ProjectRole
    {
        None,
        Owner,
        TechnicalLeader,
        ProjectManager,
        QaQc,
        Backend,
        Frontend,
        FullStack
    }

    public enum ProjectStatus
    {
        None,
        Pending,
        InProgress,
        Paused,
        Completed,
        Cancelled
    }

    /// <summary>Nguồn gốc dự án: trực thuộc công ty, cơ sở đào tạo, hay mã nguồn mở (mục 4.7/4.11/4.12).</summary>
    public enum ProjectSourceType
    {
        Company,
        School,
        OpenSource
    }

    public enum ProjectVisibility { Private, Partners, Public }

    public enum ProjectReportReason { Confidential, Misleading, Spam, Other }

    public enum ProjectStaffOfferStatus { AwaitingEmployee, Submitted, Accepted, Rejected, Declined }
}
