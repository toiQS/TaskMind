using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    #region chat enums
    public enum ChatKind { Leadership, Department, Project, Partner, Recruitment, Direct, Group }

    public enum PartnerChatRequestStatus { Pending, Accepted, Rejected, Cancelled }
    #endregion
}

namespace TaskMind.DomainLayers.Entities
{
    #region chat
    public class Chat : EntityBase
    {
        public ChatKind Kind { get; private set; }
        public string Name { get; private set; } = string.Empty;
        /// <summary>Id công ty/trường (lãnh đạo), phòng ban, dự án, ứng viên hoặc yêu cầu đối tác.</summary>
        public Guid ScopeId { get; private set; }
        public Guid? CompanyId { get; private set; }
        public Guid? SchoolId { get; private set; }
        /// <summary>Khóa duy nhất của hội thoại 1-1; cần chỉ mục duy nhất.</summary>
        public string? DirectKey { get; private set; }
        public bool IsClosed { get; private set; }

        private readonly List<ChatMember> _members = new();
        public IReadOnlyCollection<ChatMember> Members => _members.AsReadOnly();
        [NotMapped]
        public IReadOnlyCollection<Guid> MemberIds =>
            _members.Where(m => m.IsActive).Select(m => m.AccountId).ToArray();

        private readonly List<Message> _messages = new();
        public IReadOnlyCollection<Message> Messages => _messages.AsReadOnly();

        private Chat() { }

        internal static Chat Create(ChatKind kind, Guid scopeId, string name,
            Guid? companyId = null, Guid? schoolId = null) =>
            new() { Kind = kind, ScopeId = scopeId, Name = name, CompanyId = companyId, SchoolId = schoolId };

        /// <summary>Người dùng với người dùng. existing: hội thoại có cùng DirectKey, nếu đã có.</summary>
        public static ServiceResult<Chat> OpenDirect(User starter, User other, Chat? existing = null)
        {
            if (starter is not { Status: EntityStatus.Active } || other is not { Status: EntityStatus.Active } ||
                starter.Id == other.Id)
                return ServiceResult<Chat>.Failure("Người tham gia không hợp lệ.");
            var key = DirectKeyOf(starter.Id, other.Id);
            if (existing is not null)
                return existing.DirectKey == key
                    ? ServiceResult<Chat>.Success(existing)
                    : ServiceResult<Chat>.Failure("Hội thoại không khớp.");

            var chat = Create(ChatKind.Direct, starter.Id, string.Empty);
            chat.DirectKey = key;
            chat.SyncMembers(new[] { starter.Id, other.Id });
            return ServiceResult<Chat>.Success(chat);
        }

        public static ServiceResult<Chat> OpenGroup(IEnumerable<User> participants, string name)
        {
            var users = participants?.DistinctBy(user => user.Id).ToArray() ?? Array.Empty<User>();
            if (users.Length < 2 || users.Any(user => user.Status != EntityStatus.Active))
                return ServiceResult<Chat>.Failure("Nhóm cần ít nhất hai người dùng đang hoạt động.");
            if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 100)
                return ServiceResult<Chat>.Failure("Tên hội thoại bắt buộc và tối đa 100 ký tự.");

            var chat = Create(ChatKind.Group, users[0].Id, name.Trim());
            chat.SyncMembers(users.Select(user => user.Id));
            return ServiceResult<Chat>.Success(chat);
        }

        public static string DirectKeyOf(Guid a, Guid b) =>
            a.CompareTo(b) < 0 ? $"{a:N}:{b:N}" : $"{b:N}:{a:N}";

        /// <summary>Đưa danh sách thành viên về đúng danh sách mong muốn; người rời vẫn còn lịch sử.</summary>
        internal void SyncMembers(IEnumerable<Guid> accountIds)
        {
            if (IsClosed) return;
            var wanted = accountIds.Where(id => id != Guid.Empty).ToHashSet();
            var changed = false;
            foreach (var member in _members.Where(m => m.IsActive && !wanted.Contains(m.AccountId)))
            {
                member.Leave();
                changed = true;
            }
            foreach (var id in wanted.Where(id => !_members.Any(m => m.IsActive && m.AccountId == id)).ToList())
            {
                _members.Add(ChatMember.Create(Id, id));
                changed = true;
            }
            if (changed) MarkUpdated();
        }

