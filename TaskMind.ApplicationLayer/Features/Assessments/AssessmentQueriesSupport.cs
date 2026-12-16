namespace TaskMind.ApplicationLayer.Features.Assessments;

internal static class AssessmentQueryRules
{
    /// <summary>Validates assessment paging values and computes the result offset.</summary>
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
