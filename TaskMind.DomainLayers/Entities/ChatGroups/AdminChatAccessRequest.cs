using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ChatGroups;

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
