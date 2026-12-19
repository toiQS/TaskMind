using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Admin;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed record UpdateAdminCategoryCommand(Guid CategoryId, AdminCategoryRequest Request)
    : IRequest<ServiceResult<AdminCategoryResult>>;

public sealed class UpdateAdminCategoryHandler
    : IRequestHandler<UpdateAdminCategoryCommand, ServiceResult<AdminCategoryResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public UpdateAdminCategoryHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<AdminCategoryResult>> Handle(
        UpdateAdminCategoryCommand command, CancellationToken cancellationToken)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue || accountId.Value == Guid.Empty)
            return ServiceResult<AdminCategoryResult>.Unauthorized();
        if (!await _db.Admins.AnyAsync(item => item.Id == accountId.Value, cancellationToken))
            return ServiceResult<AdminCategoryResult>.Forbidden();
        var category = await _db.AdminCategories.SingleOrDefaultAsync(
            item => item.Id == command.CategoryId, cancellationToken);
        if (category is null)
            return ServiceResult<AdminCategoryResult>.NotFound("Không tìm thấy danh mục.");
        if (await _db.AdminCategories.AnyAsync(item => item.Id != category.Id &&
                item.Name == command.Request.Name.Trim(), cancellationToken))
            return ServiceResult<AdminCategoryResult>.Failure("Danh mục đã tồn tại.");
        var updated = category.Update(command.Request.Name, command.Request.Description);
        if (!updated.IsSuccess)
            return ServiceResult<AdminCategoryResult>.Failure(updated.Message);
        await _db.SaveChangesAsync(cancellationToken);
        return ServiceResult<AdminCategoryResult>.Success(new AdminCategoryResult(
            category.Id, category.Name, category.Description, category.Status.ToString()), "Đã cập nhật danh mục.");
    }
}
