using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ExperienceGroups;

    /// <summary>Kinh nghiệm làm việc, chỉ sinh từ hợp đồng lao động (người dùng không tự nhập).</summary>
    public class WorkExperience : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid ContractId { get; private set; }
        public Guid CompanyId { get; private set; }
        public string CompanyName { get; private set; } = string.Empty;
        public string Position { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;
        public DateTime StartDateUtc { get; private set; }
        public DateTime? EndDateUtc { get; private set; }

        private WorkExperience() { }

        /// <summary>Gọi khi hợp đồng có hiệu lực.</summary>
        public static ServiceResult<WorkExperience> FromContract(LaborContract contract, Company company,
            DateTime nowUtc)
        {
            if (contract is null || company is null || contract.CompanyId != company.Id ||
                contract.Progress is not (ContractStatus.Active or ContractStatus.Expired or ContractStatus.Terminated))
                return ServiceResult<WorkExperience>.Failure("Hợp đồng chưa đủ điều kiện ghi kinh nghiệm.");

            return ServiceResult<WorkExperience>.Success(new WorkExperience
            {
                UserId = contract.UserId,
                ContractId = contract.Id,
                CompanyId = company.Id,
                CompanyName = company.CompanyName,
                Position = contract.Position,
                Description = contract.JobDescription,
                StartDateUtc = contract.EffectiveDateUtc,
                EndDateUtc = contract.EndedAt(nowUtc)
            });
        }

        /// <summary>Gọi khi hợp đồng bị chấm dứt hoặc hết hạn.</summary>
        public ServiceResult Sync(LaborContract contract, DateTime nowUtc)
        {
            if (contract is null || contract.Id != ContractId)
                return ServiceResult.Failure("Hợp đồng không khớp.");
            EndDateUtc = contract.EndedAt(nowUtc);
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
