using ClosedXML.Excel;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Seeding
{
    public class WorkingExcelFileCommand(string pathFile, bool? isSeeding, bool? isDeleteAllBeforeSeeding) : IRequest<ServiceResult>
    {
        public string PathFile { get; set; } = pathFile;
        public bool? IsSeeding { get; set; } = isSeeding;
        public bool? IsDeleteAllBeforeSeeding { get; set; } =
            isDeleteAllBeforeSeeding;
    }

    public class WorkingExcelFileHandler : IRequestHandler<WorkingExcelFileCommand, ServiceResult>
    {
        private static readonly Regex TypeRegex = new(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|abstract|sealed|static|partial|readonly|unsafe)\s+)*" +
            @"(?:class|record(?:\s+class|\s+struct)?|struct|enum|interface)\s+([A-Za-z_]\w*)",
            RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly string[] IgnoreFolders = { "bin", "obj", ".git", ".vs" };

        private const int MaxErrors = 30;

        private readonly IApplicationDbContext _dbContext;

        public WorkingExcelFileHandler(IApplicationDbContext dbContext) => _dbContext = dbContext;

        public async Task<ServiceResult> Handle(WorkingExcelFileCommand request, CancellationToken cancellationToken)
        {
            if (!File.Exists(request.PathFile))
                return ServiceResult.Failure($"Không tìm thấy file {request.PathFile}");
            if (_dbContext is not DbContext db)
                return ServiceResult.Error("IApplicationDbContext phải được cài đặt bởi một DbContext.");

            try
            {
                using var stream = new FileStream(request.PathFile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var workbook = new XLWorkbook(stream);

                var strategy = db.Database.CreateExecutionStrategy();
                return await strategy.ExecuteAsync(() => ProcessAsync(db, workbook, request, cancellationToken));
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                return ServiceResult.Error($"Không thể xử lý file: {ex.GetBaseException().Message}");
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }

        // IsSeeding != true: chạy thử (ghi vào DB trong transaction rồi rollback) để kiểm tra cả khóa ngoại, unique.
        private static async Task<ServiceResult> ProcessAsync(
            DbContext db, XLWorkbook workbook, WorkingExcelFileCommand request, CancellationToken cancellationToken)
        {
            db.ChangeTracker.Clear();
            var errors = new List<string>();

            var sheets = MatchSheets(db, workbook, errors);
            var count = 0;
            foreach (var (table, sheet) in sheets)
            {
                cancellationToken.ThrowIfCancellationRequested();
                count += LoadSheet(db, table, sheet, errors);
            }

            if (errors.Count > 0)
                return Invalid(errors);
            if (count == 0)
                return ServiceResult.Failure("File không có dòng dữ liệu nào.");

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            if (request.IsDeleteAllBeforeSeeding == true)
                await DeleteAllAsync(db, sheets.Select(s => s.Table).ToList(), cancellationToken);

            await db.SaveChangesAsync(cancellationToken); // EF tự sắp thứ tự insert theo khóa ngoại

            if (request.IsSeeding != true)
            {
                await transaction.RollbackAsync(cancellationToken);
                return ServiceResult.Success($"Dữ liệu hợp lệ ({count} dòng). Chưa ghi vào CSDL.");
            }

            await transaction.CommitAsync(cancellationToken);
            return ServiceResult.Success($"Đã seeding {count} dòng.");
        }

        private static ServiceResult Invalid(List<string> errors)
        {
            var more = errors.Count > MaxErrors ? $"\n... và {errors.Count - MaxErrors} lỗi khác." : "";
            return ServiceResult.Failure("Dữ liệu không hợp lệ:\n" + string.Join("\n", errors.Take(MaxErrors)) + more);
        }

        #region methods read excel file

        private sealed record TableModel(string? Schema, string Name, List<IEntityType> Entities)
        {
            public StoreObjectIdentifier Store => StoreObjectIdentifier.Table(Name, Schema);
        }

        // Đặt tên sheet theo đúng cách MakeExcelFileHandler đã làm, rồi đối chiếu ngược.
        private static List<(TableModel Table, IXLWorksheet Sheet)> MatchSheets(
            DbContext db, XLWorkbook workbook, List<string> errors)
        {
            var tables = db.Model.GetEntityTypes()
                .Where(e => e.GetTableName() is not null)
                .GroupBy(e => (Schema: e.GetSchema(), Table: e.GetTableName()!))
                .OrderBy(g => g.Key.Table)
                .Select(g => new TableModel(g.Key.Schema, g.Key.Table, g.ToList()))
                .ToList();

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ExcelNaming.HiddenSheetName };
            var byName = new Dictionary<string, TableModel>(StringComparer.OrdinalIgnoreCase);
            foreach (var table in tables)
                byName[ExcelNaming.Key(ExcelNaming.MakeSheetName(ExcelNaming.Sheet(table.Name), used))] = table;

            var result = new List<(TableModel, IXLWorksheet)>();
            foreach (var sheet in workbook.Worksheets)
            {
                if (sheet.Name == ExcelNaming.HiddenSheetName) continue;

                var name = ExcelNaming.Key(sheet.Name);
                if (!byName.TryGetValue(name, out var table))
                    table = tables.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

                if (table is null)
                    errors.Add($"Sheet \"{sheet.Name}\": không có bảng tương ứng.");
                else if (result.Any(r => r.Item1 == table))
                    errors.Add($"Sheet \"{sheet.Name}\": trùng bảng {table.Name}.");
                else
                    result.Add((table, sheet));
            }
            return result;
        }

        private sealed record Field(string Column, IProperty Property, IReadOnlyList<INavigation> Path);

        // Thuộc tính của entity và của các owned type nằm chung bảng.
        private static IEnumerable<Field> Fields(IEntityType entity, TableModel table, List<INavigation> path)
        {
            foreach (var property in entity.GetProperties())
            {
                var column = property.GetColumnName(table.Store);
                if (column is null || (path.Count > 0 && property.IsShadowProperty())) continue;
                yield return new Field(column, property, path);
            }

            foreach (var navigation in entity.GetNavigations())
            {
                var target = navigation.TargetEntityType;
                if (!navigation.ForeignKey.IsOwnership || navigation.IsOnDependent || navigation.IsCollection
                    || target.GetTableName() != table.Name || target.GetSchema() != table.Schema) continue;

                foreach (var field in Fields(target, table, path.Append(navigation).ToList()))
                    yield return field;
            }
        }

        private static int LoadSheet(DbContext db, TableModel table, IXLWorksheet sheet, List<string> errors)
        {
            var rows = sheet.RowsUsed(XLCellsUsedOptions.Contents).Where(r => r.RowNumber() > 1).ToList();
            if (rows.Count == 0) return 0;

            var types = table.Entities.Where(e => !e.IsOwned() && !e.ClrType.IsAbstract).ToList();
            if (types.Count == 0)
            {
                errors.Add($"Sheet \"{sheet.Name}\": bảng này (owned type tách riêng) chưa được hỗ trợ.");
                return 0;
            }

            var fields = types.ToDictionary(t => t, t => Fields(t, table, new()).ToList());
            var allColumns = table.Entities.SelectMany(e => e.GetProperties())
                .Select(p => p.GetColumnName(table.Store))
                .OfType<string>()
                .Where(c => !ExcelNaming.IsSensitive(c))
                .Distinct()
                .ToList();

            // Tiêu đề (tiếng Việt hoặc tên kỹ thuật) -> vị trí cột
            var labels = ExcelNaming.BuildColumnLabels(table.Name, allColumns)
                .ToLookup(x => ExcelNaming.Key(x.Value), x => x.Key, StringComparer.OrdinalIgnoreCase);
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cell in sheet.Row(1).CellsUsed())
            {
                var header = ExcelNaming.CleanHeader(cell.GetString());
                if (header.Length == 0) continue;

                var column = labels[header].FirstOrDefault()
                    ?? allColumns.FirstOrDefault(c => string.Equals(c, header, StringComparison.OrdinalIgnoreCase));
                if (column is null)
                    errors.Add($"Sheet \"{sheet.Name}\": cột \"{header}\" không có trong bảng {table.Name}.");
                else if (!columns.TryAdd(column, cell.Address.ColumnNumber))
                    errors.Add($"Sheet \"{sheet.Name}\": cột \"{header}\" bị lặp.");
            }

            var count = 0;
            foreach (var row in rows)
            {
                if (errors.Count > MaxErrors) break;

                var values = columns.ToDictionary(c => c.Key, c => ReadCell(row.Cell(c.Value)), StringComparer.OrdinalIgnoreCase);
                if (values.Values.All(v => v.Length == 0)) continue;

                var where = $"Sheet \"{sheet.Name}\", dòng {row.RowNumber()}";
                try
                {
                    var type = PickType(types, table, values);
                    if (AddRow(db, type, fields[type], values, where, errors)) count++;
                }
                catch (Exception ex)
                {
                    errors.Add($"{where}: {ex.GetBaseException().Message}");
                }
            }
            return count;
        }

        private static string ReadCell(IXLCell cell)
        {
            var value = cell.HasFormula ? cell.CachedValue : cell.Value;
            return value.IsDateTime
                ? value.GetDateTime().ToString("yyyy-MM-ddTHH:mm:ss.fffffff", CultureInfo.InvariantCulture)
                : value.ToString(CultureInfo.InvariantCulture).Trim();
        }

        // Bảng kế thừa (TPH) thì chọn class con theo cột Discriminator.
        private static IEntityType PickType(List<IEntityType> types, TableModel table, Dictionary<string, string> values)
        {
            if (types.Count == 1) return types[0];

            var column = types[0].FindDiscriminatorProperty()?.GetColumnName(table.Store)
                ?? throw new InvalidOperationException("Không xác định được loại entity (không có Discriminator).");
            var value = values.GetValueOrDefault(column, "");

            return types.FirstOrDefault(t => string.Equals(t.GetDiscriminatorValue()?.ToString(), value, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"{column} không hợp lệ: \"{value}\".");
        }

        #endregion

        #region methods validate and map entity

        private static bool AddRow(
            DbContext db, IEntityType type, List<Field> fields, Dictionary<string, string> values,
            string where, List<string> errors)
        {
            var errorCount = errors.Count;
            var discriminator = type.FindDiscriminatorProperty();

            // Ô có dữ liệu nhưng thuộc về class con khác
            var own = fields.Select(f => f.Column).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var (column, text) in values)
                if (text.Length > 0 && !own.Contains(column))
                    errors.Add($"{where}, {column}: không áp dụng cho {type.ClrType.Name}.");

            var isJoinTable = type.ClrType == typeof(Dictionary<string, object>);
            var entity = isJoinTable ? new Dictionary<string, object>() : NewInstance(type.ClrType);
            var shadow = new List<(string Name, object Value)>();

            // Owned type có ít nhất một ô dữ liệu
            var filled = fields.Where(f => values.GetValueOrDefault(f.Column, "").Length > 0)
                .SelectMany(f => f.Path).ToHashSet();

            foreach (var field in fields)
            {
                var property = field.Property;
                if (property == discriminator) continue; // EF tự gán
                if (field.Path.Any(n => !filled.Contains(n) && !n.ForeignKey.IsRequiredDependent)) continue;

                var text = values.GetValueOrDefault(field.Column, "");
                object value;
                if (text.Length == 0)
                {
                    var autoGenerated = property.ValueGenerated.HasFlag(ValueGenerated.OnAdd);
                    if (property.IsNullable || autoGenerated) continue;

                    // Cột nhạy cảm không có trong file mẫu: để chuỗi rỗng (tài khoản chưa đăng nhập được)
                    if (ExcelNaming.IsSensitive(field.Column) && property.ClrType == typeof(string))
                        value = "";
                    else
                    {
                        errors.Add($"{where}, {field.Column}: bắt buộc nhập.");
                        continue;
                    }
                }
                else
                {
                    if (property.GetMaxLength() is int max && text.Length > max)
                    {
                        errors.Add($"{where}, {field.Column}: tối đa {max} ký tự.");
                        continue;
                    }
                    try { value = ConvertValue(property, text); }
                    catch (Exception ex)
                    {
                        errors.Add($"{where}, {field.Column}: \"{text}\" không hợp lệ ({ex.GetBaseException().Message})");
                        continue;
                    }
                }

                var target = entity;
                foreach (var navigation in field.Path)
                    target = GetOrCreateOwned(target, navigation);

                if (property.IsIndexerProperty())
                    ((Dictionary<string, object>)target)[property.Name] = value;
                else if (property.IsShadowProperty())
                    shadow.Add((property.Name, value));
                else
                    SetMember(target, property, value);
            }

            if (errors.Count > errorCount) return false;

            // Add ném lỗi nếu trùng khóa chính trong file
            EntityEntry entry = isJoinTable
                ? db.Set<Dictionary<string, object>>(type.Name).Add((Dictionary<string, object>)entity)
                : db.Add(entity);

            foreach (var (name, value) in shadow)
                entry.Property(name).CurrentValue = value;
            return true;
        }

        private static object NewInstance(Type type) =>
            typeof(SeedHelper).GetMethod(nameof(SeedHelper.Create))!.MakeGenericMethod(type).Invoke(null, null)!;

        private static object GetOrCreateOwned(object owner, INavigation navigation)
        {
            var current = navigation.FieldInfo is { } field
                ? field.GetValue(owner)
                : navigation.PropertyInfo!.GetValue(owner);
            if (current is not null) return current;

            var created = NewInstance(navigation.TargetEntityType.ClrType);
            SetMember(owner, navigation, created);
            return created;
        }

        // Ghi thẳng vào backing field nên dùng được cả với private setter.
        private static void SetMember(object target, IPropertyBase member, object value)
        {
            if (member.FieldInfo is { } field)
                field.SetValue(target, value);
            else
            {
                var info = member.PropertyInfo!;
                info.DeclaringType!.GetProperty(info.Name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
                    .SetValue(target, value);
            }
        }

        private static object ConvertValue(IProperty property, string text)
        {
            var type = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            var converter = property.GetValueConverter() ?? property.GetTypeMapping().Converter;

            // Value object (Email, Money...) có ValueConverter
            if (converter is not null && !IsSimple(type))
            {
                var providerType = Nullable.GetUnderlyingType(converter.ProviderClrType) ?? converter.ProviderClrType;
                return converter.ConvertFromProvider(ParseSimple(providerType, text))!;
            }
            return ParseSimple(type, text);
        }

        private static bool IsSimple(Type type) =>
            type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) ||
            type == typeof(Guid) || type == typeof(DateTime) || type == typeof(DateTimeOffset) ||
            type == typeof(DateOnly) || type == typeof(TimeOnly) || type == typeof(TimeSpan);

        private static object ParseSimple(Type type, string text)
        {
            var culture = CultureInfo.InvariantCulture;
            DateTimeOffset Date() => DateTimeOffset.Parse(text, culture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

            if (type == typeof(string)) return text;
            if (type == typeof(Guid)) return Guid.Parse(text);
            if (type == typeof(bool)) return text == "1" || (text != "0" && bool.Parse(text));
            if (type.IsEnum)
            {
                var value = Enum.Parse(type, text, true);
                var valid = type.IsDefined(typeof(FlagsAttribute), false) || Enum.IsDefined(type, value);
                return valid ? value : throw new FormatException("Giá trị không có trong enum.");
            }
            if (type == typeof(DateTimeOffset)) return Date();
            if (type == typeof(DateTime)) return Date().UtcDateTime;
            if (type == typeof(DateOnly)) return DateOnly.FromDateTime(Date().UtcDateTime);
            if (type == typeof(TimeOnly)) return TimeOnly.FromDateTime(DateTime.Parse(text, culture));
            if (type == typeof(TimeSpan)) return TimeSpan.Parse(text, culture);
            if (type == typeof(decimal)) return decimal.Parse(text, NumberStyles.Float, culture);
            return Convert.ChangeType(text, type, culture);
        }

        #endregion

        #region methods make seeding data file

        private sealed record TypeInfo(
          string Name, string FullName, string Namespace, string? Base,
          bool IsClass, bool IsAbstract, List<string> Properties);
        private const string SeedHelperSource = """
            using System;
            using System.Collections.Generic;
            using System.Globalization;
            using System.Linq;
            using System.Reflection;
            using ClosedXML.Excel;

            namespace TaskMind.InfrastructorLayer.SeedingDatas
            {
                public static class SeedHelper
                {
                    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

                    public static T Create<T>() where T : class
                    {
                        var ctor = typeof(T).GetConstructors(Members).OrderBy(c => c.GetParameters().Length).First();
                        var args = ctor.GetParameters()
                            .Select(p => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null)
                            .ToArray();
                        return (T)ctor.Invoke(args);
                    }

                    public static Dictionary<string, int> Headers(IXLWorksheet sheet) =>
                        sheet.Row(1).CellsUsed().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber);

                    public static string Get(IXLRow row, Dictionary<string, int> columns, string column)
                    {
                        if (!columns.TryGetValue(column, out var index)) return "";
                        var cell = row.Cell(index);
                        var value = cell.HasFormula ? cell.CachedValue : cell.Value;
                        return value.ToString(CultureInfo.InvariantCulture).Trim();
                    }

                    public static void Set(object target, string name, object value, string currency = "VND")
                    {
                        PropertyInfo property = null;
                        for (var type = target.GetType(); type != null && property == null; type = type.BaseType)
                            property = type.GetProperty(name, Members);
                        if (property?.SetMethod == null) return;

                        if (value is string text)
                        {
                            if (text.Length == 0) return;
                            value = Parse(text, Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType, currency);
                        }
                        property.SetValue(target, value);
                    }

                    private static object Parse(string text, Type type, string currency)
                    {
                        var culture = CultureInfo.InvariantCulture;
                        DateTimeOffset Date() => DateTimeOffset.Parse(text, culture, DateTimeStyles.AssumeUniversal);

                        if (type == typeof(string)) return text;
                        if (type == typeof(Guid)) return Guid.Parse(text);
                        if (type.IsEnum) return Enum.Parse(type, text, true);
                        if (type == typeof(DateTimeOffset)) return Date();
                        if (type == typeof(DateTime)) return Date().UtcDateTime;
                        if (type == typeof(DateOnly)) return DateOnly.FromDateTime(Date().UtcDateTime);
                        if (type == typeof(TimeOnly)) return TimeOnly.Parse(text, culture);
                        if (type.Name == "Money")
                            return type.GetMethod("Of").Invoke(null, new object[]
                                { decimal.Parse(text, NumberStyles.Float, culture), currency });
                        if (type == typeof(decimal)) return decimal.Parse(text, NumberStyles.Float, culture);
                        return Convert.ChangeType(text, type, culture);
                    }
                }
            }
            """;


        private static string? BuildSeedingFileContent(
            string sheetName, string className, string excelPath, Dictionary<string, TypeInfo> types)
        {
            if (!types.TryGetValue(className, out var type) || !type.IsClass)
                return null;

            var headers = GetHeaders(excelPath, sheetName);
            // Class abstract (vd. Account) thì tạo class con theo cột Discriminator.
            var derived = type.IsAbstract
                ? types.Values.Where(t => t.Base == type.Name && !t.IsAbstract).ToList()
                : new List<TypeInfo>();

            var sb = new StringBuilder();
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.Linq;");
            sb.AppendLine("using ClosedXML.Excel;");
            var namespaces = derived.Append(type).Select(t => t.Namespace).ToList();
            var all = AllProperties(type.Name, types);
            if (all.Contains("Address") && types.TryGetValue("Address", out var address))
                namespaces.Add(address.Namespace);
            if (all.Contains("Profile")) namespaces.Add(types["Profile"].Namespace);
            foreach (var ns in namespaces.Distinct())
                sb.AppendLine($"using {ns};");
            sb.AppendLine();
            sb.AppendLine("namespace TaskMind.InfrastructorLayer.SeedingDatas");
            sb.AppendLine("{");
            sb.AppendLine($"    public static class Seeding{type.Name}Data");
            sb.AppendLine("    {");
            sb.AppendLine($"        public const string SheetName = \"{sheetName}\";");
            sb.AppendLine();
            sb.AppendLine($"        public static List<{type.FullName}> Read(IXLWorksheet sheet)");
            sb.AppendLine("        {");
            sb.AppendLine($"            var result = new List<{type.FullName}>();");
            sb.AppendLine("            var columns = SeedHelper.Headers(sheet);");
            sb.AppendLine();
            sb.AppendLine("            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header");
            sb.AppendLine("            {");
            sb.AppendLine("                string Get(string column) => SeedHelper.Get(row, columns, column);");
            sb.AppendLine();

            if (derived.Count > 0)
            {
                sb.AppendLine($"                {type.FullName} item = Get(\"Discriminator\") switch");
                sb.AppendLine("                {");
                foreach (var d in derived)
                    sb.AppendLine($"                    \"{d.Name}\" => SeedHelper.Create<{d.FullName}>(),");
                sb.AppendLine("                    var other => throw new System.InvalidOperationException($\"Discriminator lạ: {other}\")");
                sb.AppendLine("                };");
            }
            else
            {
                sb.AppendLine($"                var item = SeedHelper.Create<{type.FullName}>();");
            }

            // Entity con gắn kèm tài khoản.
            var parts = new[] { "Profile", "Security" }
                .Where(p => all.Contains(p) && types.ContainsKey(p)).ToList();
            foreach (var part in parts)
            {
                var variable = part.ToLowerInvariant();
                sb.AppendLine($"                var {variable} = SeedHelper.Create<{types[part].Namespace}.{part}>();");
                sb.AppendLine($"                SeedHelper.Set(item, \"{part}\", {variable});");
            }

            foreach (var header in headers)
            {
                var column = header.Split(" (")[0].Replace(" ", "");
                if (column == "EndorserAccountId") column = "AccountId";
                if (!all.Contains(column) && column == "AccountId") column = "Id";
                if (!all.Contains(column) && column == "PriceAmount") column = "Price";
                if (!all.Contains(column) && column == "JoinedAtUtc") column = "CreatedAtUtc";

                var used = false;
                if (all.Contains(column))
                {
                    var currency = headers.Contains("Currency") ? ", Get(\"Currency\")" : "";
                    sb.AppendLine($"                SeedHelper.Set(item, \"{column}\", Get(\"{header}\"){currency});");
                    used = true;
                }
                foreach (var part in parts.Where(p => AllProperties(p, types).Contains(column)))
                {
                    sb.AppendLine($"                SeedHelper.Set({part.ToLowerInvariant()}, \"{column}\", Get(\"{header}\"));");
                    used = true;
                }
                // Thuộc tính chỉ có ở class con (vd. LinkedUserId).
                if (!used && derived.Any(d => d.Properties.Contains(column)))
                {
                    sb.AppendLine($"                SeedHelper.Set(item, \"{column}\", Get(\"{header}\"));");
                    used = true;
                }
                if (!used && !(all.Contains("Address") && column is "Street" or "City" or "Country"))
                    sb.AppendLine($"                // Cột \"{header}\": không có property tương ứng");
            }

            if (type.Name == "Account" && headers.Contains("CompanyId/SchoolId"))
            {
                sb.AppendLine("                var organizationId = Get(\"CompanyId/SchoolId\");");
                sb.AppendLine("                if (item is AdminCompany or Staff)");
                sb.AppendLine("                    SeedHelper.Set(item, \"CompanyId\", organizationId);");
                sb.AppendLine("                else if (item is AdminSchool or Student or Teacher)");
                sb.AppendLine("                    SeedHelper.Set(item, \"SchoolId\", organizationId);");
            }

            if (all.Contains("Address") && headers.Contains("Street"))
                sb.AppendLine("                SeedHelper.Set(item, \"Address\", new Address(Get(\"Street\"), Get(\"City\"), Get(\"Country\")));");

            sb.AppendLine();
            sb.AppendLine("                result.Add(item);");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            return result;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static List<string> AllProperties(string name, Dictionary<string, TypeInfo> types)
        {
            var list = new List<string>();
            for (var current = name; current != null && types.TryGetValue(current, out var t); current = t.Base)
                list.AddRange(t.Properties);
            return list;
        }

        private static List<string> GetHeaders(string excelPath, string sheetName)
        {
            using var stream = new FileStream(excelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.First(s => s.Name.Trim() == sheetName);
            return sheet.Row(1).CellsUsed().Select(c => c.GetString().Trim()).ToList();
        }
        #endregion

        #region methods seeding data to database

        // Xóa bảng con trước, bảng cha sau. Chỉ xóa những bảng có sheet trong file.
        private static async Task DeleteAllAsync(DbContext db, List<TableModel> tables, CancellationToken cancellationToken)
        {
            var sql = db.GetService<ISqlGenerationHelper>();
            var remaining = tables.ToList();

            while (remaining.Count > 0)
            {
                var next = remaining.FirstOrDefault(parent => !remaining.Any(child => child != parent &&
                    child.Entities.SelectMany(e => e.GetForeignKeys()).Any(fk =>
                        fk.PrincipalEntityType.GetTableName() == parent.Name &&
                        fk.PrincipalEntityType.GetSchema() == parent.Schema)))
                    ?? remaining[0]; // các bảng tham chiếu vòng nhau

                await db.Database.ExecuteSqlRawAsync(
                    "DELETE FROM " + sql.DelimitIdentifier(next.Name, next.Schema), cancellationToken);
                remaining.Remove(next);
            }
        }

        #endregion
    }
}