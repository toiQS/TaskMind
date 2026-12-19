using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Companies;

namespace TaskMind.ApplicationLayer.Features.Organizations;

public sealed record GenerateCompanyReportCommand(Guid CompanyId, ReportRequest Request)
    : IRequest<ServiceResult<ReportResult>>;

public sealed class GenerateCompanyReportHandler
    : IRequestHandler<GenerateCompanyReportCommand, ServiceResult<ReportResult>>
{
    private readonly IMediator _mediator;

    public GenerateCompanyReportHandler(IMediator mediator)
    {
        _mediator = mediator;
    }

    public Task<ServiceResult<ReportResult>> Handle(
        GenerateCompanyReportCommand command,
        CancellationToken cancellationToken) =>
        _mediator.Send(new GetCompanyFinancialReportQuery(
            command.CompanyId,
            command.Request.From,
            command.Request.To,
            command.Request.Category), cancellationToken);
}
