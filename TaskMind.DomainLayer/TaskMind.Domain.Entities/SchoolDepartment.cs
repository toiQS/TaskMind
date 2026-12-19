using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(SchoolId), nameof(Name), IsUnique = true)]
public sealed class SchoolDepartment : AggregateRoot
{
    public Guid SchoolId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolId))]
    public School School { get; private set; } = null!;
    public string Description { get; private set; } = string.Empty;

    private SchoolDepartment() { }

    private SchoolDepartment(Guid schoolId, string name, string description)
    {
        SchoolId = schoolId;
        SetName(name);
        Description = description.Trim();
    }

    public static Result<SchoolDepartment> Create(Guid schoolId, string name, string? description)
    {
        if (schoolId == Guid.Empty)
            return Result<SchoolDepartment>.Failure("SchoolId không hợp lệ.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return Result<SchoolDepartment>.Failure("Tên khoa/bộ môn không hợp lệ.");
        if (description?.Length > 2000)
            return Result<SchoolDepartment>.Failure("Mô tả khoa/bộ môn không được vượt quá 2000 ký tự.");
        return Result<SchoolDepartment>.Success(new SchoolDepartment(schoolId, name.Trim(), description ?? string.Empty));
    }

    public Result Update(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return Result.Failure("Tên khoa/bộ môn không hợp lệ.");
        if (description?.Length > 2000)
            return Result.Failure("Mô tả khoa/bộ môn không được vượt quá 2000 ký tự.");
        SetName(name.Trim());
        Description = description?.Trim() ?? string.Empty;
        return Result.Success();
    }
}
