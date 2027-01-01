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

public sealed partial class CompanyTrainingProgramHandlers
{
    public async Task<ServiceResult<PageResult<CompanyTrainingProgramResponse>>> Handle(
        ListCompanyTrainingProgramsQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Unauthorized();
        var company = await LoadCompanyAsync(query.CompanyId, ct);
        if (company is null)
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.NotFound("Không tìm thấy công ty.");
        if (!company.IsActiveMember(userId))
            return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Forbidden();

        CompanyTrainingProgramStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<CompanyTrainingProgramStatus>(query.Status, true, out var parsed) ||
                !Enum.IsDefined(parsed))
                return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Failure("Trạng thái chương trình không hợp lệ.");
            status = parsed;
        }

        var source = db.CompanyTrainingPrograms.AsNoTracking()
            .Where(program => program.CompanyId == query.CompanyId);
        if (status is { } selectedStatus)
            source = source.Where(program => program.Progress == selectedStatus);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var programs = await source.Include(program => program.Tasks)
            .OrderByDescending(program => program.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var results = await ToResponsesAsync(programs, ct);
        return ServiceResult<PageResult<CompanyTrainingProgramResponse>>.Success(
            new(results, page, size, total));
    }
}
