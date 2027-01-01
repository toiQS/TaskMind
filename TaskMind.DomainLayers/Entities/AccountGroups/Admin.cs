using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.ChatGroups;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Entities.ContractGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AccountGroups;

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

        public ServiceResult UpgradeUserSkill(User user, Guid skillId) =>
            OnTarget(user, () => user.UpgradeSkill(skillId));

        public ServiceResult DecideSkillLevelUpRequest(SkillLevelUpRequest request, bool approve, string? reason) =>
            OnTarget(request, () => request.Decide(approve, reason));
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
