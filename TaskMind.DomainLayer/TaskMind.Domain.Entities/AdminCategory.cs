using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(Name), IsUnique = true)]
public sealed class AdminCategory : AggregateRoot
{
    public string Description { get; private set; } = string.Empty;

    private AdminCategory() { }

    public static Result<AdminCategory> Create(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return Result<AdminCategory>.Failure("Tên danh mục không hợp lệ.");
        if (description?.Length > 2000)
            return Result<AdminCategory>.Failure("Mô tả danh mục không được vượt quá 2000 ký tự.");
        var category = new AdminCategory { Description = description?.Trim() ?? string.Empty };
        category.SetName(name.Trim());
        return Result<AdminCategory>.Success(category);
    }

    public Result Update(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return Result.Failure("Tên danh mục không hợp lệ.");
        if (description?.Length > 2000)
            return Result.Failure("Mô tả danh mục không được vượt quá 2000 ký tự.");
        SetName(name.Trim());
        Description = description?.Trim() ?? string.Empty;
        return Result.Success();
    }
}
