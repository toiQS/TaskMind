using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace TaskMind.ApplicationLayer.Features.Seeding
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
