using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    /// <summary>Bảng điểm của một sinh viên.</summary>
    public class AcademicTranscript : EntityBase
    {
        public Guid ClassManagementMemberId { get; private set; }

        private readonly List<SubTable> _subTables = new();
        public IReadOnlyCollection<SubTable> SubTables => _subTables.AsReadOnly();

        /// <summary>Trung bình các môn đã đạt, thang 10.</summary>
        [NotMapped]
        public double? Average => _subTables.Any(t => t.IsPassed)
            ? Math.Round(_subTables.Where(t => t.IsPassed).GroupBy(t => t.SubjectId)
                .Average(g => g.Max(t => t.Point)), 2)
            : null;

        private AcademicTranscript() { }

        internal static AcademicTranscript Create(Guid studentId) => new() { ClassManagementMemberId = studentId };

        internal SubTable AddSubTable(Guid subjectId, Guid classRoomId)
        {
            var table = SubTable.Create(Id, subjectId, classRoomId);
            _subTables.Add(table);
            MarkUpdated();
            return table;
        }
    }
