using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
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

        private readonly List<RelatedSkill> _relatedSkills = new();
        public IReadOnlyCollection<RelatedSkill> RelatedSkills => _relatedSkills.AsReadOnly();
        [NotMapped]
        public IReadOnlyCollection<Guid> RelatedSkillIds => _relatedSkills.Select(skill => skill.SkillId).ToArray();

        private Skill() { }

        private Skill(string name, SkillCategory category, bool isApproved, string suggestedBy)
        {
            SkillName = name;
            NormalizedName = name.ToUpperInvariant();
            Category = category;
            IsApproved = isApproved;
            SuggestedBy = suggestedBy;
        }

        /// <summary>Admin tạo trực tiếp, được duyệt ngay.</summary>
        public static ServiceResult<Skill> CreateByAdmin(string name, SkillCategory category)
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

        public ServiceResult Approve()
        {
            if (IsApproved) return ServiceResult.Failure("Kỹ năng đã được duyệt.");
            if (Status != EntityStatus.Active) return ServiceResult.Failure("Kỹ năng không còn chờ duyệt.");
            IsApproved = true;
            return ServiceResult.Success();
        }

        public ServiceResult Reject()
        {
            if (IsApproved) return ServiceResult.Failure("Không thể từ chối kỹ năng đã được duyệt.");
            if (Status != EntityStatus.Active) return ServiceResult.Failure("Kỹ năng không còn chờ duyệt.");
            UpdateStatus(EntityStatus.Deleted);
            return ServiceResult.Success();
        }

        public ServiceResult LinkRelatedSkill(Guid relatedSkillId)
        {
            if (relatedSkillId == Guid.Empty) return ServiceResult.Failure("RelatedSkillId không hợp lệ.");
            if (relatedSkillId == Id) return ServiceResult.Failure("Không thể liên kết kỹ năng với chính nó.");
            if (!_relatedSkills.Any(skill => skill.SkillId == relatedSkillId))
                _relatedSkills.Add(RelatedSkill.Create(Id, relatedSkillId));
            return ServiceResult.Success();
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
            if (_skills.Any(s => string.Equals(s.SkillName, name, StringComparison.OrdinalIgnoreCase)))
                return ServiceResult<Skill>.Failure("Kỹ năng đã tồn tại trong danh mục.");

            var ServiceResult = Skill.CreateByAdmin(name, category);
            if (ServiceResult.IsSuccess) _skills.Add(ServiceResult.Data!);
            return ServiceResult;
        }

        public ServiceResult<Skill> Propose(string name, SkillCategory category, string suggestedBy)
        {
            if (_skills.Any(s => string.Equals(s.SkillName, name, StringComparison.OrdinalIgnoreCase)))
                return ServiceResult<Skill>.Failure("Kỹ năng đã tồn tại hoặc đang chờ duyệt.");

            var ServiceResult = Skill.Propose(name, category, suggestedBy);
            if (ServiceResult.IsSuccess) _skills.Add(ServiceResult.Data!);
            return ServiceResult;
        }

        public ServiceResult Approve(Guid skillId)
        {
            var skill = _skills.FirstOrDefault(s => s.Id == skillId);
            if (skill == null) return ServiceResult.Failure("Không tìm thấy kỹ năng.");
            return skill.Approve();
        }

        public ServiceResult Reject(Guid skillId)
        {
            var skill = _skills.FirstOrDefault(s => s.Id == skillId);
            if (skill == null) return ServiceResult.Failure("Không tìm thấy kỹ năng.");
            if (skill.IsApproved) return ServiceResult.Failure("Không thể từ chối kỹ năng đã được duyệt.");
            _skills.Remove(skill);
            return ServiceResult.Success();
        }

    }
}
