using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.SkillGroups;

    public class SkillCatalog : EntityBase
    {
        private readonly List<Skill> _skills = new();
        public IReadOnlyCollection<Skill> Skills => _skills.AsReadOnly();

        public ServiceResult<Skill> AddByAdmin(string name, SkillCategory category)
        {
            if (NameExists(name))
                return ServiceResult<Skill>.Failure("Kỹ năng đã tồn tại trong danh mục.");

            var result = Skill.CreateByAdmin(name, category);
            if (result.IsSuccess) _skills.Add(result.Data!);
            return result;
        }

        public ServiceResult<Skill> Propose(string name, SkillCategory category, string suggestedBy)
        {
            if (NameExists(name))
                return ServiceResult<Skill>.Failure("Kỹ năng đã tồn tại hoặc đang chờ duyệt.");

            var result = Skill.Propose(name, category, suggestedBy);
            if (result.IsSuccess) _skills.Add(result.Data!);
            return result;
        }

        internal ServiceResult Approve(Guid skillId) =>
            Find(skillId)?.Approve() ?? NotFound();

        // Giữ lại bản ghi (xóa mềm) để còn lịch sử đề xuất
        internal ServiceResult Reject(Guid skillId, string? reason = null) =>
            Find(skillId)?.Reject(reason) ?? NotFound();

        internal ServiceResult Update(Guid skillId, string name, SkillCategory category)
        {
            var skill = Find(skillId);
            if (skill is null) return NotFound();
            if (NameExists(name, skillId))
                return ServiceResult.Conflict("Tên kỹ năng đã được sử dụng.");
            return skill.Update(name, category);
        }

        internal ServiceResult Deactivate(Guid skillId) =>
            Find(skillId)?.Deactivate() ?? NotFound();

        internal ServiceResult Activate(Guid skillId) =>
            Find(skillId)?.Activate() ?? NotFound();

        internal ServiceResult Link(Guid skillId, Guid relatedSkillId)
        {
            var skill = Find(skillId);
            var related = Find(relatedSkillId);
            if (skill is null || related is null) return NotFound();
            if (!IsUsable(skill) || !IsUsable(related))
                return ServiceResult.Failure("Chỉ liên kết được kỹ năng đã duyệt và còn hoạt động.");

            var result = skill.LinkRelatedSkill(related.Id);
            return result.IsSuccess ? related.LinkRelatedSkill(skill.Id) : result;
        }

        internal ServiceResult Unlink(Guid skillId, Guid relatedSkillId)
        {
            var skill = Find(skillId);
            var related = Find(relatedSkillId);
            if (skill is null || related is null) return NotFound();

            skill.UnlinkRelatedSkill(related.Id);
            related.UnlinkRelatedSkill(skill.Id);
            return ServiceResult.Success();
        }

        internal ServiceResult SetParent(Guid skillId, Guid? parentSkillId)
        {
            var skill = Find(skillId);
            if (skill is null) return NotFound();
            Skill? parent = null;
            if (parentSkillId is { } parentId)
            {
                parent = Find(parentId);
                if (parent is null) return NotFound();
                if (!IsUsable(parent))
                    return ServiceResult.Failure("Kỹ năng cha phải được duyệt và còn hoạt động.");
                for (var node = parent; node is not null;
                     node = node.ParentSkillId is { } next ? Find(next) : null)
                {
                    if (node.Id == skill.Id)
                        return ServiceResult.Conflict("Quan hệ cha - con tạo thành vòng lặp.");
                }
            }

            skill.SetParent(parent);
            MarkUpdated();
            return ServiceResult.Success();
        }

        private Skill? Find(Guid skillId) => _skills.FirstOrDefault(s => s.Id == skillId);

        // Kỹ năng đã bị từ chối/xóa không giữ tên, có thể đề xuất lại
        private bool NameExists(string name, Guid? exceptId = null) =>
            !string.IsNullOrWhiteSpace(name) && _skills.Any(s =>
                s.Id != exceptId &&
                s.Status != EntityStatus.Deleted &&
                s.NormalizedName == Skill.Normalize(name));

        private static bool IsUsable(Skill skill) => skill.IsApproved && skill.Status == EntityStatus.Active;

        private static ServiceResult NotFound() => ServiceResult.NotFound("Không tìm thấy kỹ năng.");
    }
