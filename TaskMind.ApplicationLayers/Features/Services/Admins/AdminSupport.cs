using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

internal static class AdminSupport
{
    private const string Denied = "Chỉ quản trị viên đang hoạt động được thực hiện.";

    private static async Task<Admin?> CurrentAdmin(IApplicationDbContext db, ICurrentSessionProvider session,
        CancellationToken ct)
    {
        var id = session.GetUserId();
        return await db.Admins.SingleOrDefaultAsync(a => a.Id == id && a.Status == EntityStatus.Active, ct);
    }

    /// <summary>Thao tác ghi: kiểm tra admin, chạy, thành công thì lưu.</summary>
    public static async Task<ServiceResult> Write(this IApplicationDbContext db, ICurrentSessionProvider session,
        Func<Admin, Task<ServiceResult>> action, CancellationToken ct)
    {
        if (await CurrentAdmin(db, session, ct) is not { } admin) return ServiceResult.Forbidden(Denied);
        var result = await action(admin);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public static async Task<ServiceResult<T>> WriteData<T>(this IApplicationDbContext db,
        ICurrentSessionProvider session, Func<Admin, Task<ServiceResult<T>>> action, CancellationToken ct)
    {
        if (await CurrentAdmin(db, session, ct) is not { } admin) return ServiceResult<T>.Forbidden(Denied);
        var result = await action(admin);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public static async Task<ServiceResult<T>> Read<T>(this IApplicationDbContext db,
        ICurrentSessionProvider session, Func<Task<ServiceResult<T>>> query, CancellationToken ct) =>
        await CurrentAdmin(db, session, ct) is null ? ServiceResult<T>.Forbidden(Denied) : await query();

    /// <summary>query phải được sắp xếp trước.</summary>
    public static async Task<ServiceResult<PageResult<TOut>>> ToPage<T, TOut>(this IQueryable<T> query,
        int page, int pageSize, Func<T, TOut> map, CancellationToken ct)
    {
        var (p, s) = Paging.Normalize(page, pageSize);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((p - 1) * s).Take(s).ToListAsync(ct);
        return ServiceResult<PageResult<TOut>>.Success(new(items.Select(map).ToArray(), p, s, total));
    }

    /// <summary>Giữ nguyên mã lỗi khi đổi kiểu kết quả.</summary>
    public static ServiceResult<T> Fail<T>(ResultStatus status, string message) => status switch
    {
        ResultStatus.NotFound => ServiceResult<T>.NotFound(message),
        ResultStatus.Forbidden => ServiceResult<T>.Forbidden(message),
        ResultStatus.Conflict => ServiceResult<T>.Conflict(message),
        ResultStatus.Error => ServiceResult<T>.Error(message),
        _ => ServiceResult<T>.Failure(message)
    };

    public static ServiceResult Missing() => ServiceResult.NotFound("Không tìm thấy dữ liệu.");

    public static DateTimeOffset Utc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
