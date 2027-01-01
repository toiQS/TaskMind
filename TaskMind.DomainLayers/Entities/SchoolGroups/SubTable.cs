using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.SchoolGroups;

    /// <summary>Điểm một môn trong một lớp học phần.</summary>
    public class SubTable : EntityBase
    {
        public Guid AcademicTranscriptId { get; private set; }
        public Guid SubjectId { get; private set; }
        [ForeignKey(nameof(SubjectId))]
        public Subject Subject { get; private set; } = null!;
        public Guid ClassRoomId { get; private set; }
        public bool ForcedFail { get; private set; }
        public bool IsSkillApplied { get; private set; }

        private readonly List<TableRow> _rows = new();
        public IReadOnlyCollection<TableRow> Rows => _rows.AsReadOnly();

        [NotMapped]
        public double Point => Math.Round(_rows.Sum(r => r.Point * r.Weight) / 100, 2);
        [NotMapped]
        public RatingExam Rating => ForcedFail ? RatingExam.F : TableRow.Rate(Point);
        [NotMapped]
        public bool IsPassed => Rating != RatingExam.F;

        private SubTable() { }

        internal static SubTable Create(Guid transcriptId, Guid subjectId, Guid classRoomId) =>
            new() { AcademicTranscriptId = transcriptId, SubjectId = subjectId, ClassRoomId = classRoomId };

        internal void AddRow(string name, Guid? examId, Guid? schoolProjectId, double point, int weight) =>
            _rows.Add(TableRow.Create(Id, name, examId, schoolProjectId, point, weight));

        internal void MarkFailed() => ForcedFail = true;
        internal void MarkSkillApplied()
        {
            IsSkillApplied = true;
            MarkUpdated();
        }
    }
