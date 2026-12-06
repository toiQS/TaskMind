using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Students;

public sealed class StudentExamQuestion(
    string prompt,
    StudentExamQuestionType type,
    IEnumerable<string>? options = null) : ViewModelBase
{
    private string _answer = string.Empty;

    public string Prompt { get; } = prompt;
    public StudentExamQuestionType Type { get; } = type;
    public ObservableCollection<string> Options { get; } = new(options ?? Array.Empty<string>());
    public string Answer
    {
        get => _answer;
        set => SetProperty(ref _answer, value);
    }
    public bool IsTrueFalse => Type == StudentExamQuestionType.TrueFalse;
    public bool IsEssay => Type == StudentExamQuestionType.Essay;
    public bool IsCode => Type == StudentExamQuestionType.Code;
}

