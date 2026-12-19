using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Education;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Education;

public sealed record CreateScheduleEntryCommand(ScheduleEntryRequest Request)
    : IRequest<ServiceResult<ScheduleEntryResult>>;

public sealed class CreateScheduleEntryHandler
    : IRequestHandler<CreateScheduleEntryCommand, ServiceResult<ScheduleEntryResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateScheduleEntryHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ScheduleEntryResult>> Handle(
        CreateScheduleEntryCommand command, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<ScheduleEntryResult>.Unauthorized();
        if (!Enum.TryParse<ScheduleEntryCategory>(command.Request.Category, true, out var category) ||
            !Enum.IsDefined(category))
            return ServiceResult<ScheduleEntryResult>.Failure("Loại lịch không hợp lệ.");
        var created = ScheduleEntry.Create(accountId.Value, command.Request.Title,
            command.Request.StartsAt, command.Request.EndsAt, command.Request.Location, category,
            relatedEntityId: command.Request.RelatedEntityId);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ScheduleEntryResult>.Failure(created.Message);
        _db.ScheduleEntries.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<ScheduleEntryResult>.Success(new ScheduleEntryResult(
            created.Data.Id, created.Data.Name, created.Data.StartsAtUtc, created.Data.EndsAtUtc,
            created.Data.Location, created.Data.Category.ToString()), "Đã tạo sự kiện lịch.");
    }
}
