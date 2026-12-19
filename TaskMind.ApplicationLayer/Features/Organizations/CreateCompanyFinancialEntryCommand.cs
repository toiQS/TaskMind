using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Companies;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateCompanyFinancialEntryCommand(Guid CompanyId, CreateCompanyFinancialEntryRequest Request)
    : IRequest<ServiceResult<ReportRowResult>>;

public sealed class CreateCompanyFinancialEntryHandler
    : IRequestHandler<CreateCompanyFinancialEntryCommand, ServiceResult<ReportRowResult>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _session;

    public CreateCompanyFinancialEntryHandler(IApplicationDbContext dbContext, ICurrentSessionProvider session)
    {
        _dbContext = dbContext;
        _session = session;
    }

    public async Task<ServiceResult<ReportRowResult>> Handle(
        CreateCompanyFinancialEntryCommand command,
        CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<ReportRowResult>.Unauthorized();
        var company = await _dbContext.Companies.SingleOrDefaultAsync(
            item => item.Id == command.CompanyId, cancellationToken);
        if (company is null)
            return ServiceResult<ReportRowResult>.NotFound("Không tìm thấy công ty.");
        if (!await _dbContext.AdminCompanies.AnyAsync(
                item => item.Id == accountId.Value && item.CompanyId == command.CompanyId, cancellationToken) &&
            !await _dbContext.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<ReportRowResult>.Forbidden();

        var created = CompanyFinancialEntry.Create(command.CompanyId, command.Request.EntryType,
            command.Request.Category, command.Request.Description, command.Request.Amount,
            command.Request.Currency, command.Request.OccurredAtUtc);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ReportRowResult>.Failure(created.Message);
        _dbContext.CompanyFinancialEntries.Add(created.Data);
        await _dbContext.SaveChangesAsync(cancellationToken);
        var date = DateOnly.FromDateTime(created.Data.OccurredAtUtc.UtcDateTime);
        return ServiceResult<ReportRowResult>.Success(new ReportRowResult(
            created.Data.Description, created.Data.Category, created.Data.Amount.Amount, date),
            "Đã ghi nhận khoản mục tài chính.");
    }
}
