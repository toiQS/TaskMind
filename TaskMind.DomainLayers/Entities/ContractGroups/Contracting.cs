using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.ContractGroups;

    /// <summary>Phân quyền hợp đồng: HR được soạn HĐ lao động; chỉ Owner ký thay công ty.</summary>
    public static class Contracting
    {
        private const string Denied = "Bạn không có quyền thực hiện thao tác này.";

        private static bool IsOwner(Company? company, Guid userId) =>
            company is not null && company.HasRole(userId, CompanyType.Owner);

        private static bool CanDraftLabor(Company? company, Guid userId) =>
            company is not null && company.CanDraftLaborContract(userId);

        public static ServiceResult<LaborContract> DraftLabor(Company company, Guid actorUserId, Guid userId,
            Guid? applicationId, string number, string position, string jobDescription, string workingSchedule,
            decimal salary, DateTime effectiveUtc, DateTime? expiryUtc, string fileId) =>
            CanDraftLabor(company, actorUserId)
                ? LaborContract.Create(company.Id, userId, applicationId, number, position, jobDescription,
                    workingSchedule, salary, effectiveUtc, expiryUtc, fileId)
                : ServiceResult<LaborContract>.Forbidden(Denied);

        public static ServiceResult<EconomicContract> DraftEconomic(Company companyA, Guid actorUserId,
            Guid companyBId, string number, string title, decimal value, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(companyA, actorUserId)
                ? EconomicContract.Create(companyA.Id, companyBId, number, title, value,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<EconomicContract>.Forbidden(Denied);

        public static ServiceResult<PartnershipContract> DraftPartnership(Company company, Guid actorUserId,
            Guid schoolId, string number, string title, string scope, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(company, actorUserId)
                ? PartnershipContract.Create(company.Id, schoolId, number, title, scope,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<PartnershipContract>.Forbidden(Denied);

        /// <summary>Công ty bên A gửi hợp đồng đi ký.</summary>
        public static ServiceResult Submit(Contract contract, Company companyA, Guid actorUserId) =>
            IsPartyA(contract, companyA, actorUserId) ? contract.Submit() : ServiceResult.Forbidden(Denied);

        public static ServiceResult Cancel(Contract contract, Company companyA, Guid actorUserId) =>
            IsPartyA(contract, companyA, actorUserId) ? contract.Cancel() : ServiceResult.Forbidden(Denied);

        public static ServiceResult SignAsCompanyA(Contract contract, Company companyA, Guid ownerUserId,
            DateTime nowUtc) =>
            IsOwner(companyA, ownerUserId) && PartyA(contract) == companyA.Id
                ? contract.Sign(ContractSide.A, ownerUserId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult SignAsEmployee(LaborContract contract, User user, DateTime nowUtc) =>
            contract is not null && user is { Status: EntityStatus.Active } && contract.UserId == user.Id
                ? contract.Sign(ContractSide.B, user.Id, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult<CooperationContract> DraftCooperation(Company companyA, Guid actorUserId,
            Guid companyBId, string number, string title, string scope, DateTime effectiveUtc,
            DateTime? expiryUtc, string fileId) =>
            IsOwner(companyA, actorUserId)
                ? CooperationContract.Create(companyA.Id, companyBId, number, title, scope,
                    effectiveUtc, expiryUtc, fileId)
                : ServiceResult<CooperationContract>.Forbidden(Denied);

        public static ServiceResult AddExchangeItem(EconomicContract contract, Company companyA, Guid actorUserId,
            ExchangeKind kind, Guid providerCompanyId, string description, decimal value, Guid? referenceId,
            DateTime dueAtUtc, ProjectDealType? projectDeal = null, DateTime? licenseEndsAtUtc = null) =>
            contract is not null && IsOwner(companyA, actorUserId) && contract.CompanyAId == companyA.Id
                ? contract.AddItem(kind, providerCompanyId, description, value, referenceId, dueAtUtc,
                    projectDeal, licenseEndsAtUtc)
                : ServiceResult.Forbidden(Denied);

        /// <summary>Bên cung cấp báo đã giao.</summary>
        public static ServiceResult DeliverItem(EconomicContract contract, Company provider, Guid actorUserId,
            Guid itemId, DateTime nowUtc)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is null || !IsOwner(provider, actorUserId) || item.ProviderCompanyId != provider.Id)
                return ServiceResult.Forbidden(Denied);
            return contract!.IsInForce(nowUtc)
                ? item.Move(item.Progress == ExchangeStatus.Rejected
                    ? ExchangeStatus.Rejected : ExchangeStatus.Pending, ExchangeStatus.Delivered)
                : ServiceResult.Conflict("Hợp đồng không còn hiệu lực.");
        }

        /// <summary>Bên nhận xác nhận, được phép sau khi hợp đồng kết thúc.</summary>
        public static ServiceResult ConfirmItem(EconomicContract contract, Company receiver, Guid actorUserId,
            Guid itemId)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is null || !IsOwner(receiver, actorUserId) || item.ProviderCompanyId == receiver.Id ||
                (receiver.Id != contract!.CompanyAId && receiver.Id != contract.CompanyBId))
                return ServiceResult.Forbidden(Denied);
            if (item.Kind == ExchangeKind.Project)
                return ServiceResult.Conflict("Khoản dự án được nhận qua ProjectExchange.Accept.");
            return item.Move(ExchangeStatus.Delivered, ExchangeStatus.Confirmed);
        }

        public static ServiceResult SetConfidentiality(EconomicContract contract, Company companyA,
            Guid actorUserId, string clause, DateTime untilUtc) =>
            contract is not null && IsOwner(companyA, actorUserId) && contract.CompanyAId == companyA.Id
                ? contract.SetConfidentiality(clause, untilUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult RejectItem(EconomicContract contract, Company receiver, Guid actorUserId,
            Guid itemId, string reason)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            return item is not null && IsOwner(receiver, actorUserId) && item.ProviderCompanyId != receiver.Id &&
                   (receiver.Id == contract!.CompanyAId || receiver.Id == contract.CompanyBId)
                ? item.Reject(reason)
                : ServiceResult.Forbidden(Denied);
        }

        /// <summary>Bên cung cấp không đồng ý việc bị từ chối, chuyển admin nền tảng phân xử.</summary>
        public static ServiceResult DisputeItem(EconomicContract contract, Company provider, Guid actorUserId,
            Guid itemId)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            if (item is null || !IsOwner(provider, actorUserId) || item.ProviderCompanyId != provider.Id ||
                item.IsArbitrated)
                return ServiceResult.Forbidden(Denied);
            return item.Move(ExchangeStatus.Rejected, ExchangeStatus.Disputed);
        }

        public static ServiceResult ResolveDispute(EconomicContract contract, Admin admin, Guid itemId,
            bool providerWins)
        {
            var item = contract?.Items.FirstOrDefault(i => i.Id == itemId);
            return item is not null && admin is { Status: EntityStatus.Active }
                ? item.Resolve(providerWins)
                : ServiceResult.Forbidden(Denied);
        }

        public static ServiceResult SignAsCompanyB(Contract contract, Company companyB, Guid ownerUserId,
            DateTime nowUtc) =>
            IsOwner(companyB, ownerUserId) && PartnerB(contract) == companyB.Id
                ? contract.Sign(ContractSide.B, ownerUserId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult TerminateAsCompanyB(Contract contract, Company companyB, Guid ownerUserId,
            string reason, DateTime nowUtc) =>
            IsOwner(companyB, ownerUserId) && PartnerB(contract) == companyB.Id
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);

        private static Guid? PartnerB(Contract contract) => contract switch
        {
            EconomicContract c => c.CompanyBId,
            CooperationContract c => c.CompanyBId,
            PlatformContract c => c.CompanyId,
            _ => null
        };

        public static ServiceResult SignAsSchool(PartnershipContract contract, School school, Guid userId,
            DateTime nowUtc) =>
            contract is not null && school is not null && contract.SchoolId == school.Id &&
            school.IsSchoolAdmin(userId)
                ? contract.Sign(ContractSide.B, userId, nowUtc)
                : ServiceResult.Forbidden(Denied);

        public static ServiceResult TerminateAsSchool(PartnershipContract contract, School school, Guid userId,
            string reason, DateTime nowUtc) =>
            contract is not null && school is not null && contract.SchoolId == school.Id &&
            school.IsSchoolAdmin(userId)
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);

        /// <summary>Chấm dứt từ phía công ty A.</summary>
        public static ServiceResult Terminate(Contract contract, Company companyA, Guid ownerUserId,
            string reason, DateTime nowUtc) =>
            IsOwner(companyA, ownerUserId) && PartyA(contract) == companyA.Id
                ? contract.Terminate(reason, nowUtc)
                : ServiceResult.Forbidden(Denied);

        private static bool IsPartyA(Contract contract, Company company, Guid userId) =>
            company is not null && PartyA(contract) == company.Id &&
            (contract is LaborContract ? CanDraftLabor(company, userId) : IsOwner(company, userId));

        private static Guid? PartyA(Contract contract) => contract switch
        {
            LaborContract c => c.CompanyId,
            EconomicContract c => c.CompanyAId,
            CooperationContract c => c.CompanyAId,
            PartnershipContract c => c.CompanyId,
            _ => null
        };
    }
