using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Companies;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record GetCompanyFinancialReportQuery(Guid CompanyId, DateOnly From, DateOnly To, string? Category)
    : IRequest<ServiceResult<ReportResult>>;

public sealed class GetCompanyFinancialReportHandler
    : IRequestHandler<GetCompanyFinancialReportQuery, ServiceResult<ReportResult>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _session;

    public GetCompanyFinancialReportHandler(IApplicationDbContext dbContext, ICurrentSessionProvider session)
    {
        _dbContext = dbContext;
        _session = session;
    }

    public async Task<ServiceResult<ReportResult>> Handle(
        GetCompanyFinancialReportQuery query,
        CancellationToken cancellationToken)
    {
        if (query.From > query.To)
            return ServiceResult<ReportResult>.Failure("Khoảng thời gian báo cáo không hợp lệ.");
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<ReportResult>.Unauthorized();
        if (!await _dbContext.Companies.AnyAsync(item => item.Id == query.CompanyId, cancellationToken))
            return ServiceResult<ReportResult>.NotFound("Không tìm thấy công ty.");
        if (!await _dbContext.AdminCompanies.AnyAsync(
                item => item.Id == accountId.Value && item.CompanyId == query.CompanyId, cancellationToken) &&
            !await _dbContext.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<ReportResult>.Forbidden();

        var invoices = await _dbContext.Invoices.AsNoTracking()
            .Where(invoice => invoice.SourceType == InvoiceSourceType.CompanySubscription &&
                              invoice.SourceRefId == query.CompanyId)
            .ToArrayAsync(cancellationToken);

        var invoiceRows = invoices
            .Where(invoice => !invoice.PaidAtUtc.HasValue ||
                              DateOnly.FromDateTime(invoice.PaidAtUtc.Value) >= query.From &&
                              DateOnly.FromDateTime(invoice.PaidAtUtc.Value) <= query.To)
            .Select(invoice => new ReportRowResult(
                invoice.SourceType.ToString(),
                invoice.InvoiceStatus.ToString(),
                invoice.Amount.Amount,
                invoice.PaidAtUtc.HasValue
                    ? DateOnly.FromDateTime(invoice.PaidAtUtc.Value)
                    : DateOnly.FromDateTime(DateTime.UtcNow)));
        var entryRows = await _dbContext.CompanyFinancialEntries.AsNoTracking()
            .Where(entry => entry.CompanyId == query.CompanyId &&
                entry.OccurredAtUtc >= new DateTimeOffset(query.From.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) &&
                entry.OccurredAtUtc < new DateTimeOffset(query.To.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero) &&
                (string.IsNullOrWhiteSpace(query.Category) || entry.Category == query.Category))
            .Select(entry => new ReportRowResult(entry.Description, entry.Category,
                entry.EntryType == FinancialEntryType.Expense ? -entry.Amount.Amount : entry.Amount.Amount,
                DateOnly.FromDateTime(entry.OccurredAtUtc.UtcDateTime)))
            .ToArrayAsync(cancellationToken);
        var rows = invoiceRows.Concat(entryRows).ToArray();

        return ServiceResult<ReportResult>.Success(new ReportResult(
            "Báo cáo tài chính công ty",
            query.From,
            query.To,
            rows.Sum(row => row.Amount),
            rows));
    }
}
