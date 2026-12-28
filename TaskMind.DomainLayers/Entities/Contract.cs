using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    #region contract
    /// <summary>Phần chung của hợp đồng. Bên A luôn là công ty lập hợp đồng.</summary>
    public abstract class Contract : EntityBase
    {
        public string ContractNumber { get; private set; } = string.Empty;
        public string Title { get; private set; } = string.Empty;
        public DateTime EffectiveDateUtc { get; private set; }
        /// <summary>null là không xác định thời hạn.</summary>
        public DateTime? ExpiryDateUtc { get; private set; }
        /// <summary>Tệp hợp đồng trên kho lưu trữ.</summary>
        public string FileId { get; private set; } = string.Empty;
        public ContractStatus Progress { get; private set; }
        public Guid? SignedByAUserId { get; private set; }
        public DateTime? SignedByAAtUtc { get; private set; }
        public Guid? SignedByBUserId { get; private set; }
        public DateTime? SignedByBAtUtc { get; private set; }
        public DateTime? TerminatedAtUtc { get; private set; }
        public string? TerminationReason { get; private set; }

        protected Contract() { }

        protected ServiceResult Initialize(string number, string title, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId)
        {
            if (string.IsNullOrWhiteSpace(number) || string.IsNullOrWhiteSpace(title) ||
                string.IsNullOrWhiteSpace(fileId))
                return ServiceResult.Failure("Số hợp đồng, tiêu đề và tệp đính kèm không được để trống.");
            if (expiryUtc <= effectiveUtc)
                return ServiceResult.Failure("Ngày hết hạn phải sau ngày hiệu lực.");
            ContractNumber = number.Trim();
            Title = title.Trim();
            EffectiveDateUtc = effectiveUtc;
            ExpiryDateUtc = expiryUtc;
            FileId = fileId;
            return ServiceResult.Success();
        }

        /// <summary>Ngày kết thúc thực tế (chấm dứt sớm hoặc hết hạn).</summary>
        public DateTime? EndedAt(DateTime nowUtc) =>
            TerminatedAtUtc ?? (ExpiryDateUtc <= nowUtc ? ExpiryDateUtc : null);

        internal ServiceResult Submit() => Move(Progress == ContractStatus.Draft, ContractStatus.PendingSignature);

        internal ServiceResult Cancel() => Move(
            Progress is ContractStatus.Draft or ContractStatus.PendingSignature, ContractStatus.Cancelled);

        internal ServiceResult Sign(ContractSide side, Guid userId, DateTime nowUtc)
        {
            if (Progress != ContractStatus.PendingSignature)
                return ServiceResult.Conflict("Hợp đồng không chờ ký.");
            if ((side == ContractSide.A ? SignedByAUserId : SignedByBUserId) is not null)
                return ServiceResult.Conflict("Bên này đã ký.");

            if (side == ContractSide.A) { SignedByAUserId = userId; SignedByAAtUtc = nowUtc; }
            else { SignedByBUserId = userId; SignedByBAtUtc = nowUtc; }

            if (SignedByAUserId is not null && SignedByBUserId is not null)
                Progress = ContractStatus.Active;
            MarkUpdated();
            return ServiceResult.Success("Ký hợp đồng thành công.");
        }

        internal ServiceResult Terminate(string reason, DateTime nowUtc)
        {
            if (Progress != ContractStatus.Active) return ServiceResult.Conflict("Hợp đồng không còn hiệu lực.");
            if (string.IsNullOrWhiteSpace(reason)) return ServiceResult.Failure("Phải nêu lý do chấm dứt.");
            TerminationReason = reason.Trim();
            TerminatedAtUtc = nowUtc;
            return Move(true, ContractStatus.Terminated);
        }

        /// <summary>Tác vụ nền gọi để đánh dấu hết hạn.</summary>
        public ServiceResult Expire(DateTime nowUtc) => Move(
            Progress == ContractStatus.Active && ExpiryDateUtc <= nowUtc, ContractStatus.Expired);

        private ServiceResult Move(bool allowed, ContractStatus to)
        {
            if (!allowed) return ServiceResult.Conflict("Trạng thái hợp đồng không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    /// <summary>Hợp đồng lao động: công ty (A) và người dùng (B).</summary>
    public class LaborContract : Contract
    {
        public Guid CompanyId { get; private set; }
        public Guid UserId { get; private set; }
        public Guid? ApplicationId { get; private set; }
        public string Position { get; private set; } = string.Empty;
        public string JobDescription { get; private set; } = string.Empty;
        public string WorkingSchedule { get; private set; } = string.Empty;
        public decimal Salary { get; private set; }

        private LaborContract() { }

        internal static ServiceResult<LaborContract> Create(Guid companyId, Guid userId, Guid? applicationId,
            string number, string position, string jobDescription, string workingSchedule, decimal salary,
            DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (userId == Guid.Empty || string.IsNullOrWhiteSpace(position) ||
                string.IsNullOrWhiteSpace(jobDescription) || string.IsNullOrWhiteSpace(workingSchedule) || salary < 0)
                return ServiceResult<LaborContract>.Failure("Thông tin hợp đồng lao động không hợp lệ.");

            var contract = new LaborContract
            {
                CompanyId = companyId,
                UserId = userId,
                ApplicationId = applicationId,
                Position = position.Trim(),
                JobDescription = jobDescription.Trim(),
                WorkingSchedule = workingSchedule.Trim(),
                Salary = salary
            };
            var result = contract.Initialize(number, $"Hợp đồng lao động - {position.Trim()}",
                effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<LaborContract>.Success(contract)
                : ServiceResult<LaborContract>.Failure(result.Message);
        }
    }

    /// <summary>Hợp đồng kinh tế giữa hai công ty.</summary>
    public class EconomicContract : Contract
    {
        public Guid CompanyAId { get; private set; }
        public Guid CompanyBId { get; private set; }
        public decimal Value { get; private set; }

        private EconomicContract() { }

        internal static ServiceResult<EconomicContract> Create(Guid companyAId, Guid companyBId, string number,
            string title, decimal value, DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (companyBId == Guid.Empty || companyAId == companyBId || value < 0)
                return ServiceResult<EconomicContract>.Failure("Hai bên hoặc giá trị hợp đồng không hợp lệ.");
            var contract = new EconomicContract { CompanyAId = companyAId, CompanyBId = companyBId, Value = value };
            var result = contract.Initialize(number, title, effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<EconomicContract>.Success(contract)
                : ServiceResult<EconomicContract>.Failure(result.Message);
        }
    }

    /// <summary>Hợp đồng đối tác: công ty (A) và cơ sở đào tạo (B).</summary>
    public class PartnershipContract : Contract
    {
        public Guid CompanyId { get; private set; }
        public Guid SchoolId { get; private set; }
        public string Scope { get; private set; } = string.Empty;

        private PartnershipContract() { }

        internal static ServiceResult<PartnershipContract> Create(Guid companyId, Guid schoolId, string number,
            string title, string scope, DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (schoolId == Guid.Empty || string.IsNullOrWhiteSpace(scope))
                return ServiceResult<PartnershipContract>.Failure("Trường hoặc phạm vi hợp tác không hợp lệ.");
            var contract = new PartnershipContract
            { CompanyId = companyId, SchoolId = schoolId, Scope = scope.Trim() };
            var result = contract.Initialize(number, title, effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<PartnershipContract>.Success(contract)
                : ServiceResult<PartnershipContract>.Failure(result.Message);
        }
    }
    #endregion

    #region contracting service
    /// <summary>Phân quyền hợp đồng: HR được soạn HĐ lao động; chỉ Owner ký thay công ty.</summary>
    public static class Contracting
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool IsOwner(Company? company, Guid userId) =>
            company is not null && company.HasRole(userId, CompanyType.Owner);

        private static bool CanDraftLabor(Company? company, Guid userId) =>
            company is not null && company.HasRole(userId, CompanyType.Owner, CompanyType.Admin, CompanyType.HR);

        public static ServiceResult<LaborContract> DraftLabor(Company company, Guid actorUserId, Guid userId,
            Guid? applicationId, string number, string position, string jobDescription, string workingSchedule,
            decimal salary, DateTime effectiveUtc, DateTime? expiryUtc, string fileId) =>
            CanDraftLabor(company, actorUserId)
                ? LaborContract.Create(company.Id, userId, applicationId, number, position, jobDescription,
                    workingSchedule, salary, effectiveUtc, expiryUtc, fileId)
                : ServiceResult<LaborContract>.Forbidden(Denied);

        public static ServiceResult<EconomicContract> DraftEconomic(Company companyA, Guid actorUserId,
            Guid companyBId, string number, string title, decimal value, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(companyA, actorUserId)
                ? EconomicContract.Create(companyA.Id, companyBId, number, title, value,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<EconomicContract>.Forbidden(Denied);

        public static ServiceResult<PartnershipContract> DraftPartnership(Company company, Guid actorUserId,
            Guid schoolId, string number, string title, string scope, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(company, actorUserId)
                ? PartnershipContract.Create(company.Id, schoolId, number, title, scope,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<PartnershipContract>.Forbidden(Denied);

        /// <summary>Công ty bên A gửi hợp đồng đi ký.</summary>
        public static ServiceResult Submit(Contract contract, Company companyA, Guid actorUserId) =>
            IsPartyA(contract, companyA, actorUserId) ? contract.Submit() : ServiceResult.Forbidden(Denied);

        public static ServiceResult Cancel(Contract contract, Company companyA, Guid actorUserId) =>
            IsPartyA(contract, companyA, actorUserId) ? contract.Cancel() : ServiceResult.Forbidden(Denied);

        public static ServiceResult SignAsCompanyA(Contract contract, Company companyA, Guid ownerUserId,
            DateTime nowUtc) =>
            IsOwner(companyA, ownerUserId) && PartyA(contract) == companyA.Id
                ? contract.Sign(ContractSide.A, ownerUserId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult SignAsEmployee(LaborContract contract, User user, DateTime nowUtc) =>
            contract is not null && user is { Status: EntityStatus.Active } && contract.UserId == user.Id
                ? contract.Sign(ContractSide.B, user.Id, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult SignAsCompanyB(EconomicContract contract, Company companyB, Guid ownerUserId,
            DateTime nowUtc) =>
            contract is not null && IsOwner(companyB, ownerUserId) && contract.CompanyBId == companyB.Id
                ? contract.Sign(ContractSide.B, ownerUserId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        /// <param name="isSchoolAdmin">Tầng ứng dụng xác định từ thành viên trường.</param>
        public static ServiceResult SignAsSchool(PartnershipContract contract, Guid schoolId, Guid userId,
            bool isSchoolAdmin, DateTime nowUtc) =>
            contract is not null && isSchoolAdmin && contract.SchoolId == schoolId
                ? contract.Sign(ContractSide.B, userId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        /// <summary>Chấm dứt từ phía công ty A.</summary>
        public static ServiceResult Terminate(Contract contract, Company companyA, Guid ownerUserId,
            string reason, DateTime nowUtc) =>
            IsOwner(companyA, ownerUserId) && PartyA(contract) == companyA.Id
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);

        private static bool IsPartyA(Contract contract, Company company, Guid userId) =>
            company is not null && PartyA(contract) == company.Id &&
            (contract is LaborContract ? CanDraftLabor(company, userId) : IsOwner(company, userId));

        private static Guid? PartyA(Contract contract) => contract switch
        {
            LaborContract c => c.CompanyId,
            EconomicContract c => c.CompanyAId,
            PartnershipContract c => c.CompanyId,
            _ => null
        };
    }
    #endregion
}