using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ChatGroups;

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
