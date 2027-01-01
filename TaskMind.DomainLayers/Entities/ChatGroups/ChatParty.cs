using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ChatGroups;

    /// <summary>Một bên trao đổi: công ty hoặc cơ sở đào tạo.</summary>
    public sealed class ChatParty
    {
        private readonly Func<Guid, bool> _isStaff;
        private readonly Func<IEnumerable<Guid>> _owners;

        public Guid Id { get; }
        public bool IsCompany { get; }
        internal bool IsStaff(Guid userId) => _isStaff(userId);
        /// <summary>Chủ sở hữu công ty hoặc Admin trường.</summary>
        internal IEnumerable<Guid> OwnerUserIds => _owners();
        internal bool IsOwner(Guid userId) => IsStaff(userId) && OwnerUserIds.Contains(userId);

        private ChatParty(Guid id, bool isCompany, Func<Guid, bool> isStaff, Func<IEnumerable<Guid>> owners) =>
            (Id, IsCompany, _isStaff, _owners) = (id, isCompany, isStaff, owners);

        public static ChatParty Of(Company company) => new(company.Id, true, company.IsWorkingMember,
            () => company.Members
                .Where(m => m.Type == CompanyType.Owner && m.Status == EntityStatus.Active)
                .Select(m => m.UserId));

        public static ChatParty Of(School school) =>
            new(school.Id, false, school.IsStaff, school.AdminUserIds);
    }
