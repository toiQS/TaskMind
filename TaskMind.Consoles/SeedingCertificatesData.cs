using ClosedXML.Excel;
using System.Collections.Generic;
using System.Linq;

namespace TaskMind.Consoles.SeedingDatas
{
    public static class SeedingCertificatesData
    {
        public const string SheetName = "Certificates";

        public static IReadOnlyList<CertificatesSeedRow> Read(IXLWorksheet sheet)
        {
            var result = new List<CertificatesSeedRow>();
            var range = sheet.RangeUsed();
            if (range is null)
                return result;

            var firstColumn = range.FirstColumn().ColumnNumber();
            foreach (var row in range.RowsUsed().Skip(1))
            {
                result.Add(new CertificatesSeedRow
                {
                    Id = GetString(row, firstColumn + 0),
                    UserId = GetString(row, firstColumn + 1),
                    SubmissionId = GetString(row, firstColumn + 2),
                    VerificationCode = GetString(row, firstColumn + 3),
                    IssuedAtUtc = GetString(row, firstColumn + 4),
                });
            }

            return result;
        }

        private static string GetString(IXLRangeRow row, int column)
        {
            return row.Cell(column).GetString().Trim();
        }
    }

    public sealed class CertificatesSeedRow
    {
        public string Id { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string SubmissionId { get; set; } = string.Empty;
        public string VerificationCode { get; set; } = string.Empty;
        public string IssuedAtUtc { get; set; } = string.Empty;
    }
}
