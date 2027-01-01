using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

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
