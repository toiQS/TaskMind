using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Admin;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record CreateAdminCategoryCommand(AdminCategoryRequest Request)
    : IRequest<ServiceResult<AdminCategoryResult>>;

public sealed class CreateAdminCategoryHandler
    : IRequestHandler<CreateAdminCategoryCommand, ServiceResult<AdminCategoryResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateAdminCategoryHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminCategoryResult>> Handle(
        CreateAdminCategoryCommand command, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<AdminCategoryResult>.Unauthorized();
        if (!await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<AdminCategoryResult>.Forbidden();
        if (await _db.AdminCategories.AnyAsync(item => item.Name == command.Request.Name.Trim(), cancellationToken))
            return ServiceResult<AdminCategoryResult>.Failure("Danh mục đã tồn tại.");
        var created = AdminCategory.Create(command.Request.Name, command.Request.Description);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<AdminCategoryResult>.Failure(created.Message);
        _db.AdminCategories.Add(created.Data);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<AdminCategoryResult>.Success(new AdminCategoryResult(
            created.Data.Id, created.Data.Name, created.Data.Description, created.Data.Status.ToString()),
            "Đã tạo danh mục.");
    }
}