        public ServiceResult AddMembers(Guid actorId, IEnumerable<Guid> accountIds)
        {
            if (!_members.Any(member => member.IsActive && member.AccountId == actorId))
                return ServiceResult.Forbidden("Bạn không thuộc hội thoại này.");
            if (IsClosed) return ServiceResult.Conflict("Hội thoại đã đóng.");
            var ids = accountIds?.Where(id => id != Guid.Empty).Distinct().ToArray() ?? Array.Empty<Guid>();
            if (ids.Length == 0) return ServiceResult.Failure("Chọn ít nhất một thành viên.");
            SyncMembers(MemberIds.Concat(ids));
            return ServiceResult.Success("Đã thêm thành viên vào hội thoại.");
        }

        public ServiceResult WithdrawAllMessages(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                return ServiceResult.Failure("Phải nêu lý do kiểm duyệt.");
            if (_messages.Count == 0)
                return ServiceResult.Conflict("Hội thoại không có tin nhắn để thu hồi.");
            foreach (var message in _messages)
            {
                var result = message.WithdrawFromModeration(reason);
                if (!result.IsSuccess && !message.IsWithdrawn) return result;
            }
            MarkUpdated();
            return ServiceResult.Success("Đã thu hồi toàn bộ tin nhắn.");
        }

        /// <summary>Khóa gửi tin, giữ nguyên thành viên và lịch sử.</summary>
        internal void Close()
        {
            IsClosed = true;
            MarkUpdated();
        }

