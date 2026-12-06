using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed class UserSkillAssessmentQuestion : ViewModelBase
{
    private string? _selectedOption;

    public UserSkillAssessmentQuestion(
        string prompt,
        IEnumerable<UserSkillAssessmentOption> options,
        int correctOptionIndex)
    {
        Prompt = prompt;
        Options = new(options);
        CorrectOptionIndex = correctOptionIndex;
    }

    public string Prompt { get; }
    public ObservableCollection<UserSkillAssessmentOption> Options { get; }
    public int CorrectOptionIndex { get; }
    public string? SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (SetProperty(ref _selectedOption, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }
}

