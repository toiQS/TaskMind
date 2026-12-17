using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.IO;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    // Đổi các cột cho khớp với file Excel của bạn
    public class SeedTaskRow
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime? DueDate { get; set; }
        public int Priority { get; set; }
    }

    public static class ReadingFile
    {
        public static void GetFile()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "SeedingDatas",
                "TaskMind_Demo_Seeding_Data_Large.xlsx");

            if (!File.Exists(path))
                throw new FileNotFoundException("Không tìm thấy file seed", path);

            

            // FileShare.ReadWrite: vẫn đọc được khi file đang mở trong Excel
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);

            
        }
    }
}