using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record PackageTerms(string Name, string? Description, decimal TransactionRatePercent,
    decimal? FixedTransactionFee, decimal CooperationFee, decimal MonthlyMaintenanceFee, decimal AdvertisingFee,
    string SupportCommitment);
public sealed record PackageItem(Guid Id, PackageTerms Terms, bool IsActive);
public sealed record DraftContractRequest(Guid PackageId, Guid CompanyId, string Number, DateTime EffectiveUtc,
    DateTime? ExpiryUtc, string FileId);
public sealed record ContractItem(Guid Id, string Number, Guid CompanyId, Guid? PackageId, string Status,
    DateTime EffectiveUtc, DateTime? ExpiryUtc);
public sealed record ChargeFeeRequest(Guid ContractId, PlatformFeeKind Kind, string Reference,
    DateTime OccurredAtUtc, decimal TransactionValue = 0);
public sealed record FeeItem(Guid Id, Guid ContractId, string Kind, string Reference, decimal Amount, string Status);
public sealed record SupportItem(Guid Id, Guid CompanyId, string Category, string Title, string Description,
    string Status, DateTime? NeededByUtc);
public sealed record DisputeItemResult(Guid ContractId, Guid ItemId, Guid ProviderCompanyId, string Kind,
    string Description, string? RejectionReason);
public enum ContractAction { Submit, Sign, Cancel, Terminate }

