using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>Bài test của khóa. Chỉ bài cuối khóa mới làm thay đổi cấp kỹ năng.</summary>
    public class CompanyCourseTest : EntityBase
    {
        public Guid CourseId { get; private set; }
        public Guid TestPaperId { get; private set; }
        [ForeignKey(nameof(TestPaperId))]
        public TestPaper TestPaper { get; private set; } = null!;
        public bool IsFinal { get; private set; }

        private CompanyCourseTest() { }

        internal static CompanyCourseTest Create(Guid courseId, TestPaper paper, bool isFinal) =>
            new() { CourseId = courseId, TestPaper = paper, TestPaperId = paper.Id, IsFinal = isFinal };

        internal void Replace(TestPaper paper)
        {
            TestPaper = paper;
            TestPaperId = paper.Id;
            MarkUpdated();
        }
    }
