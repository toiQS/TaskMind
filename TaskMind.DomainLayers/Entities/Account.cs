using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities
{
    #region account
    /// <summary>Tài khoản người dùng, gồm hồ sơ và thông tin bảo mật.</summary>
    public abstract class Account : EntityBase
    {
        public Profile Profile { get; private set; } = null!;
        public Security Security { get; private set; } = null!;
        public bool IsVerified { get; private set; }

        protected Account() : base(EntityStatus.Pending) { }

        /// <summary>Khởi tạo hồ sơ và thông tin bảo mật cho tài khoản mới.</summary>
        protected ServiceResult InitializeWithCredentials(string citizenId, string email, string passwordHash)
        {
            // Chỉ được khởi tạo một lần để không ghi đè thông tin đã có
            if (Profile is not null || Security is not null)
                return ServiceResult.Conflict("Tài khoản đã được khởi tạo.");

            var profileResult = Profile.CreateProfile(Id, email, citizenId);
            if (!profileResult.IsSuccess)
                return ServiceResult.Failure(profileResult.Message);

            var securityResult = Security.Create(Id, passwordHash);
            if (!securityResult.IsSuccess)
                return ServiceResult.Failure(securityResult.Message);

            Profile = profileResult.Data!;
            Security = securityResult.Data!;
            return ServiceResult.Success("Khởi tạo tài khoản thành công.");
        }

        /// <summary>Xác minh tài khoản đang chờ.</summary>
        public ServiceResult Verify()
        {
            if (IsVerified)
                return ServiceResult.Failure("Tài khoản đã được xác minh.");
            // Không để việc xác minh vô tình mở khóa tài khoản
            if (Status != EntityStatus.Pending)
                return ServiceResult.Conflict("Chỉ xác minh được tài khoản đang chờ.");

            var result = UpdateStatus(EntityStatus.Active);
            if (!result.IsSuccess) return result;

            IsVerified = true;
            return ServiceResult.Success("Xác minh tài khoản thành công.");
        }

        /// <summary>Xác minh tài khoản bằng mã gửi qua email.</summary>
        public ServiceResult VerifyEmail(string tokenHash)
        {
            if (IsVerified || Status != EntityStatus.Pending)
                return ServiceResult.Conflict("Tài khoản không ở trạng thái chờ xác minh.");

            var result = Security.ConsumeEmailVerificationToken(tokenHash, DateTime.UtcNow);
            return result.IsSuccess ? Verify() : result;
        }

        /// <summary>Đổi mật khẩu.</summary>
        public ServiceResult ChangePassword(string newPasswordHash)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");

            var result = Security.UpdatePassword(newPasswordHash);
            if (result.IsSuccess) MarkUpdated();
            return result;
        }

        /// <summary>Đặt lại mật khẩu bằng mã một lần.</summary>
        public ServiceResult ResetPassword(string tokenHash, string newPasswordHash)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            // Kiểm tra trước để không làm mất mã khi mật khẩu mới không hợp lệ
            if (string.IsNullOrWhiteSpace(newPasswordHash))
                return ServiceResult.Failure("Mật khẩu băm mới không được để trống.");

            var result = Security.ConsumePasswordResetToken(tokenHash, DateTime.UtcNow);
            return result.IsSuccess ? ChangePassword(newPasswordHash) : result;
        }

        /// <summary>Cấp refresh token khi đăng nhập hoặc làm mới phiên.</summary>
        public ServiceResult IssueRefreshToken(string tokenHash, DateTime expiresAtUtc)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");

            return Security.RotateRefreshToken(tokenHash, expiresAtUtc);
        }

        /// <summary>Khóa tài khoản và thu hồi phiên đăng nhập.</summary>
        public ServiceResult Block()
        {
            var result = UpdateStatus(EntityStatus.Blocked);
            if (result.IsSuccess) Security.RevokeRefreshToken();
            return result;
        }

        /// <summary>Mở khóa tài khoản.</summary>
        public ServiceResult Unblock()
        {
            if (Status != EntityStatus.Blocked)
                return ServiceResult.Conflict("Tài khoản không bị khóa.");

            return UpdateStatus(IsVerified ? EntityStatus.Active : EntityStatus.Pending);
        }

        /// <summary>Xóa mềm tài khoản.</summary>
        public ServiceResult Delete()
        {
            var result = UpdateStatus(EntityStatus.Deleted);
            if (result.IsSuccess) Security.RevokeRefreshToken();
            return result;
        }
    }
    #endregion

    #region admin
    /// <summary>Tài khoản quản trị hệ thống.</summary>
    public class Admin : Account
    {
        private Admin() { }

        public static ServiceResult<Admin> Create(string citizenId, string email, string passwordHash)
        {
            var admin = new Admin();
            var result = admin.InitializeWithCredentials(citizenId, email, passwordHash);
            return result.IsSuccess
                ? ServiceResult<Admin>.Success(admin)
                : ServiceResult<Admin>.Failure(result.Message);
        }
        #region quản lý tài khoản
        /// <summary>Tạo thêm tài khoản quản trị; tài khoản mới ở trạng thái chờ xác minh.</summary>
        public ServiceResult<Admin> CreateAdmin(string citizenId, string email, string passwordHash) =>
            Status == EntityStatus.Active
                ? Create(citizenId, email, passwordHash)
                : ServiceResult<Admin>.Forbidden(Denied);

        public ServiceResult BlockUser(User user) => OnTarget(user, () => user.Block());

        public ServiceResult UnblockUser(User user) => OnTarget(user, () => user.Unblock());

        public ServiceResult DeleteUser(User user) => OnTarget(user, () => user.Delete());
        #endregion

        #region quản lý hội thoại
        public ServiceResult CloseChat(Chat chat) => OnTarget(chat, () =>
        {
            chat.Close();
            return ServiceResult.Success();
        });
        #endregion

        #region quản lý công ty
        public ServiceResult ApproveCompany(Company company) =>
            OnTarget(company, () => company.Approve(isPlatformAdmin: true));

        public ServiceResult RejectCompany(Company company) =>
            OnTarget(company, () => company.RejectRegistration(isPlatformAdmin: true));

        public ServiceResult SuspendCompany(Company company) => OnTarget(company, () => company.Suspend());

        public ServiceResult ReactivateCompany(Company company) => OnTarget(company, () => company.Reactivate());

        /// <summary>Chuyển quyền Owner bắt buộc, có ghi lại admin thực hiện và lý do.</summary>
        public ServiceResult ForceTransferOwnership(Company company, Guid newOwnerUserId, string reason) =>
            OnTarget(company, () => company.ForceTransferOwnership(true, Id, newOwnerUserId, reason));
        #endregion

        #region quản lý kỹ năng
        /// <summary>Tạo kỹ năng mới, được duyệt ngay.</summary>
        public ServiceResult<Skill> CreateSkill(SkillCatalog catalog, string name, SkillCategory category)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess
                ? catalog.AddByAdmin(name, category)
                : ServiceResult<Skill>.Failure(check.Message);
        }

        /// <summary>Duyệt kỹ năng được đề xuất.</summary>
        public ServiceResult ApproveSkill(SkillCatalog catalog, Guid skillId)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.Approve(skillId) : check;
        }

        /// <summary>Từ chối kỹ năng được đề xuất.</summary>
        public ServiceResult RejectSkill(SkillCatalog catalog, Guid skillId)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.Reject(skillId) : check;
        }

        /// <summary>Sửa tên và danh mục kỹ năng.</summary>
        public ServiceResult UpdateSkill(SkillCatalog catalog, Guid skillId, string name, SkillCategory category)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.Update(skillId, name, category) : check;
        }

        /// <summary>Ngừng sử dụng kỹ năng. Người dùng đã có kỹ năng vẫn được giữ.</summary>
        public ServiceResult DeactivateSkill(SkillCatalog catalog, Guid skillId)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.Deactivate(skillId) : check;
        }

        /// <summary>Đưa kỹ năng đã ngừng vào sử dụng lại.</summary>
        public ServiceResult ActivateSkill(SkillCatalog catalog, Guid skillId)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.Activate(skillId) : check;
        }

        /// <summary>Liên kết hai kỹ năng liên quan (hai chiều).</summary>
        public ServiceResult LinkSkills(SkillCatalog catalog, Guid skillId, Guid relatedSkillId)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.Link(skillId, relatedSkillId) : check;
        }

        /// <summary>Bỏ liên kết hai kỹ năng.</summary>
        public ServiceResult UnlinkSkills(SkillCatalog catalog, Guid skillId, Guid relatedSkillId)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.Unlink(skillId, relatedSkillId) : check;
        }

        /// <summary>Đặt kỹ năng cha (null để bỏ), ví dụ .NET là nhánh của C#.</summary>
        public ServiceResult SetParentSkill(SkillCatalog catalog, Guid skillId, Guid? parentSkillId)
        {
            var check = CheckCanManageSkills(catalog);
            return check.IsSuccess ? catalog.SetParent(skillId, parentSkillId) : check;
        }

        private ServiceResult CheckCanManageSkills(SkillCatalog catalog)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            if (catalog is null)
                return ServiceResult.NotFound("Không tìm thấy danh mục kỹ năng.");
            return ServiceResult.Success();
        }
        #endregion

        #region quản lý trường học
        /// <summary>Xác minh trường đăng ký.</summary>
        public ServiceResult ApproveSchool(School school)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            return school is null ? ServiceResult.NotFound("Không tìm thấy trường.") : school.Verify();
        }

        /// <summary>Từ chối trường đăng ký chưa được xác minh.</summary>
        public ServiceResult RejectSchool(School school) => OnTarget(school, () => school.IsVerified
            ? ServiceResult.Conflict("Trường đã được xác minh, chỉ có thể tạm ngưng.")
            : school.UpdateStatus(EntityStatus.Deleted));

        public ServiceResult SuspendSchool(School school) => OnTarget(school, () =>
            school.IsVerified && school.Status == EntityStatus.Active
                ? school.UpdateStatus(EntityStatus.Blocked)
                : ServiceResult.Conflict("Chỉ tạm ngưng được trường đang hoạt động."));

        public ServiceResult ReactivateSchool(School school) => OnTarget(school, () =>
            school.Status == EntityStatus.Blocked
                ? school.UpdateStatus(EntityStatus.Active)
                : ServiceResult.Conflict("Trường không ở trạng thái tạm ngưng."));
        #endregion

        #region quản lý đề thi
        /// <summary>Duyệt đề thi mới.</summary>
        public ServiceResult ApproveTest(TestPaper testPaper)
        {
            var check = CheckCanManageTests(testPaper is not null);
            return check.IsSuccess ? testPaper!.Approve() : check;
        }

        /// <summary>Từ chối đề thi đang chờ duyệt.</summary>
        public ServiceResult RejectTest(TestPaper testPaper)
        {
            var check = CheckCanManageTests(testPaper is not null);
            return check.IsSuccess ? testPaper!.Reject() : check;
        }

        /// <summary>Chấm câu tự luận hoặc câu nộp tệp.</summary>
        public ServiceResult GradeAnswer(TestAttempt attempt, Guid questionId, decimal score)
        {
            var check = CheckCanManageTests(attempt is not null);
            return check.IsSuccess ? attempt!.Grade(questionId, score) : check;
        }

        private ServiceResult CheckCanManageTests(bool found)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");
            return found ? ServiceResult.Success() : ServiceResult.NotFound("Không tìm thấy dữ liệu bài thi.");
        }
        #endregion

        #region hợp đồng nền tảng và phí
        public ServiceResult<PlatformContract> DraftContract(ServicePackage package, Guid companyId,
            string number, DateTime effectiveUtc, DateTime? expiryUtc, string fileId) =>
            package is null
                ? ServiceResult<PlatformContract>.NotFound("Không tìm thấy gói dịch vụ.")
                : package.DraftContract(this, companyId, number, effectiveUtc, expiryUtc, fileId);

        public ServiceResult SubmitContract(PlatformContract contract) =>
            PlatformContracting.Submit(contract, this);

        public ServiceResult SignContract(PlatformContract contract) =>
            PlatformContracting.Sign(contract, this, DateTime.UtcNow);

        public ServiceResult CancelContract(PlatformContract contract) =>
            PlatformContracting.Cancel(contract, this);

        public ServiceResult TerminateContract(PlatformContract contract, string reason) =>
            PlatformContracting.Terminate(contract, this, reason, DateTime.UtcNow);

        /// <param name="transactionValue">Chỉ dùng cho phí giao dịch.</param>
        public ServiceResult<PlatformFee> ChargeFee(PlatformContract contract, PlatformFeeKind kind,
            string reference, DateTime occurredAtUtc, IEnumerable<PlatformFee> existing,
            decimal transactionValue = 0) =>
            Status == EntityStatus.Active
                ? PlatformFee.Charge(contract, kind, reference, occurredAtUtc, existing, transactionValue)
                : ServiceResult<PlatformFee>.Forbidden(Denied);

        public ServiceResult MarkFeePaid(PlatformFee fee) => OnTarget(fee, () => fee.MarkPaid(this));

        public ServiceResult CancelFee(PlatformFee fee) => OnTarget(fee, () => fee.Cancel(this));
        #endregion

        #region gói dịch vụ
        public ServiceResult<ServicePackage> CreateServicePackage(string name, string? description,
            decimal transactionRatePercent, decimal? fixedTransactionFee, decimal cooperationFee,
            decimal monthlyMaintenanceFee, decimal advertisingFee, string supportCommitment,
            IEnumerable<ServicePackage> existing) =>
            ServicePackage.Create(this, name, description, transactionRatePercent, fixedTransactionFee,
                cooperationFee, monthlyMaintenanceFee, advertisingFee, supportCommitment, existing);

        public ServiceResult UpdateServicePackage(ServicePackage package, string name, string? description,
            decimal transactionRatePercent, decimal? fixedTransactionFee, decimal cooperationFee,
            decimal monthlyMaintenanceFee, decimal advertisingFee, string supportCommitment,
            IEnumerable<ServicePackage> existing) =>
            OnTarget(package, () => package.Update(this, name, description, transactionRatePercent,
                fixedTransactionFee, cooperationFee, monthlyMaintenanceFee, advertisingFee,
                supportCommitment, existing));

        public ServiceResult DeactivateServicePackage(ServicePackage package) =>
            OnTarget(package, () => package.Deactivate(this));

        public ServiceResult ActivateServicePackage(ServicePackage package) =>
            OnTarget(package, () => package.Activate(this));
        #endregion

        #region hỗ trợ và phân xử
        public ServiceResult RespondSupport(SupportRequest request, bool accept) =>
            OnTarget(request, () => request.RespondAsPlatform(this, accept));

        public ServiceResult DeliverSupport(SupportRequest request) =>
            OnTarget(request, () => request.DeliverAsPlatform(this));

        /// <summary>Phân xử khoản trao đổi đang tranh chấp.</summary>
        public ServiceResult ResolveDispute(EconomicContract contract, Guid itemId, bool providerWins) =>
            Contracting.ResolveDispute(contract, this, itemId, providerWins);
        #endregion

        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        /// <summary>Kiểm tra admin đang hoạt động và đối tượng tồn tại trước khi thao tác.</summary>
        private ServiceResult OnTarget(object? target, Func<ServiceResult> action)
        {
            if (Status != EntityStatus.Active) return ServiceResult.Forbidden(Denied);
            return target is null ? ServiceResult.NotFound("Không tìm thấy dữ liệu.") : action();
        }
    }
    #endregion

    #region user
    /// <summary>Người dùng, là đối tượng duy nhất được ghi nhận kỹ năng.</summary>
    public class User : Account
    {
        private readonly List<UserSkill> _skills = new();
        public IReadOnlyCollection<UserSkill> Skills => _skills.AsReadOnly();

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
            if (!Enum.IsDefined(level))
                return ServiceResult.Failure("Cấp kỹ năng không hợp lệ.");
            if (_skills.Any(s => s.SkillId == skill.Id))
                return ServiceResult.Conflict("Kỹ năng đã được ghi nhận.");

            _skills.Add(UserSkill.Create(Id, skill.Id, level));
            MarkUpdated();
            return ServiceResult.Success("Ghi nhận kỹ năng thành công.");
        }

        /// <summary>Nâng kỹ năng lên một bậc.</summary>
        public ServiceResult UpgradeSkill(Guid skillId)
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
        /// Ghi nhận kết quả đạt môn ở trường: chưa có kỹ năng thì thêm mới,
        /// cấp thấp hơn thì nâng lên cấp của môn, không bao giờ hạ cấp.
        /// </summary>
        internal ServiceResult ApplySubjectSkill(Guid skillId, SkillLevel level)
        {
            if (Status != EntityStatus.Active)
                return ServiceResult.Forbidden("Tài khoản không hoạt động.");

            var userSkill = _skills.FirstOrDefault(s => s.SkillId == skillId);
            if (userSkill is null)
                _skills.Add(UserSkill.Create(Id, skillId, level));
            else
                userSkill.RaiseTo(level);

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
    #endregion

    #region user skill
    /// <summary>Kỹ năng của một người dùng kèm cấp độ.</summary>
    public class UserSkill : EntityBase
    {
        public Guid UserId { get; private set; }
        public Guid SkillId { get; private set; }
        public SkillLevel Level { get; private set; }

        private UserSkill() { }

        internal static UserSkill Create(Guid userId, Guid skillId, SkillLevel level) =>
            new() { UserId = userId, SkillId = skillId, Level = level };

        internal ServiceResult Upgrade()
        {
            if (Level == SkillLevel.Expert)
                return ServiceResult.Conflict("Kỹ năng đã ở cấp cao nhất.");

            Level = Level.Next();
            MarkUpdated();
            return ServiceResult.Success("Nâng cấp kỹ năng thành công.");
        }

        internal void RaiseTo(SkillLevel level)
        {
            if (level.GetRank() <= Level.GetRank()) return;
            Level = level;
            MarkUpdated();
        }

        internal ServiceResult Downgrade(int steps)
        {
            if (steps <= 0)
                return ServiceResult.Failure("Số bậc hạ cấp phải lớn hơn 0.");
            if (Level == SkillLevel.Beginner)
                return ServiceResult.Conflict("Kỹ năng đã ở cấp thấp nhất.");

            Level = Level.Downgrade(steps);
            MarkUpdated();
            return ServiceResult.Success("Hạ cấp kỹ năng thành công.");
        }
    }
    #endregion
}