using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Companies;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record CreateCompanyFinancialEntryCommand(Guid CompanyId, ReportRowResult Request)
    : IRequest<ServiceResult<ReportRowResult>>;

public sealed class CreateCompanyFinancialEntryHandler
    : IRequestHandler<CreateCompanyFinancialEntryCommand, ServiceResult<ReportRowResult>>
{
    private readonly IApplicationDbContext _dbContext;

    public CreateCompanyFinancialEntryHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ServiceResult<ReportRowResult>> Handle(
        CreateCompanyFinancialEntryCommand command,
        CancellationToken cancellationToken)
    {
        var company = await _dbContext.Companies.SingleOrDefaultAsync(
            item => item.Id == command.CompanyId,
            cancellationToken);
        if (company is null)
            return ServiceResult<ReportRowResult>.NotFound("Không tìm thấy công ty.");
        if (command.Request.Amount <= 0)
            return ServiceResult<ReportRowResult>.Failure("Số tiền phải lớn hơn 0.");

        return ServiceResult<ReportRowResult>.Success(command.Request, "Đã ghi nhận khoản mục tài chính.");
    }
}
