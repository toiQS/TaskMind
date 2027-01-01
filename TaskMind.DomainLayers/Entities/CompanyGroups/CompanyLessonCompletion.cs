using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>Đánh dấu học viên đã học xong một bài hướng dẫn.</summary>
    public class CompanyLessonCompletion : EntityBase
    {
        public Guid EnrollmentId { get; private set; }
        public Guid LessonId { get; private set; }

        private CompanyLessonCompletion() { }

        internal static CompanyLessonCompletion Create(Guid enrollmentId, Guid lessonId) =>
            new() { EnrollmentId = enrollmentId, LessonId = lessonId };
    }
