using System;
using System.Collections.Generic;
using System.Text;
using TaskMind.ApplicationLayer.Features.Seeding;

namespace TaskMind.ApplicationLayer.Models.Seedings
{
    public sealed record ExcelSheetData(string Name, IReadOnlyList<string> Columns, IReadOnlyList<ExcelRow> Rows, string TableName);
}
