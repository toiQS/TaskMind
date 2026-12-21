using System.Text;
using System.Text.RegularExpressions;

namespace TaskMind.ApplicationLayer.Features.Seeding
{
    /// <summary>
    /// Nguồn duy nhất quyết định tên sheet / tên cột hiển thị trong file Excel mẫu.
    /// MakeExcelFileHandler, ReadingExcelFileHandler và SeedingDataHandler đều dùng lớp này,
    /// nên đổi tên ở đây là cả ba cùng đổi, không còn phải "sửa cho khớp" thủ công.
    /// Tên chưa khai báo sẽ tự động dùng lại tên kỹ thuật (tên bảng / tên cột trong CSDL).
    /// </summary>
    internal static class ExcelNaming
    {
        public const string HiddenSheetName = "_Lists";

        /// <summary>Các cột nhạy cảm không đưa vào file mẫu.</summary>
        public static readonly HashSet<string> SensitiveColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            "PasswordHash", "RefreshToken", "EmailVerificationTokenHash",
            "PasswordResetTokenHash", "TokenHash"
        };

        /// <summary>
        /// Cột nhạy cảm, kể cả khi EF thêm tiền tố của owned type (vd: Security_PasswordHash).
        /// Make và Seeding phải dùng hàm này thay vì SensitiveColumns.Contains.
        /// </summary>
        public static bool IsSensitive(string column) =>
            SensitiveColumns.Contains(column) ||
            SensitiveColumns.Any(s => column.EndsWith("_" + s, StringComparison.OrdinalIgnoreCase));

        // ------------------------------------------------------------------ tên sheet (tên bảng -> tiếng Việt)
        // Khóa là TÊN BẢNG trong CSDL (xem Migration). Bảng nào chưa có ở đây sẽ giữ tên gốc.
        private static readonly Dictionary<string, string> SheetLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["audit_trails"] = "Nhật ký thay đổi",
            ["Accounts"] = "Tài khoản",
            ["Admins"] = "Quản trị hệ thống",
            ["AdminCompanies"] = "Quản trị công ty",
            ["AdminSchools"] = "Quản trị cơ sở đào tạo",
            ["Companies"] = "Công ty",
            ["ExchangeContracts"] = "Hợp đồng trao đổi",
            ["Invoices"] = "Hóa đơn",
            ["Notifications"] = "Thông báo",
            ["Projects"] = "Dự án",
            ["ProjectInvitations"] = "Lời mời dự án",
            ["ProjectTasks"] = "Công việc dự án",
            ["ProjectMembers"] = "Thành viên dự án",
            ["ProjectRepositories"] = "Kho dự án",
            ["ProjectRevisions"] = "Phiên bản dự án",
            ["LocalProjectWorkspaces"] = "Vùng làm việc cục bộ",
            ["RevisionPromotions"] = "Thăng cấp phiên bản",
            ["Schools"] = "Cơ sở đào tạo",
            ["Skills"] = "Kỹ năng",
            ["SkillLevelUpRequests"] = "Yêu cầu nâng kỹ năng",
            ["SkillProfiles"] = "Hồ sơ kỹ năng",
            ["Staffs"] = "Nhân sự",
            ["Students"] = "Học viên",
            ["Teachers"] = "Giảng viên",
            ["Users"] = "Người dùng",
            ["Chats"] = "Nhóm trò chuyện",
            ["JobApplications"] = "Hồ sơ ứng tuyển",
            ["JobPostings"] = "Tin tuyển dụng",
            ["Messages"] = "Tin nhắn",
            ["OrganizationInvitations"] = "Lời mời tổ chức",
            ["Courses"] = "Khóa học",
            ["CourseOfferings"] = "Lớp mở khóa học",
            ["ServicePackages"] = "Gói dịch vụ",
            ["SchoolProjectTopics"] = "Đề tài dự án trường",
            ["StudentNominations"] = "Đề cử học viên",
            ["CompanyCollaborationRequests"] = "Yêu cầu hợp tác công ty",
            ["AuditLogs"] = "Nhật ký nghiệp vụ",
            ["Reviews"] = "Đánh giá",
            ["Certificates"] = "Chứng chỉ",
            ["TestPapers"] = "Bài kiểm tra",
            ["Submissions"] = "Bài nộp",
            ["StorageFiles"] = "Tệp lưu trữ",
            ["CompanySkillReflectionRequests"] = "Phản ánh kỹ năng công ty",
            ["SkillHistoryEntries"] = "Lịch sử kỹ năng",
            ["SchoolDepartments"] = "Khoa bộ môn",
            ["SchoolClasses"] = "Lớp học",
            ["StudentEvaluations"] = "Đánh giá học viên",
            ["ScheduleEntries"] = "Lịch",
            ["CompanyFinancialEntries"] = "Tài chính công ty",
            ["AdminCategories"] = "Danh mục quản trị",
            ["AdminWorkflows"] = "Quy trình quản trị",
            ["AccountAccessAppeals"] = "Kháng nghị tài khoản",
            ["CompanyTrainingPrograms"] = "Chương trình đào tạo",

