using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AssessmentGroups;

    /// <summary>Câu trả lời cho một câu hỏi trong lượt làm bài.</summary>
    public class AttemptAnswer : EntityBase
    {
        public Guid AttemptId { get; private set; }
        public Guid QuestionId { get; private set; }
        public List<Guid> SelectedOptionIds { get; private set; } = new();
        public string? Text { get; private set; }
        public string? FileId { get; private set; }
        public string? FileName { get; private set; }
        public decimal? Score { get; private set; }

        private AttemptAnswer() { }

        internal static AttemptAnswer Choice(Guid attemptId, Guid questionId, List<Guid> optionIds) =>
            new() { AttemptId = attemptId, QuestionId = questionId, SelectedOptionIds = optionIds };

        internal static AttemptAnswer Essay(Guid attemptId, Guid questionId, string text) =>
            new() { AttemptId = attemptId, QuestionId = questionId, Text = text };

        internal static AttemptAnswer File(Guid attemptId, Guid questionId, string fileId, string fileName) =>
            new() { AttemptId = attemptId, QuestionId = questionId, FileId = fileId, FileName = fileName };

        internal void SetScore(decimal score) => Score = score;
    }
