using ClosedXML.Excel;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using System.Globalization;
using System.Reflection;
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
            var owned = new List<OwnedRow>();
            var count = 0;
            foreach (var (table, sheet) in sheets)
            {
                cancellationToken.ThrowIfCancellationRequested();
                count += LoadSheet(db, table, sheet, owned, errors);
            }

            if (errors.Count > 0)
                return Invalid(errors);
            if (count == 0)
                return ServiceResult.Failure("File không có dòng dữ liệu nào.");

            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            if (request.IsDeleteAllBeforeSeeding == true)
                await DeleteAllAsync(db, sheets.Select(s => s.Table).ToList(), cancellationToken);

            await db.SaveChangesAsync(cancellationToken); // EF tự sắp thứ tự insert theo khóa ngoại

            var insertError = await InsertOwnedAsync(db, owned, cancellationToken);
            if (insertError is not null)
                return Invalid(new List<string> { insertError }); // transaction tự rollback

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

        // Đối chiếu sheet với bảng bằng đúng cách đặt tên của MakeExcelFileHandler.
        private static List<(ExcelTable Table, IXLWorksheet Sheet)> MatchSheets(
            DbContext db, XLWorkbook workbook, List<string> errors)
        {
            var tables = ExcelSchema.GetTables(db.Model);
            var byName = ExcelSchema.WithSheetNames(tables)
                .ToDictionary(x => ExcelNaming.Key(x.SheetName), x => x.Table, StringComparer.OrdinalIgnoreCase);

            var result = new List<(ExcelTable Table, IXLWorksheet Sheet)>();
            foreach (var sheet in workbook.Worksheets)
            {
                if (sheet.Name == ExcelNaming.HiddenSheetName) continue;

                var name = ExcelNaming.Key(sheet.Name);
                if (!byName.TryGetValue(name, out var table))
                    table = tables.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));

                if (table is null)
                {
                    // Sheet lạ nhưng không có dữ liệu (vd. file mẫu cũ) thì bỏ qua.
                    if (sheet.RowsUsed(XLCellsUsedOptions.Contents).Any(r => r.RowNumber() > 1))
                        errors.Add($"Sheet \"{sheet.Name}\": không có bảng tương ứng.");
                }
                else if (result.Any(r => r.Table == table))
                    errors.Add($"Sheet \"{sheet.Name}\": trùng bảng {table.Name}.");
                else
                    result.Add((table, sheet));
            }
            return result;
        }

        private static int LoadSheet(
            DbContext db, ExcelTable table, IXLWorksheet sheet, List<OwnedRow> owned, List<string> errors)
        {
            var rows = sheet.RowsUsed(XLCellsUsedOptions.Contents).Where(r => r.RowNumber() > 1).ToList();
            if (rows.Count == 0) return 0;

            var types = table.Types;
            var fields = table.Fields;
            var allColumns = table.Columns;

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
                    var added = type.IsOwned()
                        ? AddOwnedRow(table, fields[type], values, where, owned, errors)
                        : AddRow(db, type, fields[type], values, where, errors);
                    if (added) count++;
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
        private static IEntityType PickType(IReadOnlyList<IEntityType> types, ExcelTable table, Dictionary<string, string> values)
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
            DbContext db, IEntityType type, List<ExcelField> fields, Dictionary<string, string> values,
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
                    var autoGenerated = ExcelSchema.IsAutoGenerated(property);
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

        // Owned type ở bảng riêng không Add độc lập qua EF được -> insert thẳng vào bảng.
        private sealed record OwnedRow(ExcelTable Table, Dictionary<string, object> Values, string Where);

        private static bool AddOwnedRow(
            ExcelTable table, List<ExcelField> fields, Dictionary<string, string> values,
            string where, List<OwnedRow> owned, List<string> errors)
        {
            var errorCount = errors.Count;
            var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            foreach (var field in fields)
            {
                var property = field.Property;
                var text = values.GetValueOrDefault(field.Column, "");
                try
                {
                    object value;
                    if (text.Length > 0)
                    {
                        if (property.GetMaxLength() is int max && text.Length > max)
                            throw new FormatException($"tối đa {max} ký tự.");
                        value = ConvertValue(property, text);
                    }
                    // Khóa Guid do EF sinh ở client: tự tạo vì không đi qua EF
                    else if (property.IsPrimaryKey() && property.ClrType == typeof(Guid)
                        && ExcelSchema.IsAutoGenerated(property) && property.GetDefaultValueSql() is null)
                        value = Guid.NewGuid();
                    else if (property.IsNullable || ExcelSchema.IsAutoGenerated(property)
                        || field.Path.Any(n => !n.ForeignKey.IsRequiredDependent))
                        continue;
                    else
                        throw new FormatException("bắt buộc nhập.");

                    var converter = ExcelSchema.Converter(property);
                    row[field.Column] = converter is null ? value : converter.ConvertToProvider(value)!;
                }
                catch (Exception ex)
                {
                    errors.Add($"{where}, {field.Column}: {ex.GetBaseException().Message}");
                }
            }

            if (errors.Count > errorCount) return false;
            owned.Add(new OwnedRow(table, row, where));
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
            var cellType = ExcelSchema.CellType(property);
            var value = ParseSimple(cellType, text);

            // Value object (Email, Money...) đi qua ValueConverter
            return cellType == type ? value : ExcelSchema.Converter(property)!.ConvertFromProvider(value)!;
        }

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

        #region methods seeding data to database

        // Sắp bảng cha trước, bảng con sau theo khóa ngoại.
        private static List<ExcelTable> ParentsFirst(IEnumerable<ExcelTable> tables)
        {
            var remaining = tables.ToList();
            var result = new List<ExcelTable>();

            while (remaining.Count > 0)
            {
                var next = remaining.FirstOrDefault(child => !remaining.Any(parent => parent != child &&
                    child.Entities.SelectMany(e => e.GetForeignKeys()).Any(fk =>
                        fk.PrincipalEntityType.GetTableName() == parent.Name &&
                        fk.PrincipalEntityType.GetSchema() == parent.Schema)))
                    ?? remaining[0]; // các bảng tham chiếu vòng nhau
                result.Add(next);
                remaining.Remove(next);
            }
            return result;
        }

        // Xóa bảng con trước, bảng cha sau. Chỉ xóa những bảng có sheet trong file.
        private static async Task DeleteAllAsync(DbContext db, List<ExcelTable> tables, CancellationToken cancellationToken)
        {
            var sql = db.GetService<ISqlGenerationHelper>();
            var ordered = ParentsFirst(tables);
            ordered.Reverse();

            foreach (var table in ordered)
                await db.Database.ExecuteSqlRawAsync(
                    "DELETE FROM " + sql.DelimitIdentifier(table.Name, table.Schema), cancellationToken);
        }

        // Trả về lỗi của dòng đầu tiên không ghi được (sau lỗi, transaction không dùng tiếp được).
        private static async Task<string?> InsertOwnedAsync(
            DbContext db, List<OwnedRow> rows, CancellationToken cancellationToken)
        {
            var sql = db.GetService<ISqlGenerationHelper>();
            var order = ParentsFirst(rows.Select(r => r.Table).Distinct());

            foreach (var row in rows.OrderBy(r => order.IndexOf(r.Table)))
            {
                var columns = string.Join(", ", row.Values.Keys.Select(c => sql.DelimitIdentifier(c)));
                var parameters = string.Join(", ", Enumerable.Range(0, row.Values.Count).Select(i => "{" + i + "}"));
                var command = $"INSERT INTO {sql.DelimitIdentifier(row.Table.Name, row.Table.Schema)} ({columns}) VALUES ({parameters})";
                try
                {
                    await db.Database.ExecuteSqlRawAsync(command, row.Values.Values.ToArray(), cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    return $"{row.Where}: {ex.GetBaseException().Message}";
                }
            }
            return null;
        }

        #endregion
    }
}