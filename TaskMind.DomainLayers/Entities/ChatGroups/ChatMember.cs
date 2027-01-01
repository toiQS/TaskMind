using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ChatGroups;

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
