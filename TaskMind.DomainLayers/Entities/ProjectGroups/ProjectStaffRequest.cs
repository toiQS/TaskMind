using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class ProjectStaffRequest : EntityBase
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        public Guid CompanyId { get; private set; }
        public Guid CompanyProjectId { get; private set; }
        public ProjectRole Role { get; private set; }
        public Guid SkillId { get; private set; }
        public SkillLevel MinLevel { get; private set; }
        public int Headcount { get; private set; }
        public DateTime StartsAtUtc { get; private set; }
        public DateTime EndsAtUtc { get; private set; }
        public DateTime ReplyByUtc { get; private set; }
        public ProjectVisibility Visibility { get; private set; }
        public bool IsClosed { get; private set; }

        private readonly List<ProjectStaffOffer> _offers = new();
        public IReadOnlyCollection<ProjectStaffOffer> Offers => _offers.AsReadOnly();

        private ProjectStaffRequest() { }

        private bool IsOpen(DateTime nowUtc) => !IsClosed && nowUtc < ReplyByUtc;

        public static ServiceResult<ProjectStaffRequest> Create(Company company, Guid actorUserId,
            Guid companyProjectId, ProjectRole role, Skill skill, SkillLevel minLevel, int headcount,
            DateTime startsAtUtc, DateTime endsAtUtc, DateTime replyByUtc, ProjectVisibility visibility,
            DateTime nowUtc)
        {
            var project = company?.OwnedOrDevelopedProject(companyProjectId);
            if (project is null || !company!.CanManageProjects(actorUserId))
                return ServiceResult<ProjectStaffRequest>.Forbidden(Denied);
            if (project.IsTraining || role is ProjectRole.None or ProjectRole.Owner || !Enum.IsDefined(role) ||
                skill is not { IsApproved: true, Status: EntityStatus.Active } || !Enum.IsDefined(minLevel) ||
                headcount < 1 || replyByUtc <= nowUtc || endsAtUtc <= startsAtUtc || endsAtUtc <= replyByUtc ||
                visibility is not (ProjectVisibility.Partners or ProjectVisibility.Public))
                return ServiceResult<ProjectStaffRequest>.Failure("Thông tin yêu cầu nhân sự không hợp lệ.");

            return ServiceResult<ProjectStaffRequest>.Success(new ProjectStaffRequest
            {
                CompanyId = company.Id, CompanyProjectId = companyProjectId, Role = role, SkillId = skill.Id,
                MinLevel = minLevel, Headcount = headcount, StartsAtUtc = startsAtUtc, EndsAtUtc = endsAtUtc,
                ReplyByUtc = replyByUtc, Visibility = visibility
            });
        }

        public bool CanView(bool isPartner, DateTime nowUtc) =>
            IsOpen(nowUtc) && (Visibility == ProjectVisibility.Public || isPartner);

        /// <summary>HR bên cho mượn đề cử; nhân viên phải đồng ý thì bên xin người mới thấy.</summary>
        public ServiceResult<ProjectStaffOffer> Offer(Company provider, Guid actorUserId, User employee,
            bool isPartner, DateTime nowUtc)
        {
            if (provider is null || provider.Id == CompanyId || !provider.CanManageHr(actorUserId) ||
                !CanView(isPartner, nowUtc))
                return ServiceResult<ProjectStaffOffer>.Forbidden(Denied);
            var skill = employee?.Skills.FirstOrDefault(s => s.SkillId == SkillId);
            if (skill is null || !provider.IsWorkingMember(employee!.Id) || skill.Level.GetRank() < MinLevel.GetRank())
                return ServiceResult<ProjectStaffOffer>.Failure("Nhân viên không đáp ứng yêu cầu.");
            if (_offers.Any(o => o.UserId == employee.Id))
                return ServiceResult<ProjectStaffOffer>.Conflict("Nhân viên đã được đề cử.");

            var offer = ProjectStaffOffer.Create(Id, provider.Id, employee.Id, skill.Level);
            _offers.Add(offer);
            MarkUpdated();
            return ServiceResult<ProjectStaffOffer>.Success(offer);
        }

        public ServiceResult RespondAsEmployee(Guid userId, bool agree)
        {
            var offer = _offers.FirstOrDefault(o => o.UserId == userId);
            if (offer is null || IsClosed) return ServiceResult.Forbidden(Denied);
            return offer.Move(ProjectStaffOfferStatus.AwaitingEmployee,
                agree ? ProjectStaffOfferStatus.Submitted : ProjectStaffOfferStatus.Declined);
        }

        public IReadOnlyList<ProjectStaffCandidate> Candidates(Company company, Guid actorUserId) =>
            company?.Id == CompanyId && company.CanManageProjects(actorUserId)
                ? _offers.Where(o => o.Progress is ProjectStaffOfferStatus.Submitted or ProjectStaffOfferStatus.Accepted)
                    .Select(o => new ProjectStaffCandidate(o.Id, o.CompanyId, o.Level, o.Progress)).ToList()
                : Array.Empty<ProjectStaffCandidate>();

        public ServiceResult Decide(Company company, Guid actorUserId, Guid offerId, bool accept)
        {
            var offer = _offers.FirstOrDefault(o => o.Id == offerId);
            if (company?.Id != CompanyId || !company.CanManageProjects(actorUserId) || offer is null || IsClosed)
                return ServiceResult.Forbidden(Denied);
            if (accept && _offers.Count(o => o.Progress == ProjectStaffOfferStatus.Accepted) >= Headcount)
                return ServiceResult.Conflict("Đã đủ số người.");
            var result = offer.Move(ProjectStaffOfferStatus.Submitted,
                accept ? ProjectStaffOfferStatus.Accepted : ProjectStaffOfferStatus.Rejected);
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        /// <summary>Sau khi ký hợp đồng kinh tế có khoản nhân lực, chuyển sang quy trình cho mượn.</summary>
        public ServiceResult<Secondment> ProposeSecondment(Guid offerId, EconomicContract contract, Guid itemId,
            Company provider, Guid actorUserId, IEnumerable<Secondment> existing, DateTime nowUtc)
        {
            var offer = _offers.FirstOrDefault(o => o.Id == offerId);
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (offer is not { Progress: ProjectStaffOfferStatus.Accepted } || provider?.Id != offer.CompanyId ||
                item?.ReferenceId != offer.UserId ||
                (contract!.CompanyAId != CompanyId && contract.CompanyBId != CompanyId))
                return ServiceResult<Secondment>.Failure("Đề cử và hợp đồng không khớp.");
            return Secondment.Propose(contract, itemId, provider, actorUserId, EndsAtUtc, existing, nowUtc);
        }

        public ServiceResult Close(Company company, Guid actorUserId)
        {
            if (company?.Id != CompanyId || !company.CanManageProjects(actorUserId))
                return ServiceResult.Forbidden(Denied);
            IsClosed = true;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
