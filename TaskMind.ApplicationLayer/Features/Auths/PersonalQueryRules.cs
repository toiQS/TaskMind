using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

internal static class PersonalQueryRules
{
    public static bool TryGetPaging(int page, int pageSize, out int skip, out string error)
    {
        skip = 0;
        error = string.Empty;
        if (page < 1 || pageSize is < 1 or > 100)
        {
            error = "Page phải từ 1 trở lên và PageSize phải từ 1 đến 100.";
            return false;
        }

        var offset = ((long)page - 1) * pageSize;
        if (offset > int.MaxValue)
        {
            error = "Page vượt quá giới hạn hỗ trợ.";
            return false;
        }

        skip = (int)offset;
        return true;
    }
}