            // Bảng con / bảng nối do EF sinh ra (tên bảng đúng như trong CSDL, kể cả dạng số ít).
            ["ChatMembers"] = "Thành viên nhóm trò chuyện",
            ["CompanyTrainingTask"] = "Đầu việc đào tạo",
            ["CourseOfferingEnrollments"] = "Ghi danh lớp mở khóa học",
            ["CourseStudents"] = "Học viên khóa học",
            ["JobPostingSkills"] = "Kỹ năng tin tuyển dụng",
            ["ProjectCourse"] = "Khóa học của dự án",
            ["ProjectEnvironment"] = "Môi trường dự án",
            ["ProjectMilestone"] = "Giai đoạn dự án",
            ["ProjectMilestoneRequirement"] = "Yêu cầu giai đoạn dự án",
            ["RelatedSkill"] = "Kỹ năng liên quan",
            ["RevisionFileEntries"] = "Tệp trong phiên bản",
            ["RevisionReviews"] = "Đánh giá phiên bản",
            ["SchoolClassMember"] = "Thành viên lớp học",
            ["SchoolProjectTeamMembers"] = "Thành viên nhóm đề tài",
            ["SchoolProjectTeams"] = "Nhóm đề tài",
            ["ServicePackageBenefits"] = "Quyền lợi gói dịch vụ",
            ["SubmissionAnswer"] = "Câu trả lời bài nộp",
            ["TestQuestion"] = "Câu hỏi kiểm tra",
            ["UserSkillEndorsements"] = "Xác nhận kỹ năng người dùng",
            ["UserSkillRecords"] = "Dòng kỹ năng người dùng"
        };

        // ------------------------------------------------------------------ tên cột
        // Nhãn dùng chung cho mọi bảng (chỉ khai báo các cột có nghĩa giống nhau ở mọi bảng).
        // Mỗi nhãn chỉ xuất hiện MỘT lần ở đây, để Reading dịch ngược không bị nhập nhằng.
        private static readonly Dictionary<string, string> CommonColumnLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Id"] = "Mã",
            ["Name"] = "Tên",
            ["CreateAt"] = "Ngày tạo",
            ["UpdateAt"] = "Ngày cập nhật",
            ["Status"] = "Trạng thái",
            ["CreatedAtUtc"] = "Ngày tạo (UTC)",
            ["UpdatedAtUtc"] = "Ngày cập nhật (UTC)",
            ["CreatedBy"] = "Người tạo",
            ["UpdatedBy"] = "Người cập nhật",
            ["Email"] = "Email",
            ["Phone"] = "Số điện thoại",
            ["Title"] = "Tiêu đề",
            ["Description"] = "Mô tả",
            ["Role"] = "Vai trò",
            ["IsVerified"] = "Đã xác minh",
            ["IsActive"] = "Đang hoạt động",
            ["Score"] = "Điểm",
            ["Rating"] = "Điểm đánh giá",
            ["Comment"] = "Nhận xét",
            ["Reason"] = "Lý do",
            ["Level"] = "Cấp độ",
            ["LeftAtUtc"] = "Ngày rời (UTC)",
            ["CompanyId"] = "Mã công ty",
            ["SchoolId"] = "Mã cơ sở đào tạo",
            ["UserId"] = "Mã người dùng",
            ["LinkedUserId"] = "Mã người dùng gốc",
            ["AccountId"] = "Mã tài khoản",
            ["RecipientAccountId"] = "Mã tài khoản nhận",
            ["ProjectId"] = "Mã dự án",
            ["SkillId"] = "Mã kỹ năng",
            ["TeacherId"] = "Mã giảng viên",
            ["StudentId"] = "Mã học viên",
            ["CourseId"] = "Mã khóa học",
            ["TestPaperId"] = "Mã bài kiểm tra",
            ["SubmissionId"] = "Mã bài nộp",
            ["JobPostingId"] = "Mã tin tuyển dụng",
            ["ChatId"] = "Mã nhóm trò chuyện",

            // Bổ sung
            ["Category"] = "Danh mục",
            ["Location"] = "Địa điểm",
            ["Environment"] = "Môi trường",
            ["RepositoryId"] = "Mã kho dự án",
            ["RevisionId"] = "Mã phiên bản",
            ["Path"] = "Đường dẫn",
            ["Version"] = "Phiên bản",
            ["Requirements"] = "Yêu cầu",
            ["IsCompleted"] = "Đã hoàn thành",
            ["IsHidden"] = "Đã ẩn",
            ["IsRedacted"] = "Đã che nội dung",
            ["IsLeader"] = "Là trưởng nhóm",
            ["IsNewlyAdded"] = "Kỹ năng mới",
            ["IsRegistrationOpen"] = "Đang mở đăng ký",
            ["AcceptedAtUtc"] = "Ngày chấp nhận (UTC)",
            ["ExpiresAtUtc"] = "Ngày hết hạn (UTC)",
            ["InvitationStatus"] = "Trạng thái lời mời",
            ["InvitedByAccountId"] = "Mã tài khoản mời",
            ["DecisionReason"] = "Lý do xử lý",
            ["RejectionReason"] = "Lý do từ chối",
            ["EvidenceDescription"] = "Mô tả bằng chứng",
            ["ResponsibleAccountId"] = "Mã tài khoản chịu trách nhiệm",
            ["ReviewNote"] = "Ghi chú duyệt",
            ["RequestStatus"] = "Trạng thái yêu cầu",
            ["WorkflowStatus"] = "Trạng thái xử lý",
            ["DueAtUtc"] = "Hạn chót (UTC)",
            ["SubmittedAtUtc"] = "Ngày gửi (UTC)",
            ["Amount_Amount"] = "Số tiền",
            ["Amount_Currency"] = "Tiền tệ"
        };

        // Nhãn riêng theo bảng, khóa dạng "Bảng.Cột". Được ưu tiên hơn nhãn dùng chung.
        private static readonly Dictionary<string, string> TableColumnLabels = BuildTableColumnLabels();

        private static Dictionary<string, string> BuildTableColumnLabels()
        {
            var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Companies.CompanyName"] = "Tên công ty",
                ["Companies.TaxCode"] = "Mã số thuế",
                ["Companies.Field"] = "Lĩnh vực",
                ["Companies.JoinDate"] = "Ngày tham gia",
                ["Companies.MembershipPackage"] = "Gói thành viên",
                ["Companies.RequestedByUserId"] = "Mã người đăng ký",
                ["Companies.Address_City"] = "Thành phố",
                ["Companies.Address_Country"] = "Quốc gia",
                ["Companies.Address_Street"] = "Đường / số nhà",
                ["Schools.SchoolName"] = "Tên cơ sở đào tạo",
                ["Schools.Field"] = "Lĩnh vực",
                ["Schools.JoinDate"] = "Ngày tham gia",
                ["Schools.MembershipPackage"] = "Gói thành viên",
                ["Schools.RequestedByUserId"] = "Mã người đăng ký",
                ["Schools.Address_City"] = "Thành phố",
                ["Schools.Address_Country"] = "Quốc gia",
                ["Schools.Address_Street"] = "Đường / số nhà",
                ["JobPostings.Location"] = "Địa điểm",
                ["JobPostings.EmploymentType"] = "Hình thức làm việc",
                ["JobPostings.Position"] = "Vị trí",
                ["JobPostings.WorkingTime"] = "Thời gian làm việc",
                ["JobPostings.SalaryMin"] = "Lương tối thiểu",
                ["JobPostings.SalaryMax"] = "Lương tối đa",
                ["JobPostings.Benefits"] = "Phúc lợi",
                ["JobPostings.Requirements"] = "Yêu cầu",
                ["JobPostings.PostingStatus"] = "Trạng thái tin",
                ["JobApplications.ApplicationStatus"] = "Trạng thái hồ sơ",
                ["JobApplications.ResumeReference"] = "Tham chiếu hồ sơ",
                ["JobApplications.CoverLetter"] = "Thư ứng tuyển",
                ["JobApplications.AppliedAtUtc"] = "Ngày ứng tuyển (UTC)",
                ["Invoices.InvoiceStatus"] = "Trạng thái hóa đơn",
                ["Invoices.SourceType"] = "Loại nguồn",
                ["Invoices.SourceRefId"] = "Mã nguồn",
                ["Invoices.PaidAtUtc"] = "Ngày thanh toán (UTC)",
                ["Invoices.Amount_Amount"] = "Số tiền hóa đơn",
                ["Invoices.Amount_Currency"] = "Tiền tệ hóa đơn",
                ["Skills.SkillName"] = "Tên kỹ năng",
                ["Skills.NormalizedName"] = "Tên chuẩn hóa",
                ["Skills.Category"] = "Danh mục",
                ["Skills.IsApproved"] = "Đã duyệt",
                ["Skills.SuggestedBy"] = "Người đề xuất",
                ["Messages.Content"] = "Nội dung",
                ["Messages.SenderAccountId"] = "Mã tài khoản gửi",
                ["Messages.SentAtUtc"] = "Ngày gửi (UTC)",
                ["Notifications.Message"] = "Nội dung",
                ["Notifications.Type"] = "Loại",
                ["Notifications.IsRead"] = "Đã đọc",
                ["Projects.ProjectStatus"] = "Trạng thái dự án",
                ["Projects.SourceType"] = "Nguồn dự án",
                ["Projects.OwningEntityId"] = "Mã đơn vị sở hữu",
                ["Projects.IsExchangeProject"] = "Dự án trao đổi",
                ["TestPapers.DurationMinutes"] = "Thời lượng (phút)",
                ["TestPapers.OwnerType"] = "Loại chủ sở hữu",
                ["TestPapers.OwnerId"] = "Mã chủ sở hữu",
                ["Certificates.VerificationCode"] = "Mã xác minh",
                ["Certificates.IssuedAtUtc"] = "Ngày cấp (UTC)",

                // ---- Kháng nghị tài khoản
                ["AccountAccessAppeals.AccountStatusAtSubmission"] = "Trạng thái tài khoản lúc gửi",
                ["AccountAccessAppeals.AppealStatus"] = "Trạng thái kháng nghị",
                ["AccountAccessAppeals.DecidedAtUtc"] = "Ngày xử lý (UTC)",
                ["AccountAccessAppeals.DecidedByAdminId"] = "Mã quản trị xử lý",

                // ---- Tài khoản (TPH): các cột riêng của từng loại; cột Profile_* được sinh ở AddAccountProfileLabels
                ["Accounts.Discriminator"] = "Loại tài khoản",
                ["Accounts.CanManageRecruitment"] = "Quyền quản lý tuyển dụng",
                ["Accounts.DepartmentRole"] = "Vai trò bộ phận",
                ["Accounts.AdminSchool_LinkedUserId"] = "Mã người dùng gốc (quản trị trường)",
                ["Accounts.Staff_CompanyId"] = "Mã công ty (nhân sự)",
                ["Accounts.Staff_LinkedUserId"] = "Mã người dùng gốc (nhân sự)",
                ["Accounts.Student_IsActive"] = "Học viên đang hoạt động",
                ["Accounts.Student_LeftAtUtc"] = "Học viên rời (UTC)",
                ["Accounts.Student_LinkedUserId"] = "Mã người dùng gốc (học viên)",
                ["Accounts.Student_SchoolId"] = "Mã cơ sở đào tạo (học viên)",
                ["Accounts.Teacher_IsActive"] = "Giảng viên đang hoạt động",
                ["Accounts.Teacher_LeftAtUtc"] = "Giảng viên rời (UTC)",
                ["Accounts.Teacher_LinkedUserId"] = "Mã người dùng gốc (giảng viên)",
                ["Accounts.Teacher_SchoolId"] = "Mã cơ sở đào tạo (giảng viên)",
                ["Accounts.Security_EmailVerificationTokenExpiresAtUtc"] = "Hạn mã xác minh email (UTC)",
                ["Accounts.Security_PasswordResetTokenExpiresAtUtc"] = "Hạn mã đặt lại mật khẩu (UTC)",
                ["Accounts.Security_RefreshTokenExpiresAtUtc"] = "Hạn làm mới phiên (UTC)",
                ["Accounts.Security_RevokeAt"] = "Ngày thu hồi phiên",

                // ---- Quy trình quản trị
                ["AdminWorkflows.ActionReason"] = "Lý do thao tác",
                ["AdminWorkflows.OwnerAccountId"] = "Mã tài khoản phụ trách",

                // ---- Nhật ký thay đổi (audit_trails)
                ["audit_trails.ChangedColumns"] = "Cột thay đổi",
                ["audit_trails.DateUtc"] = "Ngày ghi (UTC)",
                ["audit_trails.EntityName"] = "Tên thực thể",
                ["audit_trails.NewValues"] = "Giá trị mới",
                ["audit_trails.OldValues"] = "Giá trị cũ",
                ["audit_trails.PrimaryKey"] = "Khóa chính",
                ["audit_trails.TrailType"] = "Loại thay đổi",

                // ---- Nhật ký nghiệp vụ
                ["AuditLogs.Action"] = "Hành động",
                ["AuditLogs.ActorAccountId"] = "Mã tài khoản thực hiện",
                ["AuditLogs.EntityId"] = "Mã đối tượng",
                ["AuditLogs.EntityType"] = "Loại đối tượng",

                // ---- Yêu cầu hợp tác công ty
                ["CompanyCollaborationRequests.RecipientCompanyId"] = "Mã công ty nhận",
                ["CompanyCollaborationRequests.SenderCompanyId"] = "Mã công ty gửi",
                ["CompanyCollaborationRequests.Type"] = "Loại yêu cầu",
                ["CompanyCollaborationRequests.WorkflowStatus"] = "Trạng thái hợp tác",

                // ---- Tài chính công ty
                ["CompanyFinancialEntries.EntryType"] = "Loại khoản",
                ["CompanyFinancialEntries.OccurredAtUtc"] = "Ngày phát sinh (UTC)",

                // ---- Phản ánh kỹ năng công ty
                ["CompanySkillReflectionRequests.AssignedTestPaperId"] = "Mã bài kiểm tra được giao",
                ["CompanySkillReflectionRequests.CurrentLevelAtRequest"] = "Cấp độ hiện tại lúc đề xuất",
                ["CompanySkillReflectionRequests.IncidentFrequency"] = "Tần suất sự cố",
                ["CompanySkillReflectionRequests.ProposedLevel"] = "Cấp độ đề xuất",
                ["CompanySkillReflectionRequests.ReflectionType"] = "Loại phản ánh",
                ["CompanySkillReflectionRequests.ResolvedAtUtc"] = "Ngày xử lý xong (UTC)",
                ["CompanySkillReflectionRequests.ResultLevel"] = "Cấp độ kết quả",
                ["CompanySkillReflectionRequests.StaffAccountId"] = "Mã tài khoản nhân sự",
                ["CompanySkillReflectionRequests.VerificationSubmissionId"] = "Mã bài nộp xác minh",

                // ---- Chương trình đào tạo
                ["CompanyTrainingPrograms.AssignedAtUtc"] = "Ngày giao (UTC)",
                ["CompanyTrainingPrograms.AssignedStaffId"] = "Mã nhân sự được giao",
                ["CompanyTrainingPrograms.CreatedByStaffId"] = "Mã nhân sự tạo",
                ["CompanyTrainingPrograms.ReviewedAtUtc"] = "Ngày duyệt (UTC)",
                ["CompanyTrainingPrograms.ReviewedByAdminId"] = "Mã quản trị duyệt",
                ["CompanyTrainingPrograms.SequenceNumber"] = "Số thứ tự",
                ["CompanyTrainingPrograms.Topic"] = "Chủ đề",
                ["CompanyTrainingPrograms.WorkflowStatus"] = "Trạng thái chương trình",

                // ---- Đầu việc đào tạo
                ["CompanyTrainingTask.CompanyTrainingProgramId"] = "Mã chương trình đào tạo",
                ["CompanyTrainingTask.CompletedAtUtc"] = "Ngày hoàn thành (UTC)",
                ["CompanyTrainingTask.Requirement"] = "Yêu cầu đầu việc",

                // ---- Ghi danh lớp mở khóa học
                ["CourseOfferingEnrollments.CourseOfferingId"] = "Mã lớp mở khóa học",

                // ---- Lớp mở khóa học
                ["CourseOfferings.Capacity"] = "Sức chứa",
                ["CourseOfferings.EndTime"] = "Giờ kết thúc",
                ["CourseOfferings.ScheduleDays"] = "Ngày học",
                ["CourseOfferings.StartTime"] = "Giờ bắt đầu",

                // ---- Hợp đồng trao đổi
                ["ExchangeContracts.ContractStatus"] = "Trạng thái hợp đồng",
                ["ExchangeContracts.PartyAAccountId"] = "Mã tài khoản bên A",
                ["ExchangeContracts.PartyBAccountId"] = "Mã tài khoản bên B",
                ["ExchangeContracts.PaymentType"] = "Hình thức thanh toán",
                ["ExchangeContracts.ServiceFeePercent"] = "Phí dịch vụ (%)",
                ["ExchangeContracts.ContractValue_Amount"] = "Giá trị hợp đồng",
                ["ExchangeContracts.ContractValue_Currency"] = "Tiền tệ hợp đồng",

                // ---- Vùng làm việc cục bộ
                ["LocalProjectWorkspaces.BaseRevisionId"] = "Mã phiên bản gốc",
                ["LocalProjectWorkspaces.DeviceName"] = "Tên thiết bị",
                ["LocalProjectWorkspaces.LastSyncedAtUtc"] = "Đồng bộ lần cuối (UTC)",
                ["LocalProjectWorkspaces.WorkspaceStatus"] = "Trạng thái vùng làm việc",

                // ---- Lời mời tổ chức
                ["OrganizationInvitations.InvitedUserId"] = "Mã người được mời",
                ["OrganizationInvitations.MemberType"] = "Loại thành viên",
                ["OrganizationInvitations.OrganizationId"] = "Mã tổ chức",

                // ---- Môi trường dự án
                ["ProjectEnvironment.Branch"] = "Nhánh",
                ["ProjectEnvironment.CurrentRevisionId"] = "Mã phiên bản hiện tại",
                ["ProjectEnvironment.RepositoryPath"] = "Đường dẫn kho",

                // ---- Lời mời dự án
                ["ProjectInvitations.InvitedAccountId"] = "Mã tài khoản được mời",
                ["ProjectInvitations.Message"] = "Lời nhắn",

                // ---- Thành viên dự án
                ["ProjectMembers.JoinedAt"] = "Ngày tham gia",
                ["ProjectMembers.LeftAt"] = "Ngày rời",

                // ---- Giai đoạn dự án và yêu cầu
                ["ProjectMilestone.DueAtUtc"] = "Hạn chót (UTC)",
                ["ProjectMilestoneRequirement.AssigneeAccountId"] = "Mã tài khoản được giao",
                ["ProjectMilestoneRequirement.MilestoneId"] = "Mã giai đoạn",
                ["ProjectMilestoneRequirement.Weight"] = "Trọng số",

                // ---- Kho dự án
                ["ProjectRepositories.StorageProvider"] = "Nơi lưu trữ",
                ["ProjectRepositories.StorageRootRef"] = "Tham chiếu thư mục gốc",

                // ---- Phiên bản dự án
                ["ProjectRevisions.AuthorAccountId"] = "Mã tài khoản tác giả",
                ["ProjectRevisions.ManifestHash"] = "Mã băm danh sách tệp",
                ["ProjectRevisions.Message"] = "Thông điệp",
                ["ProjectRevisions.ParentRevisionId"] = "Mã phiên bản cha",
                ["ProjectRevisions.RedactedByAccountId"] = "Mã tài khoản che nội dung",
                ["ProjectRevisions.RedactionReason"] = "Lý do che nội dung",

                // ---- Công việc dự án
                ["ProjectTasks.AssigneeId"] = "Mã người được giao",
                ["ProjectTasks.DueDate"] = "Hạn chót",
                ["ProjectTasks.WorkflowStatus"] = "Trạng thái công việc",

                // ---- Kỹ năng liên quan
                ["RelatedSkill.SkillOwnerId"] = "Mã kỹ năng gốc",

                // ---- Đánh giá
                ["Reviews.ReviewerAccountId"] = "Mã tài khoản đánh giá",
                ["Reviews.TargetRefId"] = "Mã đối tượng được đánh giá",
                ["Reviews.TargetType"] = "Loại đối tượng được đánh giá",

                // ---- Tệp trong phiên bản
                ["RevisionFileEntries.ContentHash"] = "Mã băm nội dung",
                ["RevisionFileEntries.Size"] = "Kích thước (byte)",
                ["RevisionFileEntries.StorageObjectRef"] = "Tham chiếu lưu trữ",

                // ---- Thăng cấp phiên bản
                ["RevisionPromotions.PromotedAtUtc"] = "Ngày thăng cấp (UTC)",

                // ---- Đánh giá phiên bản
                ["RevisionReviews.Result"] = "Kết quả",
                ["RevisionReviews.ReviewedAtUtc"] = "Ngày đánh giá (UTC)",
                ["RevisionReviews.ReviewerAccountId"] = "Mã tài khoản đánh giá",
                ["RevisionReviews.ReviewerRole"] = "Vai trò người đánh giá",

                // ---- Lịch
                ["ScheduleEntries.Category"] = "Loại lịch",
                ["ScheduleEntries.EndsAtUtc"] = "Kết thúc (UTC)",
                ["ScheduleEntries.OwnerAccountId"] = "Mã tài khoản sở hữu",
                ["ScheduleEntries.RelatedEntityId"] = "Mã đối tượng liên quan",
                ["ScheduleEntries.StartsAtUtc"] = "Bắt đầu (UTC)",
                ["ScheduleEntries.WorkflowStatus"] = "Trạng thái lịch",

                // ---- Lớp học
                ["SchoolClasses.ScheduleDays"] = "Ngày học",
                ["SchoolClasses.ScheduleLocation"] = "Địa điểm học",
                ["SchoolClasses.ScheduleTime"] = "Giờ học",
                ["SchoolClassMember.SchoolClassEntityId"] = "Mã lớp học",
                ["SchoolClassMember.SchoolClassId"] = "Mã lớp học (phụ)",

                // ---- Nhóm đề tài
                ["SchoolProjectTeamMembers.SchoolProjectTeamId"] = "Mã nhóm đề tài",
                ["SchoolProjectTeams.LeaderCode"] = "Mã trưởng nhóm",
                ["SchoolProjectTeams.LeaderName"] = "Tên trưởng nhóm",
                ["SchoolProjectTeams.LeaderStudentId"] = "Mã học viên trưởng nhóm",
                ["SchoolProjectTeams.SubmittedAtUtc"] = "Ngày đăng ký (UTC)",
                ["SchoolProjectTeams.TopicId"] = "Mã đề tài",

                // ---- Đề tài dự án trường
                ["SchoolProjectTopics.DueDate"] = "Hạn trình bày",
                ["SchoolProjectTopics.IsOpen"] = "Đang mở",
                ["SchoolProjectTopics.MaxTeamSize"] = "Số thành viên tối đa",

                // ---- Gói dịch vụ
                ["ServicePackageBenefits.ServicePackageId"] = "Mã gói dịch vụ",
                ["ServicePackages.BillingCycle"] = "Chu kỳ thanh toán",
                ["ServicePackages.PackageCode"] = "Mã gói",
                ["ServicePackages.Scope"] = "Phạm vi áp dụng",
                ["ServicePackages.Price_Amount"] = "Giá gói",
                ["ServicePackages.Price_Currency"] = "Tiền tệ giá gói",

                // ---- Lịch sử kỹ năng
                ["SkillHistoryEntries.ChangeSource"] = "Nguồn thay đổi",
                ["SkillHistoryEntries.LevelAfter"] = "Cấp độ sau",
                ["SkillHistoryEntries.LevelBefore"] = "Cấp độ trước",
                ["SkillHistoryEntries.Outcome"] = "Kết quả xử lý",
                ["SkillHistoryEntries.RelatedRequestId"] = "Mã yêu cầu liên quan",
                ["SkillHistoryEntries.RelatedSubmissionId"] = "Mã bài nộp liên quan",
                ["SkillHistoryEntries.TenureEndUtc"] = "Kết thúc công tác (UTC)",
                ["SkillHistoryEntries.TenureStartUtc"] = "Bắt đầu công tác (UTC)",

                // ---- Yêu cầu nâng kỹ năng
                ["SkillLevelUpRequests.ApproverAccountId"] = "Mã tài khoản bảo lãnh",
                ["SkillLevelUpRequests.CurrentLevel"] = "Cấp độ hiện tại",
                ["SkillLevelUpRequests.RequestType"] = "Hình thức nâng cấp",

                // ---- Tệp lưu trữ
                ["StorageFiles.LocalFileId"] = "Mã tệp cục bộ",
                ["StorageFiles.OldFileId"] = "Mã tệp cũ",
                ["StorageFiles.StorageObjectRef"] = "Tham chiếu lưu trữ",
                ["StorageFiles.UploadedByAccountId"] = "Mã tài khoản tải lên",

                // ---- Đánh giá học viên
                ["StudentEvaluations.EvaluatedAtUtc"] = "Ngày đánh giá (UTC)",
                ["StudentEvaluations.EvaluationStatus"] = "Trạng thái đánh giá",
                ["StudentEvaluations.EvaluatorAccountId"] = "Mã người đánh giá",

                // ---- Đề cử học viên
                ["StudentNominations.Achievement"] = "Thành tích",
                ["StudentNominations.CreatedByAccountId"] = "Mã tài khoản tạo",
                ["StudentNominations.Skills"] = "Kỹ năng",
                ["StudentNominations.Source"] = "Nguồn đề cử",
                ["StudentNominations.StudentConsentConfirmed"] = "Học viên đồng ý chia sẻ",
                ["StudentNominations.TargetCompanyId"] = "Mã công ty nhận",
                ["StudentNominations.TargetPosition"] = "Vị trí ứng tuyển",
                ["StudentNominations.WorkflowStatus"] = "Trạng thái đề cử",

                // ---- Câu trả lời bài nộp / Bài nộp
                ["SubmissionAnswer.QuestionId"] = "Mã câu hỏi",
                ["SubmissionAnswer.SelectedOptionIndex"] = "Vị trí đáp án chọn",
                ["Submissions.SubmittedAtUtc"] = "Ngày nộp (UTC)",

                // ---- Câu hỏi kiểm tra
                ["TestQuestion.CorrectOptionIndex"] = "Vị trí đáp án đúng",
                ["TestQuestion.Option0"] = "Đáp án A",
                ["TestQuestion.Option1"] = "Đáp án B",
                ["TestQuestion.Option2"] = "Đáp án C",
                ["TestQuestion.Option3"] = "Đáp án D",
                ["TestQuestion.Points"] = "Điểm câu hỏi",
                ["TestQuestion.Prompt"] = "Nội dung câu hỏi",

                // ---- Kỹ năng người dùng
                ["UserSkillEndorsements.SkillProfileId"] = "Mã hồ sơ kỹ năng",
                ["UserSkillEndorsements.UserSkillRecordId"] = "Mã dòng kỹ năng",
                ["UserSkillRecords.SkillProfileId"] = "Mã hồ sơ kỹ năng"
            };

            AddAccountProfileLabels(labels);
            return labels;
        }

        /// <summary>
        /// Bảng Accounts (TPH) có mỗi loại tài khoản một bản sao cột Profile_*, EF đánh số đuôi để khỏi trùng tên.
        /// Thứ tự bản sao theo tên lớp: Admin, AdminCompany, AdminSchool, Staff, Student, Teacher, User.
        ///   - Profile_X            : bản 0 không có số đuôi, bản n có số đuôi n.
        ///   - Profile_Address_Y    : bản 0; từ bản 1 trở đi đổi thành Address_Profile_Address_Y, số đuôi = n - 1 (bản 1 không số).
        /// </summary>
        private static void AddAccountProfileLabels(Dictionary<string, string> labels)
        {
            string[] owners =
            [
                "Quản trị hệ thống", "Quản trị công ty", "Quản trị cơ sở đào tạo",
                "Nhân sự", "Học viên", "Giảng viên", "Người dùng"
            ];

            (string Column, string Label)[] profileFields =
            [
                ("Bio", "Tiểu sử"),
                ("CitizenId", "Số căn cước"),
                ("EducationJson", "Học vấn (JSON)"),
                ("Email", "Email"),
                ("FirstName", "Tên riêng"),
                ("GitHubUrl", "Liên kết GitHub"),
                ("ImageUrl", "Ảnh đại diện"),
                ("IsPublic", "Hồ sơ công khai"),
                ("LastName", "Họ"),
                ("LinkedInUrl", "Liên kết LinkedIn"),
                ("NickName", "Biệt danh"),
                ("PhoneNumber", "Số điện thoại")
            ];

            (string Column, string Label)[] addressFields =
            [
                ("City", "Thành phố"),
                ("Country", "Quốc gia"),
                ("Street", "Đường / số nhà")
            ];

            for (var set = 0; set < owners.Length; set++)
            {
                var owner = owners[set];
                var suffix = set == 0 ? "" : set.ToString();

                foreach (var (column, label) in profileFields)
                    labels[$"Accounts.Profile_{column}{suffix}"] = $"{label} - {owner}";

                foreach (var (column, label) in addressFields)
                {
                    var key = set == 0
                        ? $"Accounts.Profile_Address_{column}"
                        : $"Accounts.Address_Profile_Address_{column}{(set == 1 ? "" : (set - 1).ToString())}";
                    labels[key] = $"{label} - {owner}";
                }
            }
        }

        // Cột bóng do EF sinh thêm (vd: StudentId1, AccountId1) = tên cột gốc + số đuôi -> "<nhãn gốc> (phụ)".
        private static readonly Regex ShadowColumn = new(@"^(?<base>.*\D)(?<n>\d+)$", RegexOptions.Compiled);
        private static readonly Regex ShadowLabel = new(@"^(?<base>.+) \(phụ(?: (?<n>\d+))?\)$", RegexOptions.Compiled);

        // ------------------------------------------------------------------ API công khai trong nội bộ

        /// <summary>Chuẩn hóa Unicode (NFC) và cắt khoảng trắng, để chữ tiếng Việt gõ theo cách nào cũng so sánh được.</summary>
        public static string Key(string? value) =>
            (value ?? string.Empty).Normalize(NormalizationForm.FormC).Trim();

        /// <summary>Tên sheet hiển thị cho một bảng (chưa cắt/khử trùng, dùng MakeSheetName sau đó).</summary>
        public static string Sheet(string table) =>
            SheetLabels.TryGetValue(table, out var label) ? label : table;

        /// <summary>
        /// Tính nhãn cột cho toàn bộ cột của một bảng. Kết quả luôn duy nhất trong bảng:
        /// nếu hai cột trùng nhãn thì cột đứng sau (theo thứ tự chữ cái tên cột) quay về tên kỹ thuật.
        /// Make và Seeding gọi cùng hàm này nên luôn ra cùng kết quả.
        /// </summary>
        public static Dictionary<string, string> BuildColumnLabels(string table, IEnumerable<string> columns)
        {
            var ordered = columns.Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToList();

            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var mapped = new List<(string Column, string Label)>();

            foreach (var column in ordered)
            {
                var label = LookupColumnLabel(table, column);
                if (label is null)
                {
                    result[column] = column;          // không có nhãn: giữ tên kỹ thuật
                    used.Add(Key(column));
                }
                else
                {
                    mapped.Add((column, label));
                }
            }

            foreach (var (column, label) in mapped)
            {
                var finalLabel = label;
                if (!used.Add(Key(finalLabel)))
                {
                    finalLabel = column;              // trùng nhãn: quay về tên kỹ thuật
                    used.Add(Key(finalLabel));
                }
                result[column] = finalLabel;
            }
            return result;
        }

        /// <summary>Bỏ khoảng trắng, dấu " *" đánh dấu cột bắt buộc, và chuẩn hóa Unicode.</summary>
        public static string CleanHeader(string header)
        {
            header = Key(header);
            if (header.EndsWith('*')) header = header[..^1].TrimEnd();
            return header;
        }

        /// <summary>Đặt tên sheet hợp lệ cho Excel (tối đa 31 ký tự, bỏ ký tự cấm, không trùng).</summary>
        public static string MakeSheetName(string tableName, HashSet<string> used)
        {
            var clean = new string(Key(tableName).Where(ch => !"[]:*?/\\".Contains(ch)).ToArray());
            if (clean.Length == 0) clean = "Sheet";
            if (clean.Length > 31) clean = clean[..31];

            var name = clean;
            for (var i = 2; !used.Add(name); i++)
            {
                var suffix = $"_{i}";
                name = clean[..Math.Min(clean.Length, 31 - suffix.Length)] + suffix;
            }
            return name;
        }

        /// <summary>Từ tên sheet (có thể là tiếng Việt) suy ra tên bảng; không nhận ra thì coi như đã là tên kỹ thuật.</summary>
        public static string ResolveTable(string sheetName)
        {
            var key = Key(sheetName);
            foreach (var (table, label) in SheetLabels)
                if (string.Equals(Key(label), key, StringComparison.OrdinalIgnoreCase))
                    return table;
            return key;
        }

        /// <summary>Từ tiêu đề cột (có thể là tiếng Việt) suy ra tên cột CSDL; không nhận ra thì coi như đã là tên kỹ thuật.</summary>
        public static string ResolveColumn(string table, string header)
        {
            var key = CleanHeader(header);
            if (TryResolveDirect(table, key, out var column)) return column;

            // "<nhãn gốc> (phụ)" / "(phụ n)" -> tên cột gốc + số đuôi.
            var shadow = ShadowLabel.Match(key);
            if (shadow.Success && TryResolveDirect(table, shadow.Groups["base"].Value, out var baseColumn))
                return baseColumn + (shadow.Groups["n"].Success ? shadow.Groups["n"].Value : "1");

            return key;
        }

        // ------------------------------------------------------------------ nội bộ

        private static bool TryResolveDirect(string table, string label, out string column)
        {
            var prefix = table + ".";
            foreach (var (tableColumn, tableLabel) in TableColumnLabels)
                if (tableColumn.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(Key(tableLabel), label, StringComparison.OrdinalIgnoreCase))
                {
                    column = tableColumn[prefix.Length..];
                    return true;
                }

            foreach (var (commonColumn, commonLabel) in CommonColumnLabels)
                if (string.Equals(Key(commonLabel), label, StringComparison.OrdinalIgnoreCase))
                {
                    column = commonColumn;
                    return true;
                }

            column = string.Empty;
            return false;
        }

        private static bool TryGetDirectLabel(string table, string column, out string label) =>
            TableColumnLabels.TryGetValue($"{table}.{column}", out label!) ||
            CommonColumnLabels.TryGetValue(column, out label!);

        private static string? LookupColumnLabel(string table, string column)
        {
            string? label;
            if (TryGetDirectLabel(table, column, out var direct))
            {
                label = direct;
            }
            else
            {
                // Cột bóng (StudentId1...): dùng nhãn của cột gốc kèm " (phụ)".
                var shadow = ShadowColumn.Match(column);
                if (!shadow.Success || !TryGetDirectLabel(table, shadow.Groups["base"].Value, out var baseLabel))
                    return null;

                var n = int.Parse(shadow.Groups["n"].Value);
                label = n == 1 ? $"{Key(baseLabel)} (phụ)" : $"{Key(baseLabel)} (phụ {n})";
            }

            label = Key(label).TrimEnd('*').TrimEnd();
            return label.Length == 0 ? null : label;
        }
    }
}