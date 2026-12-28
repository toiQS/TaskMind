namespace TaskMind.DomainLayers.Enums
{
    public enum CompanyType
    {
        None,
        Owner,
        Admin,
        PM,
        HR,
        Trainer,
        Staff,
        Intern,
        /// <summary>Nhân sự được công ty đối tác cho mượn: chỉ làm dự án được giao.</summary>
        Seconded
    }
    public enum JobPostingStatus { Draft, Open, Closed, Cancelled }

    public enum EmploymentType { FullTime, PartTime, Internship, Freelance }

    public enum ApplicationStatus
    {
        Submitted,      // đã nộp
        Interviewing,   // đang phỏng vấn
        Offered,        // đạt, chờ ứng viên nhận việc
        OfferAccepted,
        OfferDeclined,
        Failed,
        Withdrawn,
        Hired           // hợp đồng lao động đã hiệu lực
    }

    public enum InterviewStatus { Invited, Confirmed, Declined, Cancelled, Completed }

    public enum InterviewMode { Online, Onsite }
}
