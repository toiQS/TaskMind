using System;
using System.Collections.Generic;
using System.Text;

namespace TaskMind.ApplicationLayer.Models.Seedings
{
    public sealed record ExcelRow(int RowNumber, object?[] Values);

}
