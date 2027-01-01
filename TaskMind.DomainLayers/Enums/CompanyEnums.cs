namespace TaskMind.DomainLayers.Enums
{
    public enum CompanyType
    {
        None,
        Owner,

        Staff,

        Seconded
    }

    public enum JobPostingStatus { Draft, Open, Closed, Cancelled }

    public enum EmploymentType { FullTime, PartTime, Internship, Freelance }

    public enum CompanyFinancialEntryType { Income, Expense }

    public enum CompanyAgreementStatus { Pending, Active, Rejected, Completed, Disputed }

    public enum CompanyAppointmentProgress { Scheduled, Completed, Cancelled }


    public enum ApplicationStatus
    {
        Submitted,      // đã nộp
        Interviewing,   // đang phỏng vấn
        Offered,        // đạt, chờ ứng viên nhận việc
        OfferAccepted,
        OfferDeclined,
        Failed,
        Withdrawn,
        Hired,          // hợp đồng lao động đã hiệu lực
        CancelledByPosting
    }

    public enum InterviewStatus { Invited, Confirmed, Declined, Cancelled, Completed }

    public enum InterviewMode { Online, Onsite }

    #region company department - phòng ban và vị trí
    public enum DepartmentType
    {
        None,
        Sales,                  // Kinh doanh
        Marketing,              // Marketing & Truyền thông
        CustomerService,        // Chăm sóc khách hàng
        Procurement,            // Mua hàng
        Logistics,              // Kho vận & Logistics
        Production,             // Sản xuất & Kỹ thuật nhà máy/công trình
        Accounting,             // Kế toán - Tài chính
        LegalAudit,             // Pháp chế & Kiểm soát nội bộ
        HumanResources,         // Nhân sự
        Administration,         // Hành chính - Văn phòng
        InformationTechnology   // Kỹ thuật (CNTT - Dự án)
    }

    // Quy ước: mã từ 100 trở lên là cấp quản lý/giám sát (được vào hội thoại lãnh đạo).
    public enum SalesPosition
    {
        SalesExecutive = 1, BusinessDevelopment, KeyAccountManager,
        Manager = 100, DeputyManager, Supervisor
    }

    public enum MarketingPosition
    {
        ContentCreator = 1, DigitalMarketing, GraphicDesigner, EventPrExecutive,
        Manager = 100, DeputyManager, BrandManager
    }

    public enum CustomerServicePosition
    {
        CustomerServiceExecutive = 1, CustomerExperienceSpecialist,
        Manager = 100, DeputyManager
    }

    public enum ProcurementPosition
    {
        Purchaser = 1, SourcingSpecialist,
        Manager = 100, DeputyManager
    }

    public enum LogisticsPosition
    {
        ImportExportExecutive = 1, WarehouseKeeper, InventoryController, LogisticsCoordinator,
        Manager = 100, DeputyManager
    }

    public enum ProductionPosition
    {
        Worker = 1, MachineOperator, QaQcEngineer, SafetyOfficer,
        Manager = 100, DeputyManager, ProductionSupervisor
    }

    public enum AccountingPosition
    {
        PaymentAccountant = 1, DebtAccountant, TaxAccountant, InventoryAccountant,
        GeneralAccountant, FinancialAnalyst, Treasurer,
        Manager = 100, DeputyManager, ChiefAccountant
    }

    public enum LegalAuditPosition
    {
        LegalExecutive = 1, InternalAuditor,
        Manager = 100, DeputyManager
    }

    public enum HRPosition
    {
        RecruitmentSpecialist = 1, CompensationBenefits, LearningDevelopment, HRBusinessPartner,
        Manager = 100, DeputyManager
    }

    public enum AdministrationPosition
    {
        AdminExecutive = 1, Receptionist, ExecutiveAssistant, Secretary,
        Manager = 100, DeputyManager
    }

    public enum ITPosition
    {
        BackendDeveloper = 1, FrontendDeveloper, FullStackDeveloper, QaQcEngineer, BusinessAnalyst,
        SystemAdministrator,
        Manager = 100, DeputyManager, TechnicalLeader, ProjectManager
    }

    public static class DepartmentPositions
    {
        public const int ManagementCode = 100;

        private static readonly Dictionary<DepartmentType, Type> Map = new()
        {
            [DepartmentType.Sales] = typeof(SalesPosition),
            [DepartmentType.Marketing] = typeof(MarketingPosition),
            [DepartmentType.CustomerService] = typeof(CustomerServicePosition),
            [DepartmentType.Procurement] = typeof(ProcurementPosition),
            [DepartmentType.Logistics] = typeof(LogisticsPosition),
            [DepartmentType.Production] = typeof(ProductionPosition),
            [DepartmentType.Accounting] = typeof(AccountingPosition),
            [DepartmentType.LegalAudit] = typeof(LegalAuditPosition),
            [DepartmentType.HumanResources] = typeof(HRPosition),
            [DepartmentType.Administration] = typeof(AdministrationPosition),
            [DepartmentType.InformationTechnology] = typeof(ITPosition)
        };

        /// <summary>Phòng ban của một vị trí; null nếu giá trị không phải vị trí hợp lệ.</summary>
        public static DepartmentType? DepartmentOf(Enum position)
        {
            if (position is null || !Enum.IsDefined(position.GetType(), position)) return null;
            foreach (var pair in Map)
                if (pair.Value == position.GetType()) return pair.Key;
            return null;
        }

        public static Enum ToPosition(DepartmentType department, int code) =>
            (Enum)Enum.ToObject(Map[department], code);
    }
    #endregion
}