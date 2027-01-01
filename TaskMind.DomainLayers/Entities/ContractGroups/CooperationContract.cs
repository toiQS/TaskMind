using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

    /// <summary>Hợp đồng hợp tác giữa hai công ty: cho phép gửi yêu cầu hỗ trợ.</summary>
    public class CooperationContract : Contract
    {
        public Guid CompanyAId { get; private set; }
        public Guid CompanyBId { get; private set; }
        public string Scope { get; private set; } = string.Empty;

        private CooperationContract() { }

        internal static ServiceResult<CooperationContract> Create(Guid companyAId, Guid companyBId,
            string number, string title, string scope, DateTime effectiveUtc, DateTime? expiryUtc, string fileId)
        {
            if (companyBId == Guid.Empty || companyAId == companyBId || string.IsNullOrWhiteSpace(scope))
                return ServiceResult<CooperationContract>.Failure("Đối tác hoặc phạm vi hợp tác không hợp lệ.");
            var contract = new CooperationContract
            { CompanyAId = companyAId, CompanyBId = companyBId, Scope = scope.Trim() };
            var result = contract.Initialize(number, title, effectiveUtc, expiryUtc, fileId);
            return result.IsSuccess
                ? ServiceResult<CooperationContract>.Success(contract)
                : ServiceResult<CooperationContract>.Failure(result.Message);
        }
    }
