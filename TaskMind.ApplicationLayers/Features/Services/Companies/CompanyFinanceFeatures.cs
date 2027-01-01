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

public sealed record GetCompanyFinancialReportQuery(
    Guid CompanyId,
    DateOnly From,
    DateOnly To,
    string? Category) : IRequest<ServiceResult<ReportResult>>;

public sealed record GenerateCompanyReportCommand(
    Guid CompanyId,
    ReportRequest Request) : IRequest<ServiceResult<ReportResult>>;

public sealed record CreateCompanyFinancialEntryCommand(
    Guid CompanyId,
    CreateCompanyFinancialEntryRequest Request) : IRequest<ServiceResult<ReportRowResult>>;

public sealed class CompanyFinanceHandlers(
    IApplicationDbContext db,
    ICurrentSessionProvider session) :
    IRequestHandler<GetCompanyFinancialReportQuery, ServiceResult<ReportResult>>,
    IRequestHandler<GenerateCompanyReportCommand, ServiceResult<ReportResult>>,
    IRequestHandler<CreateCompanyFinancialEntryCommand, ServiceResult<ReportRowResult>>
{
    public Task<ServiceResult<ReportResult>> Handle(
        GetCompanyFinancialReportQuery query,
        CancellationToken ct) =>
        GetReportAsync(query.CompanyId, query.From, query.To, query.Category, ct);

    public Task<ServiceResult<ReportResult>> Handle(
        GenerateCompanyReportCommand command,
        CancellationToken ct) =>
        GetReportAsync(command.CompanyId, command.Request.From, command.Request.To,
            command.Request.Category, ct);

    public async Task<ServiceResult<ReportRowResult>> Handle(
        CreateCompanyFinancialEntryCommand command,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ReportRowResult>.Unauthorized();

        var company = await LoadAuthorizedCompanyAsync(command.CompanyId, userId, ct);
        if (company is null)
            return await db.Companies.AnyAsync(c => c.Id == command.CompanyId, ct)
                ? ServiceResult<ReportRowResult>.Forbidden("Bạn không có quyền quản lý tài chính công ty.")
                : ServiceResult<ReportRowResult>.NotFound("Không tìm thấy công ty.");

        var request = command.Request;
        var created = CompanyFinancialEntry.Create(
            command.CompanyId, userId, request.Label, request.Category,
            request.Amount, request.Date, request.Type);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ReportRowResult>.Failure(created.Message);

        db.CompanyFinancialEntries.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<ReportRowResult>.Success(ToRow(created.Data), "Đã ghi nhận khoản mục tài chính.");
    }

    private async Task<ServiceResult<ReportResult>> GetReportAsync(
        Guid companyId,
        DateOnly from,
        DateOnly to,
        string? category,
        CancellationToken ct)
    {
        if (from > to)
            return ServiceResult<ReportResult>.Failure("Ngày bắt đầu không được sau ngày kết thúc.");
        if (session.GetUserId() is not { } userId)
            return ServiceResult<ReportResult>.Unauthorized();

        var company = await LoadAuthorizedCompanyAsync(companyId, userId, ct);
        if (company is null)
            return await db.Companies.AnyAsync(c => c.Id == companyId, ct)
                ? ServiceResult<ReportResult>.Forbidden("Bạn không có quyền xem tài chính công ty.")
                : ServiceResult<ReportResult>.NotFound("Không tìm thấy công ty.");

        var source = db.CompanyFinancialEntries.AsNoTracking()
            .Where(entry => entry.CompanyId == companyId && entry.Date >= from && entry.Date <= to);
        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim();
            source = source.Where(entry => entry.Category == normalizedCategory);
        }

        var entries = await source.OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.CreateAt)
            .ToListAsync(ct);
        var rows = entries.Select(ToRow).ToArray();
        var total = entries.Sum(entry => entry.Type == CompanyFinancialEntryType.Income
            ? entry.Amount
            : -entry.Amount);
        return ServiceResult<ReportResult>.Success(new ReportResult(
            $"{company.CompanyName} financial report", from, to, total, rows));
    }

    private async Task<Company?> LoadAuthorizedCompanyAsync(Guid companyId, Guid userId, CancellationToken ct)
    {
        var company = await db.Companies
            .Include(c => c.Members)
            .Include(c => c.Departments).ThenInclude(d => d.Members)
            .SingleOrDefaultAsync(c => c.Id == companyId, ct);
        return company is not null && company.CanManageFinancials(userId) ? company : null;
    }

    private static ReportRowResult ToRow(CompanyFinancialEntry entry) =>
        new(entry.Label, entry.Category,
            entry.Type == CompanyFinancialEntryType.Income ? entry.Amount : -entry.Amount,
            entry.Date, entry.Type);
}
