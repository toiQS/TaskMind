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

    public GetCompanyFinancialReportHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<ReportResult>> Handle(
        GetCompanyFinancialReportQuery query,
        CancellationToken cancellationToken)
    {
        if (query.From > query.To)
            return ServiceResult<ReportResult>.Failure("Khoảng thời gian báo cáo không hợp lệ.");

        var invoices = await _dbContext.Invoices.AsNoTracking()
            .Where(invoice => invoice.SourceType == InvoiceSourceType.CompanySubscription &&
                              invoice.SourceRefId == query.CompanyId)
            .ToArrayAsync(cancellationToken);

        var rows = invoices
            .Where(invoice => !invoice.PaidAtUtc.HasValue ||
                              DateOnly.FromDateTime(invoice.PaidAtUtc.Value) >= query.From &&
                              DateOnly.FromDateTime(invoice.PaidAtUtc.Value) <= query.To)
            .Select(invoice => new ReportRowResult(
                invoice.SourceType.ToString(),
                invoice.InvoiceStatus.ToString(),
                invoice.Amount.Amount,
                invoice.PaidAtUtc.HasValue
                    ? DateOnly.FromDateTime(invoice.PaidAtUtc.Value)
                    : DateOnly.FromDateTime(DateTime.UtcNow)))
            .ToArray();

        return ServiceResult<ReportResult>.Success(new ReportResult(
            "Báo cáo tài chính công ty",
            query.From,
            query.To,
            rows.Sum(row => row.Amount),
            rows));
    }
}
