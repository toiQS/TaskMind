using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Handles the workflow to list the signed-in user's certificates.</summary>
public sealed class ListMyCertificatesHandler :
    IRequestHandler<ListMyCertificatesQuery, ServiceResult<PersonalCertificatesDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListMyCertificatesHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to list the signed-in user's certificates.</summary>
    public async Task<ServiceResult<PersonalCertificatesDto>> Handle(
        ListMyCertificatesQuery query,
        CancellationToken cancellationToken)
    {
        if (!PersonalQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PersonalCertificatesDto>.Failure(error);

        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<PersonalCertificatesDto>.Forbidden(accountResult.Message);

        var certificates = _dbContext.Certificates.AsNoTracking()
            .Where(item => item.UserId == accountResult.Data.UserId);
        var totalCount = await certificates.CountAsync(cancellationToken);
        var items = await certificates
            .OrderByDescending(item => item.IssuedAtUtc)
            .ThenBy(item => item.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(item => new PersonalCertificateDto
            {
                Id = item.Id,
                SubmissionId = item.SubmissionId,
                VerificationCode = item.VerificationCode,
                IssuedAtUtc = item.IssuedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<PersonalCertificatesDto>.Success(new PersonalCertificatesDto
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        });
    }
}
