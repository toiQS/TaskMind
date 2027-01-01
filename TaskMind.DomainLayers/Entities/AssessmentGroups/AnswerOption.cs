using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AssessmentGroups;

    /// <summary>Đáp án lựa chọn của câu trắc nghiệm.</summary>
    public class AnswerOption : EntityBase
    {
        public Guid QuestionId { get; private set; }
        public string Content { get; private set; } = string.Empty;
        public bool IsCorrect { get; private set; }

        private AnswerOption() { }

        internal static AnswerOption Create(Guid questionId, string content, bool isCorrect) =>
            new() { QuestionId = questionId, Content = content, IsCorrect = isCorrect };
    }
