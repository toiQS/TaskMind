using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    public class TableRow : EntityBase
    {
        public Guid SubTableId { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public Guid? ExamId { get; private set; }
        [ForeignKey(nameof(ExamId))]
        public StorageExam? StorageExam { get; private set; }
        public Guid? SchoolProjectId { get; private set; }
        public double Point { get; private set; }
        public int Weight { get; private set; }
        public RatingExam RatingExam { get; private set; }

        private TableRow() { }

        internal static TableRow Create(Guid subTableId, string name, Guid? examId, Guid? projectId,
            double point, int weight) =>
            new()
            {
                SubTableId = subTableId,
                Name = name,
                ExamId = examId,
                SchoolProjectId = projectId,
                Point = point,
                Weight = weight,
                RatingExam = Rate(point)
            };

        // Thang 10: A từ 8.5, B từ 7, C từ 5.5, D từ 4, còn lại F
        internal static RatingExam Rate(double point) => point switch
        {
            >= 8.5 => RatingExam.A,
            >= 7 => RatingExam.B,
            >= 5.5 => RatingExam.C,
            >= 4 => RatingExam.D,
            _ => RatingExam.F
        };
    }
