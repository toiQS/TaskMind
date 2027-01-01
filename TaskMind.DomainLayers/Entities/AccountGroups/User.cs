using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AccountGroups;

    /// <summary>Người dùng, là đối tượng duy nhất được ghi nhận kỹ năng.</summary>
    public class User : Account
    {
        private readonly List<UserSkill> _skills = new();
        public IReadOnlyCollection<UserSkill> Skills => _skills.AsReadOnly();
        private readonly List<UserBranchSkill> _branchSkills = new();
        public IReadOnlyCollection<UserBranchSkill> BranchSkills => _branchSkills.AsReadOnly();

        private User() { }

        public static ServiceResult<User> Register(string citizenId, string email, string passwordHash)
        {
            var user = new User();
            var result = user.InitializeWithCredentials(citizenId, email, passwordHash);
            return result.IsSuccess
                ? ServiceResult<User>.Success(user)
                : ServiceResult<User>.Failure(result.Message);
        }

        /// <summary>Ghi nhận một kỹ năng đã được duyệt.</summary>
        public ServiceResult AddSkill(Skill skill, SkillLevel level = SkillLevel.Beginner)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            if (skill is null)
                return ServiceResult.NotFound("Không tìm thấy kỹ năng.");
            if (!skill.IsApproved || skill.Status != EntityStatus.Active)
                return ServiceResult.Failure("Chỉ ghi nhận được kỹ năng đã được duyệt và còn hoạt động.");
            if (skill.ParentSkillId is not null)
                return ServiceResult.Failure("Kỹ năng nhánh không thể được tự thêm như kỹ năng chính.");
            if (!Enum.IsDefined(level))
                return ServiceResult.Failure("Cấp kỹ năng không hợp lệ.");
            if (_skills.Any(s => s.SkillId == skill.Id))
                return ServiceResult.Conflict("Kỹ năng đã được ghi nhận.");

            _skills.Add(UserSkill.Create(Id, skill.Id, level));
            MarkUpdated();
            return ServiceResult.Success("Ghi nhận kỹ năng thành công.");
        }

        /// <summary>Nâng kỹ năng lên một bậc.</summary>
        internal ServiceResult UpgradeSkill(Guid skillId)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            var userSkill = _skills.FirstOrDefault(s => s.SkillId == skillId);
            if (userSkill is null)
                return ServiceResult.NotFound("Kỹ năng chưa được ghi nhận.");

            var result = userSkill.Upgrade();
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        /// <summary>Hạ cấp kỹ năng, thấp nhất là Beginner.</summary>
        public ServiceResult DowngradeSkill(Guid skillId, int steps = 1)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            var userSkill = _skills.FirstOrDefault(s => s.SkillId == skillId);
            if (userSkill is null)
                return ServiceResult.NotFound("Kỹ năng chưa được ghi nhận.");

            var result = userSkill.Downgrade(steps);
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        /// <summary>Gỡ một kỹ năng đã ghi nhận.</summary>
        public ServiceResult RemoveSkill(Guid skillId)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            if (_skills.RemoveAll(s => s.SkillId == skillId) == 0)
                return ServiceResult.NotFound("Kỹ năng chưa được ghi nhận.");

            MarkUpdated();
            return ServiceResult.Success("Gỡ kỹ năng thành công.");
        }

        /// <summary>
        /// Ghi nhận kết quả môn học vào kỹ năng chính hoặc nhánh tương ứng.
        /// </summary>
        internal ServiceResult ApplySubjectSkill(Skill skill, SkillLevel level,
            IReadOnlyDictionary<Guid, Skill> skills)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            if (skill is null || !skill.IsApproved || skill.Status != EntityStatus.Active)
                return ServiceResult.Failure("Kỹ năng môn học không còn khả dụng.");
            if (!Enum.IsDefined(level))
                return ServiceResult.Failure("Cấp kỹ năng không hợp lệ.");

            if (skill.ParentSkillId is null)
            {
                var userSkill = _skills.FirstOrDefault(s => s.SkillId == skill.Id);
                if (userSkill is null)
                    _skills.Add(UserSkill.Create(Id, skill.Id, level));
                else
                    userSkill.RaiseTo(level);
            }
            else
            {
                var rootSkillId = UserBranchSkill.RootOf(skill, skills);
                if (rootSkillId == Guid.Empty)
                    return ServiceResult.Failure("Không thể xác định đầy đủ kỹ năng gốc của nhánh.");

                var branchSkill = _branchSkills.FirstOrDefault(s => s.SkillId == skill.Id);
                if (branchSkill is null)
                    _branchSkills.Add(UserBranchSkill.FromCourse(Id, skill.Id, rootSkillId, level));
                else
                    branchSkill.RecordCourseLevel(rootSkillId, level);
            }

            MarkUpdated();
            return ServiceResult.Success("Cập nhật kỹ năng theo môn học thành công.");
        }

        /// <summary>
        /// Áp dụng kết quả thi: cùng cấp thì đạt giữ nguyên, không đạt hạ một bậc;
        /// cấp cao hơn thì đạt mới được lên cấp.
        /// </summary>
        public ServiceResult ApplyTestResult(TestAttempt attempt)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            if (attempt is null || attempt.UserId != Id)
                return ServiceResult.NotFound("Không tìm thấy bài thi.");
            if (attempt.Progress != AttemptStatus.Graded)
                return ServiceResult.Conflict("Bài thi chưa chấm xong.");
            if (attempt.IsResultApplied)
                return ServiceResult.Conflict("Kết quả đã được áp dụng.");

            var test = attempt.TestPaper;
            var passed = attempt.IsPassed == true;
            var userSkill = _skills.FirstOrDefault(s => s.SkillId == test.SkillId);

            if (userSkill is null)
            {
                if (passed) _skills.Add(UserSkill.Create(Id, test.SkillId, test.Level));
            }
            else if (passed && test.Level.GetRank() > userSkill.Level.GetRank())
            {
                var result = userSkill.Upgrade();
                if (!result.IsSuccess) return result;
            }
            else if (!passed && test.Level == userSkill.Level && userSkill.Level != SkillLevel.Beginner)
            {
                var result = userSkill.Downgrade(1);
                if (!result.IsSuccess) return result;
            }

            attempt.MarkResultApplied();
            MarkUpdated();
            return ServiceResult.Success("Cập nhật kết quả thi thành công.");
        }
    }
