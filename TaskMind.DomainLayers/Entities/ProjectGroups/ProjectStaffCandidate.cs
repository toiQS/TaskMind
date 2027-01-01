using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ProjectGroups;

    /// <summary>Hồ sơ ẩn danh mà bên xin người được xem.</summary>
    public sealed record ProjectStaffCandidate(Guid OfferId, Guid CompanyId, SkillLevel Level, ProjectStaffOfferStatus Progress);