        public ServiceResult Send(Guid accountId, string? content, string? fileId = null)
        {
            if (!_members.Any(m => m.IsActive && m.AccountId == accountId))
                return ServiceResult.Forbidden("Bạn không thuộc hội thoại này.");
            if (IsClosed) return ServiceResult.Conflict("Hội thoại đã đóng.");
            if (string.IsNullOrWhiteSpace(content) && string.IsNullOrWhiteSpace(fileId))
                return ServiceResult.Failure("Tin nhắn không được để trống.");
            _messages.Add(Message.Create(Id, accountId, content?.Trim() ?? string.Empty, fileId));
            return ServiceResult.Success();
        }
    }

    public class ChatMember : EntityBase
    {
        public Guid ChatId { get; private set; }
        public Guid AccountId { get; private set; }
        public DateTime? LeftAtUtc { get; private set; }
        public bool IsActive => LeftAtUtc is null;

        private ChatMember() { }

        internal static ChatMember Create(Guid chatId, Guid accountId) =>
            new() { ChatId = chatId, AccountId = accountId };

        internal void Leave()
        {
            LeftAtUtc = DateTime.UtcNow;
            MarkUpdated();
        }
    }

    public class Message : EntityBase
    {
        public Guid ChatId { get; private set; }
        public Guid SenderId { get; private set; }
        public string Content { get; private set; } = string.Empty;
        public string? FileId { get; private set; }
        public bool IsWithdrawn { get; private set; }
        public string? ModerationNote { get; private set; }

        private Message() { }

        internal static Message Create(Guid chatId, Guid senderId, string content, string? fileId) =>
            new() { ChatId = chatId, SenderId = senderId, Content = content, FileId = fileId };

        public ServiceResult Withdraw(Guid actorId)
        {
            if (SenderId != actorId) return ServiceResult.Forbidden("Chỉ người gửi mới được thu hồi tin nhắn.");
            if (IsWithdrawn) return ServiceResult.Conflict("Tin nhắn đã được thu hồi.");
            IsWithdrawn = true;
            Content = string.Empty;
            MarkUpdated();
            return ServiceResult.Success("Đã thu hồi tin nhắn.");
        }

        internal ServiceResult WithdrawFromModeration(string reason)
        {
            if (IsWithdrawn) return ServiceResult.Success();
            if (string.IsNullOrWhiteSpace(reason)) return ServiceResult.Failure("Phải nêu lý do kiểm duyệt.");
            IsWithdrawn = true;
            Content = string.Empty;
            ModerationNote = reason.Trim();
            MarkUpdated();
            return ServiceResult.Success();
        }
    }

    public class AdminChatAccessRequest : EntityBase
    {
        public Guid ChatId { get; private set; }
        public Guid AdminUserId { get; private set; }
        public string Reason { get; private set; } = string.Empty;
        public int MessageLimit { get; private set; }

        private AdminChatAccessRequest() { }

        public static ServiceResult<AdminChatAccessRequest> Create(
            Guid chatId, Guid adminUserId, string reason, int messageLimit)
        {
            if (chatId == Guid.Empty || adminUserId == Guid.Empty ||
                string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
                return ServiceResult<AdminChatAccessRequest>.Failure("Thông tin yêu cầu truy cập không hợp lệ.");
            if (messageLimit is < 1 or > 100)
                return ServiceResult<AdminChatAccessRequest>.Failure("Giới hạn tin nhắn phải từ 1 đến 100.");
            return ServiceResult<AdminChatAccessRequest>.Success(new AdminChatAccessRequest
            {
                ChatId = chatId,
                AdminUserId = adminUserId,
                Reason = reason.Trim(),
                MessageLimit = messageLimit
            });
        }
    }
    #endregion

    #region partner chat - giao tiếp với đối tác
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

    /// <summary>
    /// Lời mời trao đổi: bên nào cũng được chủ động gửi, không cần có hợp đồng trước. Thành viên hội thoại gồm
    /// người phụ trách và chủ sở hữu (trường: Admin) của hai bên.
    /// </summary>
    public class PartnerChatRequest : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid FromId { get; private set; }
        public Guid FromContactUserId { get; private set; }
        public Guid PartnerId { get; private set; }
        public Guid? PartnerContactUserId { get; private set; }
        public string Introduction { get; private set; } = string.Empty;
        public PartnerChatRequestStatus Progress { get; private set; }
        public Chat? Chat { get; private set; }

        private PartnerChatRequest() { }

        private bool IsBetween(Guid a, Guid b) =>
            (FromId == a && PartnerId == b) || (FromId == b && PartnerId == a);

        private static bool Links(Contract contract, Guid a, Guid b) => contract switch
        {
            EconomicContract c => (c.CompanyAId == a && c.CompanyBId == b) || (c.CompanyAId == b && c.CompanyBId == a),
            CooperationContract c => (c.CompanyAId == a && c.CompanyBId == b) || (c.CompanyAId == b && c.CompanyBId == a),
            PartnershipContract c => (c.CompanyId == a && c.SchoolId == b) || (c.CompanyId == b && c.SchoolId == a),
            _ => false
        };

        /// <param name="existing">Các yêu cầu đã có giữa hai bên.</param>
        public static ServiceResult<PartnerChatRequest> Send(ChatParty from, Guid contactUserId,
            ChatParty partner, string introduction, IEnumerable<PartnerChatRequest> existing)
        {
            if (from is null || !from.IsStaff(contactUserId))
                return ServiceResult<PartnerChatRequest>.Forbidden(Denied);
            if (partner is null || partner.Id == from.Id || (!from.IsCompany && !partner.IsCompany))
                return ServiceResult<PartnerChatRequest>.Failure("Đối tác không hợp lệ.");
            if (string.IsNullOrWhiteSpace(introduction))
                return ServiceResult<PartnerChatRequest>.Failure("Cần nêu nội dung muốn trao đổi.");
            if (existing.Any(r => r.IsBetween(from.Id, partner.Id) &&
                    (r.Progress == PartnerChatRequestStatus.Pending || r.Chat is { IsClosed: false })))
                return ServiceResult<PartnerChatRequest>.Conflict("Đã có yêu cầu hoặc hội thoại giữa hai bên.");

            return ServiceResult<PartnerChatRequest>.Success(new PartnerChatRequest
            {
                FromId = from.Id,
                FromContactUserId = contactUserId,
                PartnerId = partner.Id,
                Introduction = introduction.Trim()
            });
        }

        public ServiceResult Accept(ChatParty from, ChatParty partner, Guid contactUserId)
        {
            if (from?.Id != FromId || partner?.Id != PartnerId || !partner.IsStaff(contactUserId))
                return ServiceResult.Forbidden(Denied);
            var result = Move(PartnerChatRequestStatus.Accepted);
            if (!result.IsSuccess) return result;
            PartnerContactUserId = contactUserId;
            Chat = Chat.Create(ChatKind.Partner, Id, "Trao đổi đối tác");
            Chat.SyncMembers(from.OwnerUserIds.Concat(partner.OwnerUserIds)
                .Append(FromContactUserId).Append(contactUserId));
            return result;
        }

        public ServiceResult Reject(ChatParty partner, Guid actorUserId) =>
            partner?.Id == PartnerId && partner.IsStaff(actorUserId)
                ? Move(PartnerChatRequestStatus.Rejected) : ServiceResult.Forbidden(Denied);

        public ServiceResult Cancel(Guid actorUserId) =>
            actorUserId == FromContactUserId
                ? Move(PartnerChatRequestStatus.Cancelled) : ServiceResult.Forbidden(Denied);

        /// <summary>
        /// Gọi khi đổi người phụ trách hoặc chủ sở hữu. ownerUserIds: chủ sở hữu/Admin hiện tại của hai bên.
        /// </summary>
        public ServiceResult SyncContacts(Guid fromContactUserId, Guid partnerContactUserId,
            IEnumerable<Guid> ownerUserIds)
        {
            if (Chat is null || Chat.IsClosed) return ServiceResult.Conflict("Không có hội thoại đang mở.");
            FromContactUserId = fromContactUserId;
            PartnerContactUserId = partnerContactUserId;
            Chat.SyncMembers(ownerUserIds.Append(fromContactUserId).Append(partnerContactUserId));
            MarkUpdated();
            return ServiceResult.Success();
        }

        /// <summary>Chủ sở hữu một bên chủ động kết thúc trao đổi khi hai bên không còn hợp đồng hiệu lực.</summary>
        public ServiceResult End(ChatParty side, Guid actorUserId, IEnumerable<Contract> contracts, DateTime nowUtc)
        {
            if (side is null || (side.Id != FromId && side.Id != PartnerId) || !side.IsOwner(actorUserId))
                return ServiceResult.Forbidden(Denied);
            return CloseUnlessCooperating(contracts, nowUtc);
        }

        /// <summary>
        /// Tác vụ nền: đóng (không xóa) khi đã từng hợp tác và mọi hợp đồng đã kết thúc.
        /// Trao đổi chưa đi đến hợp đồng thì vẫn mở.
        /// </summary>
        public ServiceResult CloseIfEnded(IEnumerable<Contract> contracts, DateTime nowUtc)
        {
            var ended = contracts.Any(c => Links(c, FromId, PartnerId) &&
                c.SignedByAAtUtc is not null && c.SignedByBAtUtc is not null && c.EndedAt(nowUtc) is not null);
            return ended
                ? CloseUnlessCooperating(contracts, nowUtc)
                : ServiceResult.Conflict("Chưa có hợp tác nào kết thúc.");
        }

        private ServiceResult CloseUnlessCooperating(IEnumerable<Contract> contracts, DateTime nowUtc)
        {
            if (Chat is null || Chat.IsClosed) return ServiceResult.Conflict("Không có hội thoại đang mở.");
            if (contracts.Any(c => Links(c, FromId, PartnerId) && c.IsInForce(nowUtc)))
                return ServiceResult.Conflict("Hai bên còn đang hợp tác.");
            Chat.Close();
            MarkUpdated();
            return ServiceResult.Success();
        }

        private ServiceResult Move(PartnerChatRequestStatus to)
        {
            if (Progress != PartnerChatRequestStatus.Pending) return ServiceResult.Conflict("Yêu cầu đã được xử lý.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion
}