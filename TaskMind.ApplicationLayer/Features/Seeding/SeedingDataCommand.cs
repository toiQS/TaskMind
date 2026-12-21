using ClosedXML.Excel;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Globalization;
using System.Reflection;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Seeding
{
    public class SeedingDataCommand(string pathFile, bool isDeleteAllBeforeSeeding) : IRequest<ServiceResult>
    {
        public string PathFile { get; set; } = pathFile;
        public bool IsDeleteAllBeforeSeeding { get; set; } = isDeleteAllBeforeSeeding;
    }

    public class SeedingDataHandler : IRequestHandler<SeedingDataCommand, ServiceResult>
    {
        private const string DefaultCurrency = "VND";
        private const int MaxErrors = 30;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        private readonly IApplicationDbContext _dbContext;
        public SeedingDataHandler(IApplicationDbContext dbContext) => _dbContext = dbContext;

        public async Task<ServiceResult> Handle(SeedingDataCommand request, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(request.PathFile))
                return ServiceResult.Failure("Đường dẫn file không hợp lệ.");

            var fullPath = Path.GetFullPath(request.PathFile);
            if (!string.Equals(Path.GetExtension(fullPath), ".xlsx", StringComparison.OrdinalIgnoreCase))
                return ServiceResult.Failure("File phải có đuôi .xlsx.");
            if (!File.Exists(fullPath))
                return ServiceResult.Failure($"Không tìm thấy file: {fullPath}");

            if (_dbContext is not DbContext db)
                return ServiceResult.Error("IApplicationDbContext phải được hiện thực bởi một DbContext.");

            try
            {
                var tables = BuildTables(db.Model);
                var state = new ParseState();

                // Giai đoạn 1: đọc + kiểm tra toàn bộ file, CHƯA đụng tới CSDL.
                using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var workbook = new XLWorkbook(stream))
                {
                    ParseWorkbook(db, workbook, tables, state, ct);
                }

                if (state.Errors.Count > 0)
                {
                    var more = state.HiddenErrors > 0 ? $"\n... và {state.HiddenErrors} lỗi khác." : "";
                    return ServiceResult.Failure(
                        "Dữ liệu trong file chưa hợp lệ, chưa ghi gì vào CSDL:\n" + string.Join("\n", state.Errors) + more);
                }

                if (state.Entities.Count == 0)
                    return ServiceResult.Failure("File không có dòng dữ liệu nào, không thực hiện gì.");

                // Giai đoạn 2: xóa (nếu cần) + ghi, tất cả trong một transaction.
                await using var tx = await db.Database.BeginTransactionAsync(ct);

                if (request.IsDeleteAllBeforeSeeding)
                    await db.Database.ExecuteSqlRawAsync(BuildTruncateSql(db.Model), ct);

                db.AddRange(state.Entities);
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                var message = $"Đã seeding {state.Entities.Count} dòng từ {fullPath}.";
                if (state.Warnings.Count > 0)
                    message += "\nCảnh báo:\n" + string.Join("\n", state.Warnings);
                return ServiceResult.Success(message);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (DbUpdateException ex)
            {
                return ServiceResult.Error($"Không thể ghi vào CSDL (đã hoàn tác): {ex.InnerException?.Message ?? ex.Message}");
            }
            catch (Exception ex)
            {
                return ServiceResult.Error($"Không thể seeding dữ liệu: {ex.Message}");
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }

        // ------------------------------------------------------------------ model → bảng

        private sealed record ColumnBinding(IEntityType EntityType, IProperty Property);

        /// <param name="HeaderToColumn">Tiêu đề hiển thị (đã chuẩn hóa) → tên cột CSDL; đảo ngược của ExcelNaming.BuildColumnLabels.</param>
        private sealed record TableMap(
            string? Schema,
            string Name,
            string SheetName,
            IEntityType? Principal,
            IReadOnlyList<IEntityType> OwnedTypes,
            Dictionary<string, List<ColumnBinding>> Columns,
            Dictionary<string, string> HeaderToColumn,
            string? SkipReason);

        private sealed class ParseState
        {
            public List<object> Entities { get; } = [];
            public List<string> Errors { get; } = [];
            public List<string> Warnings { get; } = [];
            public int HiddenErrors { get; private set; }

            public void AddError(string message)
            {
                if (Errors.Count < MaxErrors) Errors.Add(message);
                else HiddenErrors++;
            }
        }

        /// <summary>Phải đặt tên sheet y hệt MakeExcelFileHandler (cùng thứ tự, cùng ExcelNaming).</summary>
        private static List<TableMap> BuildTables(IModel model)
        {
            var result = new List<TableMap>();
            var usedSheetNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ExcelNaming.HiddenSheetName };

            var groups = model.GetEntityTypes()
                .Where(e => e.GetTableName() is not null)
                .GroupBy(e => (Schema: e.GetSchema(), Table: e.GetTableName()!));

            foreach (var group in groups.OrderBy(g => g.Key.Table))
            {
                var store = StoreObjectIdentifier.Table(group.Key.Table, group.Key.Schema);
                var entityTypes = group.ToList();

                var visibleColumnCount = entityTypes
                    .SelectMany(e => e.GetProperties())
                    .Select(p => p.GetColumnName(store))
                    .Where(c => !string.IsNullOrEmpty(c) && !ExcelNaming.IsSensitive(c!))
                    .Distinct()
                    .Count();
                if (visibleColumnCount == 0) continue;

                var sheetName = ExcelNaming.MakeSheetName(ExcelNaming.Sheet(group.Key.Table), usedSheetNames);

                var columns = new Dictionary<string, List<ColumnBinding>>(StringComparer.OrdinalIgnoreCase);
                foreach (var entityType in entityTypes)
                {
                    foreach (var property in entityType.GetProperties())
                    {
                        var column = property.GetColumnName(store);
                        if (string.IsNullOrEmpty(column) || ExcelNaming.IsSensitive(column)) continue;

                        // Khóa/FK của owned type dùng chung cột với entity cha, EF tự đồng bộ.
                        if (entityType.IsOwned() && (property.IsPrimaryKey() || property.IsForeignKey())) continue;

                        if (!columns.TryGetValue(column, out var list))
                            columns[column] = list = [];
                        list.Add(new ColumnBinding(entityType, property));
                    }
                }

                // Nhãn tiếng Việt → tên cột, dùng cùng hàm với MakeExcelFileHandler nên luôn khớp.
                var headerToColumn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var (column, label) in ExcelNaming.BuildColumnLabels(group.Key.Table, columns.Keys))
                    headerToColumn.TryAdd(ExcelNaming.Key(label), column);

                var principals = entityTypes.Where(e => !e.IsOwned()).ToList();
                var owned = entityTypes.Where(e => e.IsOwned()).ToList();

                string? skipReason = principals.Count switch
                {
                    0 => "bảng chỉ chứa owned type riêng (owned collection), chưa hỗ trợ.",
                    > 1 => "nhiều entity dùng chung một bảng (TPH / table splitting), chưa hỗ trợ.",
                    _ => null
                };

                result.Add(new TableMap(
                    group.Key.Schema, group.Key.Table, sheetName,
                    principals.Count == 1 ? principals[0] : null,
                    owned, columns, headerToColumn, skipReason));
            }

            return result;
        }

        // ------------------------------------------------------------------ đọc file

        private static void ParseWorkbook(
            DbContext db, XLWorkbook workbook, List<TableMap> tables, ParseState state, CancellationToken ct)
        {
            foreach (var map in tables)
            {
                ct.ThrowIfCancellationRequested();

                // Ưu tiên tên sheet hiển thị; vẫn nhận file cũ dùng tên bảng kỹ thuật.
                var worksheet = FindSheet(workbook, map.SheetName) ?? FindSheet(workbook, map.Name);
                if (worksheet is null)
                    continue; // file không có sheet này thì bỏ qua

                if (map.SkipReason is not null)
                {
                    state.Warnings.Add($"[{map.SheetName}] bỏ qua: {map.SkipReason}");
                    continue;
                }

                ParseSheet(db, worksheet, map, state, ct);
            }
        }

        /// <summary>Tìm sheet theo tên, so sánh sau khi chuẩn hóa Unicode để gõ tiếng Việt kiểu nào cũng khớp.</summary>
        private static IXLWorksheet? FindSheet(XLWorkbook workbook, string name)
        {
            var key = ExcelNaming.Key(name);
            return workbook.Worksheets.FirstOrDefault(w =>
                string.Equals(ExcelNaming.Key(w.Name), key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Từ tiêu đề (đã bỏ " *") ra tên cột CSDL: nhãn tiếng Việt trước, rồi tới tên kỹ thuật.</summary>
        private static string? ResolveHeader(TableMap map, string header)
        {
            if (map.HeaderToColumn.TryGetValue(header, out var column)) return column;
            return map.Columns.ContainsKey(header) ? header : null;
        }

        private static void ParseSheet(
            DbContext db, IXLWorksheet worksheet, TableMap map, ParseState state, CancellationToken ct)
        {
            // Dòng 1 là header: bỏ dấu " *" của cột bắt buộc, bỏ cột không có trong model.
            var headers = new List<(string Column, string Header, int Index)>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var unknown = new List<string>();

            var lastHeaderColumn = worksheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
            for (var c = 1; c <= lastHeaderColumn; c++)
            {
                var header = ExcelNaming.CleanHeader(worksheet.Cell(1, c).GetString());
                if (header.Length == 0) continue;

                var column = ResolveHeader(map, header);
                if (column is null) { unknown.Add(header); continue; }
                if (!seen.Add(column))
                {
                    state.AddError($"[{map.SheetName}] tiêu đề cột '{header}' bị trùng.");
                    continue;
                }
                headers.Add((column, header, c));
            }

            if (unknown.Count > 0)
                state.Warnings.Add($"[{map.SheetName}] bỏ qua cột không có trong model: {string.Join(", ", unknown)}");
            if (headers.Count == 0) return;

            var primaryKey = map.Principal!.FindPrimaryKey();
            var seenKeys = new HashSet<string>();
            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

            for (var r = 2; r <= lastRow; r++)
            {
                if (r % 1000 == 0) ct.ThrowIfCancellationRequested();

                var values = new XLCellValue[headers.Count];
                var hasData = false;
                for (var i = 0; i < headers.Count; i++)
                {
                    var cell = worksheet.Cell(r, headers[i].Index);
                    values[i] = cell.HasFormula ? cell.CachedValue : cell.Value;
                    hasData |= !IsBlank(values[i]);
                }
                if (!hasData) continue; // bỏ qua dòng trống hoàn toàn

                // Tạo entity cha và các owned type dùng chung bảng.
                var instances = new Dictionary<IEntityType, object>();
                var principal = GetOrCreate(db, map.Principal!, instances);
                foreach (var owned in map.OwnedTypes)
                    GetOrCreate(db, owned, instances);
                var entries = instances.ToDictionary(kv => kv.Key, kv => db.Entry(kv.Value));

                var rowHasError = false;
                for (var i = 0; i < headers.Count; i++)
                {
                    foreach (var binding in map.Columns[headers[i].Column])
                    {
                        try
                        {
                            if (IsBlank(values[i]))
                            {
                                var p = binding.Property;
                                if (!p.IsNullable && p.ValueGenerated == ValueGenerated.Never && !p.ClrType.IsValueType)
                                    throw new InvalidOperationException("cột bắt buộc, không được để trống.");
                                continue;
                            }

                            var targetType = Nullable.GetUnderlyingType(binding.Property.ClrType) ?? binding.Property.ClrType;
                            entries[binding.EntityType].Property(binding.Property.Name).CurrentValue =
                                ConvertCell(values[i], targetType);
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            state.AddError($"[{map.SheetName}] dòng {r}, cột {headers[i].Header}: {ex.Message}");
                            rowHasError = true;
                        }
                    }
                }
                if (rowHasError) continue;

                // Trùng khóa chính trong cùng sheet (chỉ kiểm tra khi khóa đã được điền đầy đủ).
                if (primaryKey is not null)
                {
                    var keyValues = primaryKey.Properties
                        .Select(p => entries[map.Principal!].Property(p.Name).CurrentValue)
                        .ToList();

                    if (keyValues.All(v => !IsDefault(v)))
                    {
                        var key = string.Join("|", keyValues.Select(v => Convert.ToString(v, Invariant)));
                        if (!seenKeys.Add(key))
                        {
                            state.AddError($"[{map.SheetName}] dòng {r}: trùng khóa chính '{key}'.");
                            continue;
                        }
                    }
                }

                state.Entities.Add(principal);
            }
        }

        /// <summary>Tạo entity; nếu là owned type thì tạo luôn chuỗi entity cha và gắn navigation.</summary>
        private static object GetOrCreate(DbContext db, IEntityType type, Dictionary<IEntityType, object> instances)
        {
            if (instances.TryGetValue(type, out var existing)) return existing;

            var instance = CreateInstance(type.ClrType);
            instances[type] = instance;

            if (type.FindOwnership() is { } ownership && ownership.PrincipalToDependent is { } navigation)
            {
                var owner = GetOrCreate(db, ownership.PrincipalEntityType, instances);
                db.Entry(owner).Reference(navigation.Name).CurrentValue = instance;
            }
            return instance;
        }

        private static object CreateInstance(Type type)
        {
            var ctor = type
                .GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .OrderBy(c => c.GetParameters().Length)
                .First();

            var args = ctor.GetParameters()
                .Select(p => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null)
                .ToArray();
            return ctor.Invoke(args);
        }

        // ------------------------------------------------------------------ xóa dữ liệu

        /// <summary>PostgreSQL: xóa sạch mọi bảng trong model, reset identity, tự xử lý khóa ngoại.</summary>
        private static string BuildTruncateSql(IModel model)
        {
            var tables = model.GetEntityTypes()
                .Where(e => e.GetTableName() is not null)
                .Select(e => (Schema: e.GetSchema(), Table: e.GetTableName()!))
                .Distinct()
                .Select(t => t.Schema is null ? Quote(t.Table) : $"{Quote(t.Schema)}.{Quote(t.Table)}");

            return $"TRUNCATE TABLE {string.Join(", ", tables)} RESTART IDENTITY CASCADE";
        }

        private static string Quote(string identifier) => $"\"{identifier.Replace("\"", "\"\"")}\"";

        // ------------------------------------------------------------------ chuyển giá trị ô

        private static bool IsBlank(XLCellValue value) =>
            value.IsBlank || (value.IsText && string.IsNullOrWhiteSpace(value.GetText()));

        private static bool IsDefault(object? value) =>
            value is null || (value.GetType().IsValueType && value.Equals(Activator.CreateInstance(value.GetType())));

        private static object ConvertCell(XLCellValue value, Type type)
        {
            if (value.IsError) throw new FormatException("ô chứa lỗi công thức.");
            var text = value.ToString(Invariant).Trim();

            if (type == typeof(string)) return text;
            if (type == typeof(Guid)) return Guid.Parse(text);
            if (type.IsEnum)
                return value.IsNumber
                    ? Enum.ToObject(type, Convert.ToInt64(value.GetNumber()))
                    : Enum.Parse(type, text, true);
            if (type == typeof(bool)) return value.IsBoolean ? value.GetBoolean() : ParseBool(text);

            if (type == typeof(DateTime)) return ToUtcDateTime(value, text);
            if (type == typeof(DateTimeOffset)) return new DateTimeOffset(ToUtcDateTime(value, text), TimeSpan.Zero);
            if (type == typeof(DateOnly)) return DateOnly.FromDateTime(ToUtcDateTime(value, text));
            if (type == typeof(TimeOnly))
                return value.IsTimeSpan ? TimeOnly.FromTimeSpan(value.GetTimeSpan())
                     : value.IsDateTime ? TimeOnly.FromDateTime(value.GetDateTime())
                     : TimeOnly.Parse(text, Invariant);
            if (type == typeof(TimeSpan))
                return value.IsTimeSpan ? value.GetTimeSpan() : TimeSpan.Parse(text, Invariant);

            if (type.Name == "Money")
                return type.GetMethod("Of")!.Invoke(null, [ToDecimal(value, text), DefaultCurrency])!;

            if (type == typeof(decimal)) return ToDecimal(value, text);
            if (IsInteger(type))
            {
                var number = ToDecimal(value, text);
                if (number != decimal.Truncate(number))
                    throw new FormatException($"'{text}' không phải số nguyên.");
                return Convert.ChangeType(number, type, Invariant);
            }
            if (type == typeof(double))
                return value.IsNumber ? value.GetNumber() : double.Parse(text, NumberStyles.Float, Invariant);
            if (type == typeof(float))
                return (float)(value.IsNumber ? value.GetNumber() : double.Parse(text, NumberStyles.Float, Invariant));

            return Convert.ChangeType(text, type, Invariant);
        }

        private static bool IsInteger(Type type) =>
            type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort) ||
            type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong);

        private static decimal ToDecimal(XLCellValue value, string text) =>
            value.IsNumber ? Convert.ToDecimal(value.GetNumber()) : decimal.Parse(text, NumberStyles.Float, Invariant);

        private static DateTime ToUtcDateTime(XLCellValue value, string text)
        {
            if (value.IsDateTime) return DateTime.SpecifyKind(value.GetDateTime(), DateTimeKind.Utc);
            if (value.IsNumber) return DateTime.SpecifyKind(DateTime.FromOADate(value.GetNumber()), DateTimeKind.Utc);
            return DateTimeOffset.Parse(text, Invariant, DateTimeStyles.AssumeUniversal).UtcDateTime;
        }

        private static bool ParseBool(string text) => text.ToLowerInvariant() switch
        {
            "true" or "1" or "yes" or "y" or "x" or "có" => true,
            "false" or "0" or "no" or "n" or "không" => false,
            _ => throw new FormatException($"'{text}' không phải TRUE/FALSE.")
        };
    }
}   