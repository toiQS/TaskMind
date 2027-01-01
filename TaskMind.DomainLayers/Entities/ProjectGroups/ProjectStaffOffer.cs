using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    public class ProjectStaffOffer : EntityBase
    {
        public Guid RequestId { get; private set; }
        public Guid CompanyId { get; private set; }
        public Guid UserId { get; private set; }
        public SkillLevel Level { get; private set; }
        public ProjectStaffOfferStatus Progress { get; private set; }

        private ProjectStaffOffer() { }

        internal static ProjectStaffOffer Create(Guid requestId, Guid companyId, Guid userId, SkillLevel level) =>
            new() { RequestId = requestId, CompanyId = companyId, UserId = userId, Level = level };

        internal ServiceResult Move(ProjectStaffOfferStatus from, ProjectStaffOfferStatus to)
        {
            if (Progress != from) return ServiceResult.Conflict("Trạng thái đề cử không phù hợp.");
            Progress = to;
            MarkUpdated();
            return ServiceResult.Success();
        }
    }
