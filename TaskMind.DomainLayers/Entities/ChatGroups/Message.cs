using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ChatGroups;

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
