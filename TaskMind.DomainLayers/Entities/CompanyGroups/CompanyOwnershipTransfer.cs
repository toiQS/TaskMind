using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>Lịch sử chuyển quyền sở hữu công ty.</summary>
    public class OwnershipTransfer : EntityBase
    {
        public Guid CompanyId { get; private set; }
        [ForeignKey(nameof(CompanyId))]
        public Company Company { get; private set; } = null!;
        public Guid? FromUserId { get; private set; }
        [ForeignKey(nameof(FromUserId))]
        public User? FromUser { get; private set; }
        public Guid ToUserId { get; private set; }
        [ForeignKey(nameof(ToUserId))]
        public User ToUser { get; private set; } = null!;
        public Guid? ForcedByUserId { get; private set; }
        [ForeignKey(nameof(ForcedByUserId))]
        public Admin? ForcedByAdmin { get; private set; }
        public string? Reason { get; private set; }

        private OwnershipTransfer() { }
        internal OwnershipTransfer(Guid companyId, Guid? fromUserId, Guid toUserId, Guid? forcedByUserId, string? reason)
        {
            CompanyId = companyId;
            FromUserId = fromUserId;
            ToUserId = toUserId;
            ForcedByUserId = forcedByUserId;
            Reason = reason;
        }
    }
