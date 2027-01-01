using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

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
