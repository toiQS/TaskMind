using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AdminAssessmentQuestion(
    string Type,
    string Prompt,
    string Options,
    decimal Points,
    string CorrectAnswer = "")
{
    public string CorrectAnswerLabel => string.IsNullOrWhiteSpace(CorrectAnswer)
        ? "Chấm thủ công"
        : $"Đáp án: {CorrectAnswer}";
}

