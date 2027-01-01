using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups
{
    #region student nomination
    /// <summary>Cố vấn tiến cử sinh viên cho công ty đối tác.</summary>
    public class StudentNomination : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid ContractId { get; private set; }
        public Guid SchoolId { get; private set; }
        public Guid CompanyId { get; private set; }
        public Guid StudentUserId { get; private set; }
        public Guid AdviserUserId { get; private set; }
        public string Recommendation { get; private set; } = string.Empty;
        public NominationStatus Progress { get; private set; }
        public SchoolOversight Oversight { get; private set; }
        /// <summary>Nhà trường tạm giữ quá trình.</summary>
        public bool IsOnHold { get; private set; }
        public string? SchoolNote { get; private set; }
        public Guid? ApplicationId { get; private set; }

        private bool IsOpen => Progress is NominationStatus.AwaitingStudent
            or NominationStatus.Submitted or NominationStatus.Accepted;

        private StudentNomination() { }

        /// <param name="existing">Các tiến cử đã có của hợp đồng này.</param>
        public static ServiceResult<StudentNomination> Create(PartnershipContract contract, School school,
            Guid adviserUserId, Guid studentUserId, string recommendation,
            IEnumerable<StudentNomination> existing, DateTime nowUtc)
        {
            if (contract is null || school is null || contract.SchoolId != school.Id ||
                !school.AdvisesStudent(adviserUserId, studentUserId))
                return ServiceResult<StudentNomination>.Forbidden("Chỉ tiến cử được sinh viên mình cố vấn.");
            if (!contract.IsInForce(nowUtc))
                return ServiceResult<StudentNomination>.Failure("Hợp đồng đối tác không trong thời gian hiệu lực.");
            if (string.IsNullOrWhiteSpace(recommendation))
                return ServiceResult<StudentNomination>.Failure("Phải có nội dung tiến cử.");
            if (existing.Any(n => n.ContractId == contract.Id && n.StudentUserId == studentUserId && n.IsOpen))
                return ServiceResult<StudentNomination>.Failure("Sinh viên đang có tiến cử chưa kết thúc.");

            return ServiceResult<StudentNomination>.Success(new StudentNomination
            {
                ContractId = contract.Id,
                SchoolId = school.Id,
                CompanyId = contract.CompanyId,
                StudentUserId = studentUserId,
                AdviserUserId = adviserUserId,
                Recommendation = recommendation.Trim()
            });
        }

        /// <summary>Sinh viên đồng ý thì hồ sơ mới được gửi cho công ty.</summary>
        public ServiceResult RespondAsStudent(Guid userId, bool agree)
        {
            if (userId != StudentUserId) return ServiceResult.Forbidden(Denied);
            return Move(NominationStatus.AwaitingStudent,
                agree ? NominationStatus.Submitted : NominationStatus.Withdrawn);
        }

        public ServiceResult RespondAsCompany(PartnershipContract contract, Company company, Guid actorUserId,
            bool accept, DateTime nowUtc)
        {
            if (!IsRecruiter(company, actorUserId)) return ServiceResult.Forbidden(Denied);
            if (contract is null || contract.Id != ContractId || (accept && !contract.IsInForce(nowUtc)))
                return ServiceResult.Conflict("Hợp đồng đối tác không còn hiệu lực.");
            return Move(NominationStatus.Submitted,
                accept ? NominationStatus.Accepted : NominationStatus.Rejected);
        }

        /// <summary>Gắn hồ sơ ứng tuyển để theo dõi phỏng vấn và kết quả.</summary>
        public ServiceResult LinkApplication(JobPosting posting, Guid applicationId)
        {
            var application = posting?.Applications.FirstOrDefault(a => a.Id == applicationId);
            if (Progress != NominationStatus.Accepted || IsOnHold || posting?.CompanyId != CompanyId ||
                application?.UserId != StudentUserId)
                return ServiceResult.Failure("Hồ sơ không khớp với tiến cử.");
            ApplicationId = applicationId;
            MarkUpdated();
            return ServiceResult.Success();
        }

        public ServiceResult Complete(Company company, Guid actorUserId) =>
            IsRecruiter(company, actorUserId)
                ? Move(NominationStatus.Accepted, NominationStatus.Completed)
                : ServiceResult.Forbidden(Denied);

        #region nhà trường
        /// <summary>Admin trường chọn: không tham gia, theo dõi hoặc can thiệp.</summary>
        public ServiceResult SetOversight(School school, Guid actorUserId, SchoolOversight oversight)
        {
            if (!IsSchoolAdmin(school, actorUserId)) return ServiceResult.Forbidden(Denied);
            if (!Enum.IsDefined(oversight)) return ServiceResult.Failure("Mức tham gia không hợp lệ.");
            Oversight = oversight;
            if (oversight != SchoolOversight.Intervene) IsOnHold = false;
            MarkUpdated();
            return ServiceResult.Success();
        }

        public bool CanSchoolView(School school, Guid userId) =>
            school?.Id == SchoolId && (userId == AdviserUserId ||
                (Oversight != SchoolOversight.None && school.IsSchoolAdmin(userId)));

        public ServiceResult Hold(School school, Guid actorUserId, bool hold, string note) =>
            Intervene(school, actorUserId, note, () => IsOnHold = hold);

        public ServiceResult Stop(School school, Guid actorUserId, string note) =>
            Intervene(school, actorUserId, note, () => Progress = NominationStatus.Stopped);

        private ServiceResult Intervene(School school, Guid actorUserId, string note, Action action)
        {
            if (!IsSchoolAdmin(school, actorUserId) || Oversight != SchoolOversight.Intervene)
                return ServiceResult.Forbidden("Cần bật chế độ can thiệp.");
            if (!IsOpen || string.IsNullOrWhiteSpace(note))
                return ServiceResult.Failure("Tiến cử đã kết thúc hoặc thiếu lý do.");
            SchoolNote = note.Trim();
            action();
            MarkUpdated();
            return ServiceResult.Success();
        }
        #endregion

        private bool IsSchoolAdmin(School school, Guid userId) =>
            school?.Id == SchoolId && school.IsSchoolAdmin(userId);

        private bool IsRecruiter(Company company, Guid userId) =>
            company?.Id == CompanyId &&
            company.CanRecruit(userId);

        private ServiceResult Move(NominationStatus from, NominationStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái tiến cử không phù hợp.");
            if (IsOnHold) return ServiceResult.Conflict("Nhà trường đang tạm giữ quá trình.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    #region support request
    /// <summary>Yêu cầu hỗ trợ tới công ty đối tác, hoặc tới nền tảng (ToCompanyId = null).</summary>
    public class SupportRequest : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid ContractId { get; private set; }
        public Guid FromCompanyId { get; private set; }
        public Guid? ToCompanyId { get; private set; }
        public SupportCategory Category { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public DateTime? NeededByUtc { get; private set; }
        public SupportStatus Progress { get; private set; }

        private SupportRequest() { }

        private static bool CanAct(Company? company, Guid userId) =>
            company is not null && company.CanManageProjects(userId);

        public static ServiceResult<SupportRequest> ToPartner(CooperationContract contract, Company from,
            Guid actorUserId, SupportCategory category, string title, string description,
            DateTime? neededByUtc, DateTime nowUtc)
        {
            if (contract is null || !CanAct(from, actorUserId) ||
                (from.Id != contract.CompanyAId && from.Id != contract.CompanyBId))
                return ServiceResult<SupportRequest>.Forbidden(Denied);
            var to = from.Id == contract.CompanyAId ? contract.CompanyBId : contract.CompanyAId;
            return Create(contract, from.Id, to, category, title, description, neededByUtc, nowUtc);
        }

        public static ServiceResult<SupportRequest> ToPlatform(PlatformContract contract, Company from,
            Guid actorUserId, SupportCategory category, string title, string description,
            DateTime? neededByUtc, DateTime nowUtc) =>
            contract is not null && CanAct(from, actorUserId) && contract.CompanyId == from.Id
                ? Create(contract, from.Id, null, category, title, description, neededByUtc, nowUtc)
                : ServiceResult<SupportRequest>.Forbidden(Denied);

        private static ServiceResult<SupportRequest> Create(Contract contract, Guid from, Guid? to,
            SupportCategory category, string title, string description, DateTime? neededByUtc, DateTime nowUtc)
        {
            if (!contract.IsInForce(nowUtc))
                return ServiceResult<SupportRequest>.Failure("Hợp đồng không trong thời gian hiệu lực.");
            if (!Enum.IsDefined(category) || string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(description) || neededByUtc <= nowUtc)
                return ServiceResult<SupportRequest>.Failure("Nội dung yêu cầu không hợp lệ.");
            return ServiceResult<SupportRequest>.Success(new SupportRequest
            {
                ContractId = contract.Id,
                FromCompanyId = from,
                ToCompanyId = to,
                Category = category,
                Title = title.Trim(),
                Description = description.Trim(),
                NeededByUtc = neededByUtc
            });
        }

        /// <summary>Công ty nhận yêu cầu chấp nhận hoặc từ chối.</summary>
        public ServiceResult Respond(Company receiver, Guid actorUserId, bool accept) =>
            IsReceiver(receiver, actorUserId)
                ? Move(SupportStatus.Sent, accept ? SupportStatus.Accepted : SupportStatus.Rejected)
                : ServiceResult.Forbidden(Denied);

        public ServiceResult Deliver(Company receiver, Guid actorUserId) =>
            IsReceiver(receiver, actorUserId)
                ? Move(SupportStatus.Accepted, SupportStatus.Delivered)
                : ServiceResult.Forbidden(Denied);

        public ServiceResult RespondAsPlatform(Admin admin, bool accept) =>
            IsPlatform(admin)
                ? Move(SupportStatus.Sent, accept ? SupportStatus.Accepted : SupportStatus.Rejected)
                : ServiceResult.Forbidden(Denied);

        public ServiceResult DeliverAsPlatform(Admin admin) =>
            IsPlatform(admin)
                ? Move(SupportStatus.Accepted, SupportStatus.Delivered)
                : ServiceResult.Forbidden(Denied);

        public string? DeliveryRejectionReason { get; private set; }

        /// <summary>Bàn giao chưa đạt: trả về cho bên hỗ trợ làm lại.</summary>
        public ServiceResult RejectDelivery(Company sender, Guid actorUserId, string reason)
        {
            if (sender?.Id != FromCompanyId || !CanAct(sender, actorUserId))
                return ServiceResult.Forbidden(Denied);
            if (string.IsNullOrWhiteSpace(reason)) return ServiceResult.Failure("Phải nêu lý do.");
            var result = Move(SupportStatus.Delivered, SupportStatus.Accepted);
            if (result.IsSuccess) DeliveryRejectionReason = reason.Trim();
            return result;
        }

        /// <summary>Bên gửi nghiệm thu.</summary>
        public ServiceResult Confirm(Company sender, Guid actorUserId) =>
            sender?.Id == FromCompanyId && CanAct(sender, actorUserId)
                ? Move(SupportStatus.Delivered, SupportStatus.Completed)
                : ServiceResult.Forbidden(Denied);

        public ServiceResult Cancel(Company sender, Guid actorUserId) =>
            sender?.Id == FromCompanyId && CanAct(sender, actorUserId)
                ? Move(SupportStatus.Sent, SupportStatus.Cancelled)
                : ServiceResult.Forbidden(Denied);

        private bool IsReceiver(Company company, Guid userId) =>
            ToCompanyId is not null && company?.Id == ToCompanyId && CanAct(company, userId);

        private bool IsPlatform(Admin admin) => ToCompanyId is null && admin is { Status: EntityStatus.Active };

        private ServiceResult Move(SupportStatus from, SupportStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái yêu cầu không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion

    #region platform fee
    /// <summary>Khoản phí nền tảng thu theo hợp đồng.</summary>
    public class PlatformFee : EntityBase
    {
        public Guid ContractId { get; private set; }
        public PlatformFeeKind Kind { get; private set; }
        /// <summary>Mã giao dịch, kỳ "yyyy-MM" hoặc mã chiến dịch; cần chỉ mục duy nhất cùng ContractId, Kind.</summary>
        public string Reference { get; private set; } = string.Empty;
        public decimal Amount { get; private set; }
        public FeeStatus Progress { get; private set; }

        private PlatformFee() { }

        /// <param name="transactionValue">Chỉ dùng cho phí giao dịch.</param>
        public static ServiceResult<PlatformFee> Charge(PlatformContract contract, PlatformFeeKind kind,
            string reference, DateTime occurredAtUtc, IEnumerable<PlatformFee> existing,
            decimal transactionValue = 0)
        {
            if (contract is null || !contract.IsInForce(occurredAtUtc))
                return ServiceResult<PlatformFee>.Failure("Không có hợp đồng hiệu lực tại thời điểm phát sinh.");
            if (!Enum.IsDefined(kind) || string.IsNullOrWhiteSpace(reference) || transactionValue < 0)
                return ServiceResult<PlatformFee>.Failure("Thông tin phí không hợp lệ.");
            var key = reference.Trim();
            if (existing.Any(f => f.ContractId == contract.Id && f.Kind == kind && f.Reference == key &&
                    f.Progress != FeeStatus.Cancelled))
                return ServiceResult<PlatformFee>.Failure("Khoản phí này đã được tính.");

            var amount = kind switch
            {
                PlatformFeeKind.Transaction => contract.FixedTransactionFee ??
                    Math.Round(transactionValue * contract.TransactionRatePercent / 100m, 2),
                PlatformFeeKind.Cooperation => contract.CooperationFee,
                PlatformFeeKind.Maintenance => contract.MonthlyMaintenanceFee,
                _ => contract.AdvertisingFee
            };
            if (amount <= 0) return ServiceResult<PlatformFee>.Failure("Không phát sinh phí.");

            return ServiceResult<PlatformFee>.Success(new PlatformFee
            { ContractId = contract.Id, Kind = kind, Reference = key, Amount = amount });
        }

        public ServiceResult MarkPaid(Admin admin) => Move(admin, FeeStatus.Paid);
        public ServiceResult Cancel(Admin admin) => Move(admin, FeeStatus.Cancelled);

        private ServiceResult Move(Admin admin, FeeStatus to)
        {
            if (admin is not { Status: EntityStatus.Active })
                return ServiceResult.Forbidden("Bạn không có quyền thực hiện thao tác này.");
            if (Progress != FeeStatus.Unpaid) return ServiceResult.Conflict("Khoản phí đã được xử lý.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion
}
