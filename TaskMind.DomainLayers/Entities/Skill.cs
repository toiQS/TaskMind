using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    public class Skill : EntityBase
    {
        public string SkillName { get; private set; } = string.Empty;
        public string NormalizedName { get; private set; } = string.Empty;
        public SkillCategory Category { get; private set; }
        public bool IsApproved { get; private set; }

        /// <summary>Tên công ty/cơ sở đào tạo đề xuất; rỗng nếu Admin tự tạo trực tiếp.</summary>
        public string SuggestedBy { get; private set; } = string.Empty;
        public string? DecisionNote { get; private set; }

        /// <summary>Kỹ năng gốc nếu đây là một nhánh mở rộng; null nếu là kỹ năng gốc.</summary>
        public Guid? ParentSkillId { get; private set; }
        [ForeignKey(nameof(ParentSkillId))]
        public Skill? ParentSkill { get; private set; }

        private readonly List<RelatedSkill> _relatedSkills = new();
        public IReadOnlyCollection<RelatedSkill> RelatedSkills => _relatedSkills.AsReadOnly();
        [NotMapped]
        public IReadOnlyCollection<Guid> RelatedSkillIds => _relatedSkills.Select(skill => skill.SkillId).ToArray();

        private Skill() { }

        private Skill(string name, SkillCategory category, bool isApproved, string suggestedBy)
        {
            SkillName = name;
            NormalizedName = Normalize(name);
            Category = category;
            IsApproved = isApproved;
            SuggestedBy = suggestedBy;
        }

        /// <summary>Admin tạo trực tiếp, được duyệt ngay.</summary>
        internal static ServiceResult<Skill> CreateByAdmin(string name, SkillCategory category)
        {
            if (string.IsNullOrWhiteSpace(name))
                return ServiceResult<Skill>.Failure("Tên kỹ năng không được để trống.");
            if (!Enum.IsDefined(category))
                return ServiceResult<Skill>.Failure("Danh mục kỹ năng không hợp lệ.");
            return ServiceResult<Skill>.Success(new Skill(name.Trim(), category, isApproved: true, string.Empty));
        }

        /// <summary>Công ty/cơ sở đào tạo đề xuất kỹ năng mới, chờ Admin duyệt (mục 4.15).</summary>
        public static ServiceResult<Skill> Propose(string name, SkillCategory category, string suggestedBy)
        {
            if (string.IsNullOrWhiteSpace(name))
                return ServiceResult<Skill>.Failure("Tên kỹ năng không được để trống.");
            if (!Enum.IsDefined(category))
                return ServiceResult<Skill>.Failure("Danh mục kỹ năng không hợp lệ.");
            if (string.IsNullOrWhiteSpace(suggestedBy))
                return ServiceResult<Skill>.Failure("Phải xác định nguồn đề xuất.");
            return ServiceResult<Skill>.Success(new Skill(name.Trim(), category, isApproved: false, suggestedBy.Trim()));
        }

        internal ServiceResult Approve()
        {
            if (IsApproved) return ServiceResult.Failure("Kỹ năng đã được duyệt.");
            if (Status != EntityStatus.Active) return ServiceResult.Failure("Kỹ năng không còn chờ duyệt.");
            IsApproved = true;
            MarkUpdated();
            return ServiceResult.Success("Duyệt kỹ năng thành công.");
        }

        internal ServiceResult Reject(string? reason)
        {
            if (IsApproved) return ServiceResult.Failure("Không thể từ chối kỹ năng đã được duyệt.");
            if (Status != EntityStatus.Active) return ServiceResult.Failure("Kỹ năng không còn chờ duyệt.");
            var result = UpdateStatus(EntityStatus.Deleted);
            if (result.IsSuccess)
            {
                DecisionNote = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
                MarkUpdated();
            }
            return result;
        }

        internal static string Normalize(string name) => name.Trim().ToUpperInvariant();

        internal ServiceResult Update(string name, SkillCategory category)
        {
            if (Status == EntityStatus.Deleted) return ServiceResult.Failure("Kỹ năng đã bị xóa.");
            if (string.IsNullOrWhiteSpace(name)) return ServiceResult.Failure("Tên kỹ năng không được để trống.");
            if (!Enum.IsDefined(category)) return ServiceResult.Failure("Danh mục kỹ năng không hợp lệ.");

            SkillName = name.Trim();
            NormalizedName = Normalize(name);
            Category = category;
            MarkUpdated();
            return ServiceResult.Success("Cập nhật kỹ năng thành công.");
        }

        internal ServiceResult Deactivate()
        {
            if (!IsApproved || Status != EntityStatus.Active)
                return ServiceResult.Conflict("Chỉ ngừng được kỹ năng đã duyệt và đang hoạt động.");
            return UpdateStatus(EntityStatus.Blocked);
        }

        internal ServiceResult Activate()
        {
            if (Status != EntityStatus.Blocked)
                return ServiceResult.Conflict("Kỹ năng không ở trạng thái ngừng sử dụng.");
            return UpdateStatus(EntityStatus.Active);
        }

        internal void SetParent(Guid? parentSkillId)
        {
            ParentSkillId = parentSkillId;
            MarkUpdated();
        }

        internal ServiceResult LinkRelatedSkill(Guid relatedSkillId)
        {
            if (relatedSkillId == Guid.Empty) return ServiceResult.Failure("RelatedSkillId không hợp lệ.");
            if (relatedSkillId == Id) return ServiceResult.Failure("Không thể liên kết kỹ năng với chính nó.");
            if (!_relatedSkills.Any(skill => skill.SkillId == relatedSkillId))
            {
                _relatedSkills.Add(RelatedSkill.Create(Id, relatedSkillId));
                MarkUpdated();
            }
            return ServiceResult.Success();
        }

        internal void UnlinkRelatedSkill(Guid relatedSkillId)
        {
            if (_relatedSkills.RemoveAll(skill => skill.SkillId == relatedSkillId) > 0)
                MarkUpdated();
        }

        [Microsoft.EntityFrameworkCore.PrimaryKey(nameof(SkillOwnerId), nameof(SkillId))]
        public sealed class RelatedSkill
        {
            public Guid SkillOwnerId { get; private set; }
            [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SkillOwnerId))]
            public Skill SkillOwner { get; private set; } = null!;
            public Guid SkillId { get; private set; }
            [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SkillId))]
            public Skill SkillReference { get; private set; } = null!;

            private RelatedSkill() { }

            private RelatedSkill(Guid skillOwnerId, Guid skillId)
            {
                SkillOwnerId = skillOwnerId;
                SkillId = skillId;
            }

            internal static RelatedSkill Create(Guid skillOwnerId, Guid skillId) =>
                new(skillOwnerId, skillId);
        }
    }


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

        public ServiceResult Approve(Guid skillId) =>
            Find(skillId)?.Approve() ?? NotFound();

        // Giữ lại bản ghi (xóa mềm) để còn lịch sử đề xuất
        public ServiceResult Reject(Guid skillId, string? reason = null) =>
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
            if (parentSkillId is { } parentId)
            {
                var parent = Find(parentId);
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

            skill.SetParent(parentSkillId);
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
}