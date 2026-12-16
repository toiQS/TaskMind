using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Billing;

/// <summary>Handles exchange contract action workflows.</summary>
public sealed class ExchangeContractActionHandler
    : IRequestHandler<ExchangeContractActionCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ExchangeContractActionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to apply an action to an exchange contract.</summary>
    public async Task<ServiceResult> Handle(ExchangeContractActionCommand command, CancellationToken ct)
    {
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var contract = await _db.ExchangeContracts.SingleOrDefaultAsync(
            item => item.Id == command.ContractId, ct);
        if (contract is null) return ServiceResult.NotFound("Không tìm thấy hợp đồng.");
        if (actor.Id != contract.PartyAAccountId && actor.Id != contract.PartyBAccountId)
            return ServiceResult.Forbidden("Chỉ các bên của hợp đồng mới được thực hiện thao tác này.");
        if (command.Action == ExchangeContractAction.Activate && actor.Id != contract.PartyBAccountId)
            return ServiceResult.Forbidden("Chỉ bên B mới có thể chấp nhận đề xuất hợp đồng.");
        if (command.Action == ExchangeContractAction.Complete && actor.Id != contract.PartyBAccountId)
            return ServiceResult.Forbidden("Chỉ bên B mới có thể xác nhận hoàn tất hợp đồng.");
        if (command.Action is ExchangeContractAction.Dispute or ExchangeContractAction.Cancel &&
            string.IsNullOrWhiteSpace(command.Reason))
            return ServiceResult.Failure("Cần cung cấp lý do.");

        var result = command.Action switch
        {
            ExchangeContractAction.Activate => contract.Activate(actor.Id),
            ExchangeContractAction.Complete => contract.Complete(actor.Id),
            ExchangeContractAction.Dispute => contract.Dispute(),
            ExchangeContractAction.Cancel => contract.Cancel(),
            _ => TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result.Failure(
                "Thao tác hợp đồng không hợp lệ.")
        };
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        var actionName = command.Action switch
        {
            ExchangeContractAction.Activate => "ExchangeContractActivated",
            ExchangeContractAction.Complete => "ExchangeContractCompleted",
            ExchangeContractAction.Dispute => "ExchangeContractDisputed",
            _ => "ExchangeContractCancelled"
        };
        var audit = AuditLog.Record(actor.Id, actionName, "ExchangeContract", contract.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);

        var projectTitle = await _db.Projects.AsNoTracking()
            .Where(item => item.Id == contract.ProjectId)
            .Select(item => item.Title)
            .SingleOrDefaultAsync(ct) ?? "dự án";
        var otherPartyId = actor.Id == contract.PartyAAccountId
            ? contract.PartyBAccountId
            : contract.PartyAAccountId;
        var notificationType = command.Action is ExchangeContractAction.Dispute or ExchangeContractAction.Cancel
            ? NotificationType.Warning
            : NotificationType.System;
        var notification = Notification.Create(
            otherPartyId,
            actionName,
            $"Hợp đồng của dự án {projectTitle} đã chuyển sang trạng thái {contract.ContractStatus}." +
            (string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : $" Lý do: {command.Reason.Trim()}"),
            notificationType);
        if (!notification.IsSuccess || notification.Data is null)
            return ServiceResult.Error(notification.Message);
        _db.Notifications.Add(notification.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success($"Đã cập nhật trạng thái hợp đồng thành {contract.ContractStatus}.");
    }
}