public sealed record ListServicePackagesQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<PackageItem>>>;
public sealed record CreateServicePackageCommand(PackageTerms Terms) : IRequest<ServiceResult<Guid>>;
public sealed record UpdateServicePackageCommand(Guid Id, PackageTerms Terms) : IRequest<ServiceResult>;
public sealed record SetServicePackageActiveCommand(Guid Id, bool IsActive) : IRequest<ServiceResult>;
public sealed record ListPlatformContractsQuery(Guid? CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ContractItem>>>;
public sealed record DraftPlatformContractCommand(DraftContractRequest Data) : IRequest<ServiceResult<Guid>>;
public sealed record ChangePlatformContractCommand(Guid Id, ContractAction Action, string? Reason = null)
    : IRequest<ServiceResult>;
public sealed record ListPlatformFeesQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<FeeItem>>>;
public sealed record ChargePlatformFeeCommand(ChargeFeeRequest Data) : IRequest<ServiceResult<Guid>>;
public sealed record SettlePlatformFeeCommand(Guid Id, bool Paid) : IRequest<ServiceResult>;
public sealed record ListPlatformSupportQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<SupportItem>>>;
public sealed record RespondPlatformSupportCommand(Guid Id, bool Accept) : IRequest<ServiceResult>;
public sealed record DeliverPlatformSupportCommand(Guid Id) : IRequest<ServiceResult>;
public sealed record ListDisputesQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<DisputeItemResult>>>;
public sealed record ResolveDisputeCommand(Guid ContractId, Guid ItemId, bool ProviderWins) : IRequest<ServiceResult>;

public sealed class AdminBillingHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListServicePackagesQuery, ServiceResult<PageResult<PackageItem>>>,
    IRequestHandler<CreateServicePackageCommand, ServiceResult<Guid>>,
    IRequestHandler<UpdateServicePackageCommand, ServiceResult>,
    IRequestHandler<SetServicePackageActiveCommand, ServiceResult>,
    IRequestHandler<ListPlatformContractsQuery, ServiceResult<PageResult<ContractItem>>>,
    IRequestHandler<DraftPlatformContractCommand, ServiceResult<Guid>>,
    IRequestHandler<ChangePlatformContractCommand, ServiceResult>,
    IRequestHandler<ListPlatformFeesQuery, ServiceResult<PageResult<FeeItem>>>,
    IRequestHandler<ChargePlatformFeeCommand, ServiceResult<Guid>>,
    IRequestHandler<SettlePlatformFeeCommand, ServiceResult>,
    IRequestHandler<ListPlatformSupportQuery, ServiceResult<PageResult<SupportItem>>>,
    IRequestHandler<RespondPlatformSupportCommand, ServiceResult>,
    IRequestHandler<DeliverPlatformSupportCommand, ServiceResult>,
    IRequestHandler<ListDisputesQuery, ServiceResult<PageResult<DisputeItemResult>>>,
    IRequestHandler<ResolveDisputeCommand, ServiceResult>
{
    public Task<ServiceResult<PageResult<PackageItem>>> Handle(ListServicePackagesQuery q, CancellationToken ct) =>
        db.Read(session, () => db.ServicePackages.AsNoTracking().Where(p => p.Status != EntityStatus.Deleted)
            .OrderBy(p => p.Name).ToPage(q.Page, q.PageSize, p => new PackageItem(p.Id,
                new PackageTerms(p.Name, p.Description, p.TransactionRatePercent, p.FixedTransactionFee,
                    p.CooperationFee, p.MonthlyMaintenanceFee, p.AdvertisingFee, p.SupportCommitment),
                p.Status == EntityStatus.Active), ct), ct);

    public Task<ServiceResult<Guid>> Handle(CreateServicePackageCommand c, CancellationToken ct) =>
        db.WriteData<Guid>(session, async admin =>
        {
            var t = c.Terms;
            var created = admin.CreateServicePackage(t.Name, t.Description, t.TransactionRatePercent,
                t.FixedTransactionFee, t.CooperationFee, t.MonthlyMaintenanceFee, t.AdvertisingFee,
                t.SupportCommitment, await db.ServicePackages.ToListAsync(ct));
            if (!created.IsSuccess) return AdminSupport.Fail<Guid>(created.Status, created.Message);
            db.ServicePackages.Add(created.Data!);
            return ServiceResult<Guid>.Success(created.Data!.Id);
        }, ct);

    public Task<ServiceResult> Handle(UpdateServicePackageCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var all = await db.ServicePackages.ToListAsync(ct);
            if (all.FirstOrDefault(p => p.Id == c.Id) is not { } package) return AdminSupport.Missing();
            var t = c.Terms;
            return admin.UpdateServicePackage(package, t.Name, t.Description, t.TransactionRatePercent,
                t.FixedTransactionFee, t.CooperationFee, t.MonthlyMaintenanceFee, t.AdvertisingFee,
                t.SupportCommitment, all);
        }, ct);

    public Task<ServiceResult> Handle(SetServicePackageActiveCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var package = await db.ServicePackages.SingleOrDefaultAsync(p => p.Id == c.Id, ct);
            if (package is null) return AdminSupport.Missing();
            return c.IsActive ? admin.ActivateServicePackage(package) : admin.DeactivateServicePackage(package);
        }, ct);

    public Task<ServiceResult<PageResult<ContractItem>>> Handle(ListPlatformContractsQuery q,
        CancellationToken ct) => db.Read(session, () =>
    {
        var source = db.PlatformContracts.AsNoTracking();
        if (q.CompanyId is { } id) source = source.Where(c => c.CompanyId == id);
        if (Enum.TryParse<ContractStatus>(q.Status, true, out var status))
            source = source.Where(c => c.Progress == status);
        return source.OrderByDescending(c => c.CreateAt).ToPage(q.Page, q.PageSize,
            c => new ContractItem(c.Id, c.ContractNumber, c.CompanyId, c.ServicePackageId, c.Progress.ToString(),
                c.EffectiveDateUtc, c.ExpiryDateUtc), ct);
    }, ct);

    public Task<ServiceResult<Guid>> Handle(DraftPlatformContractCommand c, CancellationToken ct) =>
        db.WriteData<Guid>(session, async admin =>
        {
            var d = c.Data;
            if (!await db.Companies.AnyAsync(x => x.Id == d.CompanyId && x.Status == EntityStatus.Active, ct))
                return ServiceResult<Guid>.NotFound("Không tìm thấy công ty đang hoạt động.");
            var package = await db.ServicePackages.SingleOrDefaultAsync(p => p.Id == d.PackageId, ct);
            var drafted = admin.DraftContract(package!, d.CompanyId, d.Number, d.EffectiveUtc, d.ExpiryUtc, d.FileId);
            if (!drafted.IsSuccess) return AdminSupport.Fail<Guid>(drafted.Status, drafted.Message);
            db.PlatformContracts.Add(drafted.Data!);
            return ServiceResult<Guid>.Success(drafted.Data!.Id);
        }, ct);

    public Task<ServiceResult> Handle(ChangePlatformContractCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var contract = await db.PlatformContracts.SingleOrDefaultAsync(x => x.Id == c.Id, ct);
            if (contract is null) return AdminSupport.Missing();
            return c.Action switch
            {
                ContractAction.Submit => admin.SubmitContract(contract),
                ContractAction.Sign => admin.SignContract(contract),
                ContractAction.Cancel => admin.CancelContract(contract),
                _ => admin.TerminateContract(contract, c.Reason ?? string.Empty)
            };
        }, ct);

    public Task<ServiceResult<PageResult<FeeItem>>> Handle(ListPlatformFeesQuery q, CancellationToken ct) =>
        db.Read(session, () =>
        {
            var source = db.PlatformFees.AsNoTracking();
            if (Enum.TryParse<FeeStatus>(q.Status, true, out var status))
                source = source.Where(f => f.Progress == status);
            return source.OrderByDescending(f => f.CreateAt).ToPage(q.Page, q.PageSize,
                f => new FeeItem(f.Id, f.ContractId, f.Kind.ToString(), f.Reference, f.Amount,
                    f.Progress.ToString()), ct);
        }, ct);

    public Task<ServiceResult<Guid>> Handle(ChargePlatformFeeCommand c, CancellationToken ct) =>
        db.WriteData<Guid>(session, async admin =>
        {
            var d = c.Data;
            var contract = await db.PlatformContracts.SingleOrDefaultAsync(x => x.Id == d.ContractId, ct);
            var existing = await db.PlatformFees.Where(f => f.ContractId == d.ContractId).ToListAsync(ct);
            var charged = admin.ChargeFee(contract!, d.Kind, d.Reference, d.OccurredAtUtc, existing,
                d.TransactionValue);
            if (!charged.IsSuccess) return AdminSupport.Fail<Guid>(charged.Status, charged.Message);
            db.PlatformFees.Add(charged.Data!);
            return ServiceResult<Guid>.Success(charged.Data!.Id);
        }, ct);

    public Task<ServiceResult> Handle(SettlePlatformFeeCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var fee = await db.PlatformFees.SingleOrDefaultAsync(f => f.Id == c.Id, ct);
            if (fee is null) return AdminSupport.Missing();
            return c.Paid ? admin.MarkFeePaid(fee) : admin.CancelFee(fee);
        }, ct);

    public Task<ServiceResult<PageResult<SupportItem>>> Handle(ListPlatformSupportQuery q, CancellationToken ct) =>
        db.Read(session, () =>
        {
            var source = db.SupportRequests.AsNoTracking().Where(r => r.ToCompanyId == null);
            if (Enum.TryParse<SupportStatus>(q.Status, true, out var status))
                source = source.Where(r => r.Progress == status);
            return source.OrderBy(r => r.CreateAt).ToPage(q.Page, q.PageSize,
                r => new SupportItem(r.Id, r.FromCompanyId, r.Category.ToString(), r.Title, r.Description,
                    r.Progress.ToString(), r.NeededByUtc), ct);
        }, ct);

    public Task<ServiceResult> Handle(RespondPlatformSupportCommand c, CancellationToken ct) =>
        db.Write(session, async admin => await db.SupportRequests.SingleOrDefaultAsync(r => r.Id == c.Id, ct)
            is { } request ? admin.RespondSupport(request, c.Accept) : AdminSupport.Missing(), ct);

    public Task<ServiceResult> Handle(DeliverPlatformSupportCommand c, CancellationToken ct) =>
        db.Write(session, async admin => await db.SupportRequests.SingleOrDefaultAsync(r => r.Id == c.Id, ct)
            is { } request ? admin.DeliverSupport(request) : AdminSupport.Missing(), ct);

    public Task<ServiceResult<PageResult<DisputeItemResult>>> Handle(ListDisputesQuery q, CancellationToken ct) =>
        db.Read(session, () => db.ExchangeItems.AsNoTracking()
            .Where(i => i.Progress == ExchangeStatus.Disputed).OrderBy(i => i.UpdateAt)
            .ToPage(q.Page, q.PageSize, i => new DisputeItemResult(i.ContractId, i.Id, i.ProviderCompanyId,
                i.Kind.ToString(), i.Description, i.RejectionReason), ct), ct);

    public Task<ServiceResult> Handle(ResolveDisputeCommand c, CancellationToken ct) =>
        db.Write(session, async admin => await db.EconomicContracts.Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == c.ContractId, ct) is { } contract
            ? admin.ResolveDispute(contract, c.ItemId, c.ProviderWins)
            : AdminSupport.Missing(), ct);
}
