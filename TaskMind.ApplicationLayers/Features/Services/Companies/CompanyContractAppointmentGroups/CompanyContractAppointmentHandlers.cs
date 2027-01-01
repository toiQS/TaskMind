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

public sealed partial class CompanyContractAppointmentHandlers(
    IApplicationDbContext db,
    ICurrentSessionProvider session) :
    IRequestHandler<ListCompanyContractsQuery, ServiceResult<PageResult<ContractResult>>>,
    IRequestHandler<CreateCompanyContractCommand, ServiceResult<ContractResult>>,
    IRequestHandler<DecideCompanyContractCommand, ServiceResult<ContractResult>>,
    IRequestHandler<ListCompanyAppointmentsQuery, ServiceResult<PageResult<ScheduleEntryResult>>>,
    IRequestHandler<CreateCompanyAppointmentCommand, ServiceResult<ScheduleEntryResult>>,
    IRequestHandler<UpdateCompanyAppointmentStatusCommand, ServiceResult<ScheduleEntryResult>>
{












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
