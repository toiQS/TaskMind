using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Dtos;

#region Excel
public sealed record ExcelRow(int RowNumber, object?[] Values);

public sealed record ExcelSheetData(string Name, IReadOnlyList<string> Columns, IReadOnlyList<ExcelRow> Rows, string TableName);
#endregion

#region Type
public sealed record TypeInfo(string Name, string FullName, string Namespace, string? Base, bool IsClass, bool IsAbstract, List<string> Properties);
#endregion
