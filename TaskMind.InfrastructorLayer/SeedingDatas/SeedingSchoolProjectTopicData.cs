using System.Collections.Generic;
using System.Linq;
using ClosedXML.Excel;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    public static class SeedingSchoolProjectTopicData
    {
        public const string SheetName = "SchoolProjectTopics";

        public static List<SchoolProjectTopic> Read(IXLWorksheet sheet)
        {
            var result = new List<SchoolProjectTopic>();
            var columns = SeedHelper.Headers(sheet);

            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header
            {
                string Get(string column) => SeedHelper.Get(row, columns, column);

                var item = SeedHelper.Create<SchoolProjectTopic>();
                SeedHelper.Set(item, "Id", Get("Id"));
                SeedHelper.Set(item, "SchoolId", Get("SchoolId"));
                SeedHelper.Set(item, "CourseId", Get("CourseId"));
                SeedHelper.Set(item, "TeacherId", Get("TeacherId"));
                SeedHelper.Set(item, "Title", Get("Title"));
                SeedHelper.Set(item, "Description", Get("Description"));
                SeedHelper.Set(item, "MaxTeamSize", Get("MaxTeamSize"));
                SeedHelper.Set(item, "DueDate", Get("DueDate"));
                SeedHelper.Set(item, "IsOpen", Get("IsOpen"));

                result.Add(item);
            }

            return result;
        }
    }
}
