using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups
{
    #region client access
    public class MilestoneAcceptance : EntityBase
    {
        public Guid CompanyProjectId { get; private set; }
        public Guid MilestoneId { get; private set; }
        public bool Accepted { get; private set; }
        public string Note { get; private set; } = string.Empty;
        public Guid ReviewedByUserId { get; private set; }
        public DateTime ReviewedAtUtc { get; private set; }

        private MilestoneAcceptance() { }

        internal static MilestoneAcceptance Create(Guid projectId, Guid milestoneId, bool accepted,
            string note, Guid userId) =>
            new()
            {
                CompanyProjectId = projectId,
                MilestoneId = milestoneId,
                Accepted = accepted,
                Note = note,
                ReviewedByUserId = userId,
                ReviewedAtUtc = DateTime.UtcNow
            };
    }

    public sealed record MilestoneProgress(Guid MilestoneId, string Title, DateTimeOffset? DueAtUtc,
        int ProgressPercent, bool Accepted);

    /// <summary>Cửa vào của chủ sản phẩm: xem tiến độ (không thấy mã nguồn) và nghiệm thu.</summary>
    public static class ClientAccess
    {
        private static CompanyProject? Find(Company developer, Company client, Guid projectId, Guid userId) =>
            developer is not null && client is not null &&
            client.CanManageProjects(userId)
                ? developer.Projects.FirstOrDefault(p => p.Id == projectId && p.ProductOwnerCompanyId == client.Id)
                : null;

        public static ServiceResult<IReadOnlyList<MilestoneProgress>> ViewProgress(Company developer,
            Company client, Guid companyProjectId, Guid userId)
        {
            var project = Find(developer, client, companyProjectId, userId);
            if (project is null)
                return ServiceResult<IReadOnlyList<MilestoneProgress>>.Forbidden("Bạn không có quyền xem dự án này.");

            return ServiceResult<IReadOnlyList<MilestoneProgress>>.Success(project.Project.Milestones
                .Select(m => new MilestoneProgress(m.Id, m.Title, m.DueAtUtc, m.ProgressPercent,
                    project.IsAccepted(m.Id)))
                .ToList());
        }

        public static ServiceResult ReviewMilestone(Company developer, Company client, Guid companyProjectId,
            Guid userId, Guid milestoneId, bool accept, string? note)
        {
            var project = Find(developer, client, companyProjectId, userId);
            var milestone = project?.Project.Milestones.FirstOrDefault(m => m.Id == milestoneId);
            if (milestone is null) return ServiceResult.Forbidden("Bạn không có quyền nghiệm thu mốc này.");
            if (project!.IsAccepted(milestoneId)) return ServiceResult.Conflict("Mốc đã được nghiệm thu.");
            if (milestone.Requirements.Count == 0 || milestone.Requirements.Any(r => !r.IsCompleted))
                return ServiceResult.Failure("Mốc chưa hoàn thành hết yêu cầu.");
            if (!accept && string.IsNullOrWhiteSpace(note))
                return ServiceResult.Failure("Từ chối nghiệm thu phải nêu lý do.");

            project.RecordAcceptance(milestoneId, accept, note?.Trim() ?? string.Empty, userId);
            return ServiceResult.Success();
        }
    }
    #endregion

    #region secondment
    /// <summary>Cho mượn nhân sự theo khoản Manpower: công ty đề xuất, nhân viên đồng ý, bên mượn tiếp nhận.</summary>
    public class Secondment : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid ContractId { get; private set; }
        public Guid ItemId { get; private set; }
        public Guid FromCompanyId { get; private set; }
        public Guid ToCompanyId { get; private set; }
        public Guid UserId { get; private set; }
        public Guid? CompanyProjectId { get; private set; }
        public DateTime EndsAtUtc { get; private set; }
        public SecondmentStatus Progress { get; private set; }

        private Secondment() { }

        private static bool CanManage(Company company, Guid userId) =>
            company.CanManageHr(userId);

        /// <param name="existing">Các lượt cho mượn của người này.</param>
        public static ServiceResult<Secondment> Propose(EconomicContract contract, Guid itemId,
            Company provider, Guid actorUserId, DateTime endsAtUtc, IEnumerable<Secondment> existing,
            DateTime nowUtc)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is not { Kind: ExchangeKind.Manpower, ReferenceId: { } userId } || provider is null ||
                item.ProviderCompanyId != provider.Id || !CanManage(provider, actorUserId))
                return ServiceResult<Secondment>.Forbidden(Denied);
            if (!contract!.IsInForce(nowUtc) || endsAtUtc <= nowUtc)
                return ServiceResult<Secondment>.Failure("Hợp đồng hoặc thời hạn cho mượn không hợp lệ.");
            if (!provider.IsWorkingMember(userId) || existing.Any(s => s.UserId == userId &&
                    s.Progress is not (SecondmentStatus.Declined or SecondmentStatus.Ended)))
                return ServiceResult<Secondment>.Failure("Người này không còn làm việc hoặc đang được cho mượn.");

            return ServiceResult<Secondment>.Success(new Secondment
            {
                ContractId = contract.Id,
                ItemId = item.Id,
                FromCompanyId = provider.Id,
                ToCompanyId = provider.Id == contract.CompanyAId ? contract.CompanyBId : contract.CompanyAId,
                UserId = userId,
                EndsAtUtc = endsAtUtc
            });
        }

        public ServiceResult Respond(Guid userId, bool agree) =>
            userId != UserId
                ? ServiceResult.Forbidden(Denied)
                : Move(SecondmentStatus.AwaitingEmployee,
                    agree ? SecondmentStatus.Agreed : SecondmentStatus.Declined);

        public ServiceResult Activate(EconomicContract contract, Company host, Guid actorUserId,
            Guid companyProjectId, ProjectRole role, DateTime nowUtc)
        {
            if (host?.Id != ToCompanyId || !CanManage(host, actorUserId)) return ServiceResult.Forbidden(Denied);
            if (Progress != SecondmentStatus.Agreed || contract?.Id != ContractId ||
                !contract.IsInForce(nowUtc) || nowUtc >= EndsAtUtc)
                return ServiceResult.Conflict("Cần nhân viên đồng ý và hợp đồng, thời hạn còn hiệu lực.");
            var added = host.AddSecondee(UserId, companyProjectId, role);
            if (!added.IsSuccess) return added;
            CompanyProjectId = companyProjectId;
            return Move(SecondmentStatus.Agreed, SecondmentStatus.Active);
        }

        /// <summary>
        /// Hết hạn hoặc hợp đồng bị chấm dứt thì ai gọi cũng được (actorUserId bỏ trống);
        /// kết thúc sớm cần người quản lý nhân sự của một trong hai bên.
        /// </summary>
        public ServiceResult End(EconomicContract contract, Company host, Company? actorCompany,
            Guid? actorUserId, DateTime nowUtc)
        {
            if (host?.Id != ToCompanyId || contract?.Id != ContractId) return ServiceResult.Forbidden(Denied);
            var due = nowUtc >= EndsAtUtc || contract.Progress is ContractStatus.Terminated;
            var allowed = actorCompany is not null && actorUserId is { } id &&
                (actorCompany.Id == FromCompanyId || actorCompany.Id == ToCompanyId) && CanManage(actorCompany, id);
            if (!due && !allowed) return ServiceResult.Forbidden(Denied);
            if (Progress is SecondmentStatus.Declined or SecondmentStatus.Ended)
                return ServiceResult.Conflict("Lượt cho mượn đã kết thúc.");
            if (Progress == SecondmentStatus.Active) host.RemoveSecondee(UserId);
            Progress = SecondmentStatus.Ended;
            MarkUpdated();
            return ServiceResult.Success();
        }

        private ServiceResult Move(SecondmentStatus from, SecondmentStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái cho mượn không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
    #endregion
}
