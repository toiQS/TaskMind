using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ChatGroups;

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
