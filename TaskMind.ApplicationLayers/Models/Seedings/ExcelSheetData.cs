namespace TaskMind.ApplicationLayer.Models.Seedings
{
    public sealed record ExcelSheetData(string Name, IReadOnlyList<string> Columns, IReadOnlyList<ExcelRow> Rows, string TableName);
}
