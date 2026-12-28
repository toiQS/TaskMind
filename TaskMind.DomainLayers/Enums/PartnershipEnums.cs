namespace TaskMind.DomainLayers.Enums
{
    public enum NominationStatus { AwaitingStudent, Submitted, Accepted, Rejected, Withdrawn, Stopped, Completed }

    /// <summary>Mức tham gia của nhà trường vào quá trình tiến cử.</summary>
    public enum SchoolOversight { None, Monitor, Intervene }

    public enum ExchangeKind { Manpower = 0, Project = 2, Technology = 3, Other = 4 }

    public enum ProjectDealType
    {
        Buyout,              // mua đứt dự án đã hoàn thành
        UsageLicense,        // thuê quyền sử dụng thương mại
        DevelopmentHandover  // giao đối tác phát triển tiếp (product -> outsource)
    }

    public enum ExchangeStatus { Pending, Delivered, Confirmed, Rejected, Disputed }

    public enum SecondmentStatus { AwaitingEmployee, Agreed, Active, Declined, Ended }

    public enum SupportCategory { Technology, Team, FeatureDevelopment, Other }

    public enum SupportStatus { Sent, Accepted, Rejected, Delivered, Completed, Cancelled }

    public enum PlatformFeeKind { Transaction, Cooperation, Maintenance, Advertising }

    public enum FeeStatus { Unpaid, Paid, Cancelled }
}
