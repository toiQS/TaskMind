using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserProjectRequirementDraftViewModel : ViewModelBase
{
    private string _title;
    private int _weight;
    private bool _isCompleted;

    public UserProjectRequirementDraftViewModel(Guid id, string title, int weight, bool isCompleted)
    {
        Id = id;
        _title = title;
        _weight = weight;
        _isCompleted = isCompleted;
    }

    public Guid Id { get; }
    public IReadOnlyList<int> WeightOptions { get; } = Enumerable.Range(1, 10).ToArray();

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public int Weight
    {
        get => _weight;
        set
        {
            if (value is < 1 or > 10)
                throw new ArgumentOutOfRangeException(nameof(value), "Trọng số yêu cầu phải từ 1 đến 10 điểm.");
            SetProperty(ref _weight, value);
        }
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetProperty(ref _isCompleted, value);
    }
}
