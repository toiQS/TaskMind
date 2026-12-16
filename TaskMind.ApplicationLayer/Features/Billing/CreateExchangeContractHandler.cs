using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.ObjectValues;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Handles the exchange contract creation workflow.</summary>
public sealed class CreateExchangeContractHandler
    : IRequestHandler<CreateExchangeContractCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CreateExchangeContractHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to create a exchange contract.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateExchangeContractCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Request.PaymentType, out PaymentType? paymentType) ||
            paymentType is null)
            return ServiceResult<Guid>.Failure("Hình thức thanh toán không hợp lệ.");
        var currency = command.Request.Currency?.Trim().ToUpperInvariant();
        if (currency is not { Length: 3 } || currency.Any(character => character is < 'A' or > 'Z'))
            return ServiceResult<Guid>.Failure("Mã tiền tệ phải gồm đúng 3 chữ cái ASCII.");
        if (command.Request.ContractValue < 0)
            return ServiceResult<Guid>.Failure("Giá trị hợp đồng không được âm.");

        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<Guid>.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        if (!project.IsExchangeProject)
            return ServiceResult<Guid>.Failure("Chỉ dự án trao đổi thương mại mới có hợp đồng giao dịch.");
        if (project.ProjectStatus is ProjectStatus.Completed or ProjectStatus.Cancelled)
            return ServiceResult<Guid>.Failure("Không thể tạo hợp đồng cho dự án đã kết thúc.");
        if (!await ProjectRules.IsProjectOwner(_db, actor, project.Id, ct))
            return ServiceResult<Guid>.Forbidden("Chỉ Owner của dự án mới có thể đề xuất hợp đồng.");
        var partyB = await _db.Accounts.SingleOrDefaultAsync(account =>
            account.Id == command.Request.PartyBAccountId &&
            account.IsVerified && account.Status == EntityStatus.Active, ct);
        if (partyB is null || partyB.Id == actor.Id)
            return ServiceResult<Guid>.Failure("Bên B phải là một tài khoản khác đang hoạt động.");

        var contract = ExchangeContract.Create(
            project.Id,
            actor.Id,
            partyB.Id,
            Money.Of(command.Request.ContractValue, currency),
            command.Request.ServiceFeePercent,
            paymentType.Value);
        if (!contract.IsSuccess || contract.Data is null)
            return ServiceResult<Guid>.Failure(contract.Message);
        var audit = AuditLog.Record(actor.Id, "ExchangeContractProposed", "ExchangeContract", contract.Data.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult<Guid>.Error(audit.Message);
        var notification = Notification.Create(
            partyB.Id,
            "Đề xuất hợp đồng trao đổi",
            $"Owner dự án {project.Title} đã đề xuất hợp đồng. Hãy xem lại giá trị, loại thanh toán và phí dịch vụ.",
            NotificationType.System);
        if (!notification.IsSuccess || notification.Data is null)
            return ServiceResult<Guid>.Error(notification.Message);
        _db.ExchangeContracts.Add(contract.Data);
        _db.AuditLogs.Add(audit.Data);
        _db.Notifications.Add(notification.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(contract.Data.Id, "Đã tạo đề xuất hợp đồng trao đổi.");
    }
}
