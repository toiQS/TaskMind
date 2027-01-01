using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    public class CompanyMember : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid CompanyId { get; private set; }
        public CompanyType Type { get; private set; } = CompanyType.None;
        [ForeignKey(nameof(User))]
        public User User { get; private set; } = null!;
        [ForeignKey(nameof(Company))]
        public Company Company { get; private set; } = null!;
        public bool CanLeave { get; private set; } = false;

        private CompanyMember() { }

        private CompanyMember(Guid userId, Guid companyId, CompanyType type)
        {
            UserId = userId;
            CompanyId = companyId;
            Type = type;
            CanLeave = false;
        }

        internal static ServiceResult<CompanyMember> AddMember(Guid userId, Guid companyId, CompanyType type)
        {
            if (userId.Equals(Guid.Empty)) return ServiceResult<CompanyMember>.Failure("");
            if (companyId.Equals(Guid.Empty)) return ServiceResult<CompanyMember>.Failure("");
            if (type.Equals(CompanyType.None)) return ServiceResult<CompanyMember>.Failure("");
            return ServiceResult<CompanyMember>.Success(new CompanyMember(userId, companyId, type));
        }

        public bool IsIntern { get; private set; }
        internal void MarkIntern() => IsIntern = true;

        internal void Promote()
        {
            IsIntern = false;
            StartsFromLowest = true;
            MarkUpdated();
        }

        internal void Rejoin(bool isIntern)
        {
            Type = CompanyType.Staff;
            IsIntern = isIntern;
            CanLeave = false;
            UpdateStatus(EntityStatus.Active);
        }

        /// <summary>Được giữ lại từ thực tập sinh: dự án chung đầu tiên phải ở vị trí thấp nhất.</summary>
        public bool StartsFromLowest { get; private set; }

        internal void ChangeType(CompanyType type)
        {
            Type = type;
            MarkUpdated();
        }

        internal void AllowLeave() { CanLeave = true; MarkUpdated(); }

        internal ServiceResult<CompanyMember> LeaveCompany()
        {
            if (!CanLeave) return ServiceResult<CompanyMember>.Failure();
            if (Status != EntityStatus.Active)
                return ServiceResult<CompanyMember>.Failure("");
            UpdateStatus(EntityStatus.Paused);
            return ServiceResult<CompanyMember>.Success(this);
        }
    }
