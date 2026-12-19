using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Events;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities
{
    /// <summary>
    /// Aggregate Root Chat [MỚI] — nhóm trò chuyện nội bộ (mục 4.22). Sở hữu các Message như thực thể
    /// con, giao tiếp với các Bounded Context khác qua MessageSentEvent (kích hoạt Notification).
    /// MemberIds is projected from the relational Members collection; the Application layer infers
    /// and enforces a single organization scope from the member account types. System Admins access
    /// chats only through the audited administrative read path.
    /// </summary>
    public class Chat : AggregateRoot
    {
        private readonly List<ChatMember> _members = new();
        public IReadOnlyCollection<ChatMember> Members => _members.AsReadOnly();
        [NotMapped]
        public IReadOnlyCollection<Guid> MemberIds => _members.Select(member => member.AccountId).ToArray();

        private readonly List<Message> _messages = new();
        public IReadOnlyCollection<Message> Messages => _messages.AsReadOnly();

        private Chat() { }

        private Chat(IEnumerable<Guid> memberIds)
        {
            _members.AddRange(memberIds.Distinct().Select(ChatMember.Create));
        }

        /// <summary>Khởi tạo nhóm chat với danh sách thành viên ban đầu.</summary>
        public static Result<Chat> Create(IEnumerable<Guid> memberIds)
        {
            var members = memberIds?.Distinct().ToList() ?? new List<Guid>();
            if (members.Count < 2)
                return Result<Chat>.Failure("Nhóm trò chuyện cần tối thiểu 2 thành viên.");
            if (members.Contains(Guid.Empty))
                return Result<Chat>.Failure("AccountId thành viên không hợp lệ.");

            return Result<Chat>.Success(new Chat(members));
        }

        public Result AddMember(Guid accountId)
        {
            if (accountId == Guid.Empty) return Result.Failure("AccountId không hợp lệ.");
            if (_members.Any(member => member.AccountId == accountId))
                return Result.Failure("Thành viên đã có trong nhóm trò chuyện.");
            _members.Add(ChatMember.Create(accountId));
            return Result.Success();
        }

        public Result RemoveMember(Guid accountId)
        {
            if (!_members.Any(member => member.AccountId == accountId))
                return Result.Failure("Không tìm thấy thành viên trong nhóm trò chuyện.");
            if (_members.Count <= 2)
                return Result.Failure("Nhóm trò chuyện phải còn tối thiểu 2 thành viên.");
            _members.RemoveAll(member => member.AccountId == accountId);
            return Result.Success();
        }

        /// <summary>Gửi tin nhắn mới trong nhóm; phát sinh MessageSentEvent để thông báo tới các thành viên còn lại (liên kết mục 4.17 - Notification).</summary>
        public Result<Message> SendMessage(Guid senderAccountId, string content)
        {
            if (!_members.Any(member => member.AccountId == senderAccountId))
                return Result<Message>.Failure("Người gửi không thuộc nhóm trò chuyện.");

            var messageResult = Message.Create(Id, senderAccountId, content);
            if (!messageResult.IsSuccess)
                return messageResult;

            _messages.Add(messageResult.Data!);

            AddDomainEvent(new MessageSentEvent
            {
                MessageId = messageResult.Data!.Id,
                ChatId = Id,
                SenderAccountId = senderAccountId,
                RecipientAccountIds = MemberIds.Where(memberId => memberId != senderAccountId).ToArray()
            });

            return messageResult;
        }

        [Microsoft.EntityFrameworkCore.PrimaryKey(nameof(ChatId), nameof(AccountId))]
        public sealed class ChatMember
        {
            public Guid ChatId { get; private set; }
            public Guid AccountId { get; private set; }
            [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(AccountId))]
            public Account Account { get; private set; } = null!;

            private ChatMember() { }

            private ChatMember(Guid accountId) => AccountId = accountId;

            internal static ChatMember Create(Guid accountId) => new(accountId);
        }
    }
}
