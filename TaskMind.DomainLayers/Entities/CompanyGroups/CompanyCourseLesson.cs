using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.ObjectValues;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

    /// <summary>Bài hướng dẫn của khóa đào tạo.</summary>
    public class CompanyCourseLesson : EntityBase
    {
        public Guid CourseId { get; private set; }
        public int Order { get; private set; }
        public string Title { get; private set; } = string.Empty;
        public string Content { get; private set; } = string.Empty;
        /// <summary>Tệp đính kèm trên kho lưu trữ (nếu có).</summary>
        public string? FileId { get; private set; }

        private CompanyCourseLesson() { }

        internal static CompanyCourseLesson Create(Guid courseId, int order, string title, string content, string? fileId) =>
            new() { CourseId = courseId, Order = order, Title = title, Content = content, FileId = fileId };
    }
