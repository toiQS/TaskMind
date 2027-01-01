using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AssessmentGroups;

    /// <summary>Câu hỏi trong đề thi.</summary>
    public class Question : EntityBase
    {
        public Guid TestPaperId { get; private set; }
        public string Content { get; private set; } = string.Empty;
        public QuestionType Type { get; private set; }
        public decimal Points { get; private set; }
        /// <summary>null là câu chung; có giá trị là câu của một nhánh.</summary>
        public Guid? BranchSkillId { get; internal set; }

        private readonly List<AnswerOption> _options = new();
        public IReadOnlyCollection<AnswerOption> Options => _options.AsReadOnly();

        private Question() { }

        internal static Question Create(Guid testPaperId, string content, QuestionType type, decimal points,
            IReadOnlyCollection<(string Content, bool IsCorrect)>? options)
        {
            var question = new Question { TestPaperId = testPaperId, Content = content, Type = type, Points = points };
            foreach (var option in options ?? Array.Empty<(string, bool)>())
                question._options.Add(AnswerOption.Create(question.Id, option.Content.Trim(), option.IsCorrect));
            return question;
        }
    }
