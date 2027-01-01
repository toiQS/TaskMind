using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.CompanyGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Companies;

public sealed record ListCompanyContractsQuery(Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ContractResult>>>;
public sealed record CreateCompanyContractCommand(Guid CompanyId, ContractRequest Request)
    : IRequest<ServiceResult<ContractResult>>;
public sealed record DecideCompanyContractCommand(Guid CompanyId, Guid ContractId, string Decision, string? Note = null)
    : IRequest<ServiceResult<ContractResult>>;
public sealed record ListCompanyAppointmentsQuery(Guid CompanyId, DateOnly? From, DateOnly? To)
    : IRequest<ServiceResult<PageResult<ScheduleEntryResult>>>;
public sealed record CreateCompanyAppointmentCommand(Guid CompanyId, ScheduleEntryRequest Request)
    : IRequest<ServiceResult<ScheduleEntryResult>>;
public sealed record UpdateCompanyAppointmentStatusCommand(
    Guid CompanyId, Guid AppointmentId, CompanyAppointmentStatusRequest Request)
    : IRequest<ServiceResult<ScheduleEntryResult>>;

public sealed class CompanyContractAppointmentHandlers(
    IApplicationDbContext db,
    ICurrentSessionProvider session) :
    IRequestHandler<ListCompanyContractsQuery, ServiceResult<PageResult<ContractResult>>>,
    IRequestHandler<CreateCompanyContractCommand, ServiceResult<ContractResult>>,
    IRequestHandler<DecideCompanyContractCommand, ServiceResult<ContractResult>>,
    IRequestHandler<ListCompanyAppointmentsQuery, ServiceResult<PageResult<ScheduleEntryResult>>>,
    IRequestHandler<CreateCompanyAppointmentCommand, ServiceResult<ScheduleEntryResult>>,
    IRequestHandler<UpdateCompanyAppointmentStatusCommand, ServiceResult<ScheduleEntryResult>>
{
    public async Task<ServiceResult<PageResult<ContractResult>>> Handle(
        ListCompanyContractsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ContractResult>>.Unauthorized();
        var company = await LoadCompany(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<ContractResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageContracts(userId))
            return ServiceResult<PageResult<ContractResult>>.Forbidden("Chỉ chủ sở hữu công ty được xem hợp đồng.");

        var source = db.CompanyServiceAgreements.AsNoTracking()
            .Where(item => item.ProposingCompanyId == query.CompanyId ||
                           item.PartnerCompanyId == query.CompanyId);
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<CompanyAgreementStatus>(query.Status, true, out var status) ||
                !Enum.IsDefined(status))
                return ServiceResult<PageResult<ContractResult>>.Failure("Trạng thái hợp đồng không hợp lệ.");
            source = source.Where(item => item.Progress == status);
        }

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var rows = await source.OrderByDescending(item => item.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<ContractResult>>.Success(new(
            rows.Select(ToContractResult).ToArray(), page, size, total));
    }

    public async Task<ServiceResult<ContractResult>> Handle(
        CreateCompanyContractCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ContractResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageContracts(userId))
            return ServiceResult<ContractResult>.Forbidden("Chỉ chủ sở hữu công ty được đề xuất hợp đồng.");
        var partner = await db.Companies.SingleOrDefaultAsync(
            item => item.Id == command.Request.PartnerCompanyId && item.Status == EntityStatus.Active, ct);
        if (partner is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy công ty đối tác đang hoạt động.");

        var proposed = CompanyServiceAgreement.Propose(
            company.Id, partner.Id, userId, command.Request.Title, command.Request.Terms,
            command.Request.Amount, command.Request.StartsOn, command.Request.EndsOn);
        if (!proposed.IsSuccess || proposed.Data is null)
            return proposed.IsConflict
                ? ServiceResult<ContractResult>.Conflict(proposed.Message)
                : ServiceResult<ContractResult>.Failure(proposed.Message);

        db.CompanyServiceAgreements.Add(proposed.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ContractResult>.Success(ToContractResult(proposed.Data), "Đã gửi đề xuất hợp đồng.");
    }

    public async Task<ServiceResult<ContractResult>> Handle(
        DecideCompanyContractCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ContractResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageContracts(userId))
            return ServiceResult<ContractResult>.Forbidden("Chỉ chủ sở hữu công ty được xử lý hợp đồng.");
        var agreement = await db.CompanyServiceAgreements.SingleOrDefaultAsync(
            item => item.Id == command.ContractId, ct);
        if (agreement is null) return ServiceResult<ContractResult>.NotFound("Không tìm thấy hợp đồng.");
        if (agreement.ProposingCompanyId != company.Id && agreement.PartnerCompanyId != company.Id)
            return ServiceResult<ContractResult>.Forbidden("Hợp đồng không thuộc công ty này.");

        var result = agreement.Decide(company.Id, command.Decision, command.Note);
        if (!result.IsSuccess)
            return result.IsConflict
                ? ServiceResult<ContractResult>.Conflict(result.Message)
                : ServiceResult<ContractResult>.Failure(result.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ContractResult>.Success(ToContractResult(agreement), result.Message);
    }

    public async Task<ServiceResult<PageResult<ScheduleEntryResult>>> Handle(
        ListCompanyAppointmentsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<ScheduleEntryResult>>.Unauthorized();
        var company = await LoadCompany(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<ScheduleEntryResult>>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageAppointments(userId))
            return ServiceResult<PageResult<ScheduleEntryResult>>.Forbidden("Bạn không có quyền xem lịch công ty.");
        if (query.From is { } from && query.To is { } to && from > to)
            return ServiceResult<PageResult<ScheduleEntryResult>>.Failure("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");

        var source = db.CompanyAppointments.AsNoTracking()
            .Where(item => item.CompanyId == query.CompanyId);
        if (query.From is { } start)
            source = source.Where(item => item.StartsAtUtc >= start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (query.To is { } end)
            source = source.Where(item => item.StartsAtUtc <= end.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc));

        var total = await source.CountAsync(ct);
        var rows = await source.OrderBy(item => item.StartsAtUtc).Take(100).ToListAsync(ct);
        return ServiceResult<PageResult<ScheduleEntryResult>>.Success(new(
            rows.Select(ToScheduleResult).ToArray(), 1, 100, total));
    }

    public async Task<ServiceResult<ScheduleEntryResult>> Handle(
        CreateCompanyAppointmentCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ScheduleEntryResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageAppointments(userId))
            return ServiceResult<ScheduleEntryResult>.Forbidden("Bạn không có quyền tạo lịch công ty.");

        var created = CompanyAppointment.Create(
            company.Id, userId, command.Request.Title, command.Request.StartsAt,
            command.Request.EndsAt, command.Request.Location, command.Request.Category,
            command.Request.RelatedEntityId, DateTimeOffset.UtcNow);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ScheduleEntryResult>.Failure(created.Message);

        db.CompanyAppointments.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ScheduleEntryResult>.Success(ToScheduleResult(created.Data), "Đã tạo lịch công ty.");
    }

    public async Task<ServiceResult<ScheduleEntryResult>> Handle(
        UpdateCompanyAppointmentStatusCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ScheduleEntryResult>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserManageAppointments(userId))
            return ServiceResult<ScheduleEntryResult>.Forbidden("Bạn không có quyền cập nhật lịch công ty.");
        var appointment = await db.CompanyAppointments.SingleOrDefaultAsync(
            item => item.Id == command.AppointmentId && item.CompanyId == company.Id, ct);
        if (appointment is null) return ServiceResult<ScheduleEntryResult>.NotFound("Không tìm thấy lịch hẹn.");

        var updated = appointment.UpdateStatus(command.Request.Status, DateTimeOffset.UtcNow);
        if (!updated.IsSuccess)
            return updated.IsConflict
                ? ServiceResult<ScheduleEntryResult>.Conflict(updated.Message)
                : ServiceResult<ScheduleEntryResult>.Failure(updated.Message);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ScheduleEntryResult>.Success(ToScheduleResult(appointment), updated.Message);
    }

    private Task<Company?> LoadCompany(Guid id, CancellationToken ct) =>
        db.Companies.Include(item => item.Members)
            .Include(item => item.Departments).ThenInclude(department => department.Members)
            .SingleOrDefaultAsync(item => item.Id == id, ct);

    private static ContractResult ToContractResult(CompanyServiceAgreement agreement) => new(
        agreement.Id,
        agreement.Title,
        agreement.Progress.ToString(),
        agreement.StartsAtUtc is { } starts ? DateOnly.FromDateTime(starts) : null,
        agreement.EndsAtUtc is { } ends ? DateOnly.FromDateTime(ends) : null,
        agreement.Amount);

    private static ScheduleEntryResult ToScheduleResult(CompanyAppointment appointment) => new(
        appointment.Id,
        appointment.Title,
        new DateTimeOffset(DateTime.SpecifyKind(appointment.StartsAtUtc, DateTimeKind.Utc)),
        new DateTimeOffset(DateTime.SpecifyKind(appointment.EndsAtUtc, DateTimeKind.Utc)),
        appointment.Location,
        appointment.Category,
        appointment.Progress.ToString());
}
