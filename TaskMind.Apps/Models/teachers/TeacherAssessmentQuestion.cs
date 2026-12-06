using System.Collections.ObjectModel;
using System.ComponentModel;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Teachers;

public sealed record TeacherAssessmentQuestion(
    string Prompt,
    IReadOnlyList<string> Options,
    decimal Points,
    TeacherAssessmentQuestionType Type = TeacherAssessmentQuestionType.MultipleChoice,
    string? AnswerKey = null)
{
    public string TypeLabel => Type switch
    {
        TeacherAssessmentQuestionType.MultipleChoice => "Trắc nghiệm",
        TeacherAssessmentQuestionType.TrueFalse => "Đúng / Sai",
        TeacherAssessmentQuestionType.Essay => "Tự luận",
        TeacherAssessmentQuestionType.Code => "Tệp mã nguồn",
        _ => throw new ArgumentOutOfRangeException(nameof(Type), Type, "Loại câu hỏi không được hỗ trợ.")
    };
}

