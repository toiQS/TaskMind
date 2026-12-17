using System.Collections;
using System.Globalization;
using System.Reflection;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskMind.InfrastructorLayer.Datas;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public sealed class ExcelSeedingService(
        ApplicationDbContext dbContext,
        IHostEnvironment environment,
        ILogger<ExcelSeedingService> logger) : IExcelSeedingService
    {
        private const string ExcelFileName = "TaskMind_Demo_Seeding_Data_Large.xlsx";

        private static readonly MethodInfo AnyAsyncMethod = typeof(EntityFrameworkQueryableExtensions)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method =>
                method.Name == nameof(EntityFrameworkQueryableExtensions.AnyAsync) &&
                method.IsGenericMethodDefinition &&
                method.GetParameters().Length == 2 &&
                method.GetParameters()[1].ParameterType == typeof(CancellationToken));

        private static readonly MethodInfo SetMethod = typeof(DbContext)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Single(method =>
                method.Name == nameof(DbContext.Set) &&
                method.IsGenericMethodDefinition &&
                method.GetParameters().Length == 0);

        public async Task<bool> IsDatabaseEmptyAsync(CancellationToken cancellationToken = default)
        {
            foreach (var entityType in dbContext.Model.GetEntityTypes()
                         .Where(entityType => entityType.FindPrimaryKey() is not null &&
                                              !entityType.IsOwned()))
            {
                var query = (IQueryable)SetMethod
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(dbContext, null)!;
                var task = (Task<bool>)AnyAsyncMethod
                    .MakeGenericMethod(entityType.ClrType)
                    .Invoke(null, [query, cancellationToken])!;

                if (await task.ConfigureAwait(false))
                    return false;
            }

            return true;
        }

        public async Task SeedAsync(CancellationToken cancellationToken = default)
        {
            var excelPath = ResolveExcelPath();
            var seederTypes = typeof(ExcelSeedingService).Assembly
                .GetTypes()
                .Where(type =>
                    type.IsSealed &&
                    type.IsAbstract &&
                    type.Name.StartsWith("Seeding", StringComparison.Ordinal) &&
                    type.Name.EndsWith("Data", StringComparison.Ordinal))
                .OrderBy(type => type.Name, StringComparer.Ordinal)
                .ToList();

            if (seederTypes.Count == 0)
                throw new InvalidOperationException("Không tìm thấy seeding class trong infrastructure assembly.");

            using var stream = new FileStream(excelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);
            var seededEntityCount = 0;
            var skippedOwnedEntityCount = 0;
            var trackedEntities = new Dictionary<(Type EntityType, object Id), object>();

            foreach (var seederType in seederTypes)
            {
                var sheetName = GetSheetName(seederType);
                var worksheet = workbook.Worksheet(sheetName);
                var readMethod = seederType.GetMethod(
                    "Read",
                    BindingFlags.Public | BindingFlags.Static);

                if (readMethod is null)
                    throw new InvalidOperationException($"{seederType.Name} không có method Read(IXLWorksheet).");

                var entities = readMethod.Invoke(null, [worksheet]) as IEnumerable
                    ?? throw new InvalidOperationException($"{seederType.Name}.Read() không trả về IEnumerable.");

                foreach (var entity in DedupeEntities(entities))
                {
                    if (dbContext.Model.FindEntityType(entity.GetType())?.IsOwned() == true)
                    {
                        skippedOwnedEntityCount++;
                        continue;
                    }

                    var id = GetEntityId(entity);
                    if (id is not null &&
                        trackedEntities.TryGetValue((entity.GetType(), id), out var existingEntity))
                    {
                        MergeEntity(existingEntity, entity);
                        continue;
                    }

                    dbContext.Add(entity);
                    seededEntityCount++;

                    if (id is not null)
                        trackedEntities[(entity.GetType(), id)] = entity;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            logger.LogInformation(
                "Đã seeding {EntityCount} entity từ {ExcelPath}; bỏ qua {OwnedEntityCount} owned entity.",
                seededEntityCount,
                excelPath,
                skippedOwnedEntityCount);
        }

        private static IReadOnlyList<object> DedupeEntities(IEnumerable entities)
        {
            var result = new List<object>();
            var byId = new Dictionary<(Type EntityType, object Id), object>();

            foreach (var entity in entities)
            {
                if (entity is null)
                    continue;

                var id = GetEntityId(entity);
                if (id is null)
                {
                    result.Add(entity);
                    continue;
                }

                byId[(entity.GetType(), id)] = entity;
            }

            result.AddRange(byId.Values);
            return result;
        }

        private static object? GetEntityId(object entity)
        {
            var property = GetProperties(entity.GetType())
                .FirstOrDefault(property => property.Name == "Id");

            return property?.GetValue(entity);
        }

        private static void MergeEntity(object target, object source)
        {
            foreach (var property in GetProperties(source.GetType()))
            {
                if (property.Name is "Id" or "Profile" or "Security")
                    continue;

                var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                if (propertyType.IsClass && propertyType != typeof(string))
                    continue;

                var value = property.GetValue(source);
                if (value is null || IsDefaultValue(value))
                    continue;

                SeedHelper.Set(target, property.Name, value);
            }
        }

        private static IEnumerable<PropertyInfo> GetProperties(Type type)
        {
            for (; type is not null; type = type.BaseType!)
            {
                foreach (var property in type.GetProperties(
                             BindingFlags.Instance |
                             BindingFlags.Public |
                             BindingFlags.NonPublic |
                             BindingFlags.DeclaredOnly))
                {
                    yield return property;
                }
            }
        }

        private static bool IsDefaultValue(object? value)
        {
            if (value is null)
                return true;

            return value switch
            {
                string text => string.IsNullOrWhiteSpace(text),
                Guid guid => guid == Guid.Empty,
                bool boolean => !boolean,
                byte number => number == 0,
                short shortNumber => shortNumber == 0,
                int intNumber => intNumber == 0,
                long longNumber => longNumber == 0,
                decimal decimalNumber => decimalNumber == 0,
                float floatNumber => floatNumber == 0,
                double doubleNumber => doubleNumber == 0,
                DateTime date => date == default,
                DateTimeOffset dateOffset => dateOffset == default,
                DateOnly dateOnly => dateOnly == default,
                TimeOnly timeOnly => timeOnly == default,
                Enum enumValue => Convert.ToInt64(enumValue, CultureInfo.InvariantCulture) == 0,
                _ => false
            };
        }

        private static string GetSheetName(Type seederType)
        {
            var field = seederType.GetField(
                "SheetName",
                BindingFlags.Public | BindingFlags.Static);

            if (field is null || field.GetRawConstantValue() is not string sheetName)
                throw new InvalidOperationException($"{seederType.Name} không có const SheetName.");

            return sheetName;
        }

        private string ResolveExcelPath()
        {
            var candidates = new[]
            {
                Path.Combine(AppContext.BaseDirectory, "SeedingDatas", ExcelFileName),
                Path.Combine(environment.ContentRootPath, "SeedingDatas", ExcelFileName),
                Path.Combine(
                    environment.ContentRootPath,
                    "..",
                    "TaskMind.InfrastructorLayer",
                    "SeedingDatas",
                    ExcelFileName)
            };

            var excelPath = candidates
                .Select(Path.GetFullPath)
                .FirstOrDefault(File.Exists);

            if (excelPath is null)
                throw new FileNotFoundException(
                    $"Không tìm thấy file seeding {ExcelFileName}.",
                    string.Join(", ", candidates));

            return excelPath;
        }
    }
}
