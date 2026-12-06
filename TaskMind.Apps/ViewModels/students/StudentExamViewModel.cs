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

public sealed class StudentExamViewModel : ViewModelBase
{
    private string _codeFilePath;
    private string _statusMessage = string.Empty;

    public StudentExamViewModel(StudentExam exam)
    {
        Exam = exam;
        _codeFilePath = exam.CodeFilePath ?? string.Empty;
        BrowseCodeFileCommand = new RelayCommand(_ => BrowseCodeFile());
        SubmitCommand = new RelayCommand(_ => Submit());
    }

    public StudentExam Exam { get; }
    public ObservableCollection<StudentExamQuestion> Questions => Exam.Questions;
    public string CodeFilePath
    {
        get => _codeFilePath;
        set
        {
            if (SetProperty(ref _codeFilePath, value))
            {
                Exam.CodeFilePath = value;
                OnPropertyChanged(nameof(CanSubmit));
            }
        }
    }
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    public bool CanSubmit => Questions.All(question =>
        question.Type == StudentExamQuestionType.Code
            ? !string.IsNullOrWhiteSpace(CodeFilePath) || !string.IsNullOrWhiteSpace(question.Answer)
            : !string.IsNullOrWhiteSpace(question.Answer));
    public RelayCommand BrowseCodeFileCommand { get; }
    public RelayCommand SubmitCommand { get; }
    public event Action? Submitted;

    private void BrowseCodeFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Chọn tệp bài làm lập trình",
            Filter = "Tệp mã nguồn|*.cs;*.py;*.js;*.ts;*.java;*.cpp;*.zip|Tất cả tệp|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog() == true)
            CodeFilePath = dialog.FileName;
    }

    private void Submit()
    {
        if (!CanSubmit)
        {
            StatusMessage = "Vui lòng trả lời tất cả câu hỏi hoặc chọn tệp mã nguồn trước khi nộp.";
            return;
        }

        Exam.Status = "Đã nộp";
        Submitted?.Invoke();
    }
}

