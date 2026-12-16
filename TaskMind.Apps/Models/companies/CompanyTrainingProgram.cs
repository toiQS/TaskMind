using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Companies;

public sealed class CompanyTrainingProgram : ViewModelBase
{
    private string _status;
    private int? _sequenceNumber;
    private string _reviewNote;
    private string? _targetNewHire;
    private string _selectedNewHire = string.Empty;

    public CompanyTrainingProgram(
        Guid id,
        string title,
        string topic,
        string requirements,
        string creatorName,
        string createdAt,
        string? targetNewHire,
        IReadOnlyList<string> projectNames,
        string status,
        int? sequenceNumber = null,
        string reviewNote = "",
        IEnumerable<CompanyTrainingTask>? steps = null)
    {
        Id = id;
        Title = title;
        Topic = topic;
        Requirements = requirements;
        CreatorName = creatorName;
        CreatedAt = createdAt;
        _targetNewHire = targetNewHire;
        ProjectNames = projectNames;
        _status = status;
        _sequenceNumber = sequenceNumber;
        _reviewNote = reviewNote;
        Steps = new ObservableCollection<CompanyTrainingTask>(steps ?? []);
        Steps.CollectionChanged += OnStepsCollectionChanged;
        foreach (var step in Steps)
            step.PropertyChanged += OnStepPropertyChanged;
    }

    public Guid Id { get; }
    public string Title { get; }
    public string Topic { get; }
    public string Requirements { get; }
    public string CreatorName { get; }
    public string CreatedAt { get; }
    public string? TargetNewHire
    {
        get => _targetNewHire;
        private set
        {
            if (SetProperty(ref _targetNewHire, value))
            {
                OnPropertyChanged(nameof(AssignmentLabel));
                OnPropertyChanged(nameof(IsAssigned));
                OnPropertyChanged(nameof(IsAwaitingAssignment));
            }
        }
    }
    public string AssignmentLabel => TargetNewHire ?? "Chưa giao";
    public string SelectedNewHire
    {
        get => _selectedNewHire;
        set => SetProperty(ref _selectedNewHire, value);
    }
    public IReadOnlyList<string> ProjectNames { get; }
    public string ProjectSummary => string.Join(", ", ProjectNames);
    public ObservableCollection<CompanyTrainingTask> Steps { get; }
    public int CompletedStepCount => Steps.Count(step => step.IsCompleted);
    public int ProgressPercent => Steps.Count == 0 ? 0 : CompletedStepCount * 100 / Steps.Count;
    public bool IsComplete => Steps.Count > 0 && CompletedStepCount == Steps.Count;
    public bool IsAssigned => SequenceNumber.HasValue && !string.IsNullOrWhiteSpace(TargetNewHire);
    public bool IsAwaitingAssignment => SequenceNumber.HasValue && !IsAssigned;
    public bool IsApproved => SequenceNumber.HasValue;
    public string SequenceLabel => SequenceNumber.HasValue
        ? $"Mã chương trình: #{SequenceNumber.Value:00}"
        : string.Empty;

    public string Status
    {
        get => _status;
        private set
        {
            if (SetProperty(ref _status, value))
                OnPropertyChanged(nameof(IsPendingReview));
        }
    }

    public bool IsPendingReview => Status == "Chờ duyệt";

    public int? SequenceNumber
    {
        get => _sequenceNumber;
        private set
        {
            if (SetProperty(ref _sequenceNumber, value))
            {
                OnPropertyChanged(nameof(IsApproved));
                OnPropertyChanged(nameof(IsAssigned));
                OnPropertyChanged(nameof(IsAwaitingAssignment));
                OnPropertyChanged(nameof(SequenceLabel));
            }
        }
    }

    public string ReviewNote
    {
        get => _reviewNote;
        private set
        {
            if (SetProperty(ref _reviewNote, value))
                OnPropertyChanged(nameof(HasReviewNote));
        }
    }

    public bool HasReviewNote => !string.IsNullOrWhiteSpace(ReviewNote);

    public void Approve(int sequenceNumber)
    {
        if (!IsPendingReview)
            throw new InvalidOperationException("Chỉ chương trình đang chờ duyệt mới có thể được duyệt.");
        if (sequenceNumber <= 0)
            throw new ArgumentOutOfRangeException(nameof(sequenceNumber));

        SequenceNumber = sequenceNumber;
        ReviewNote = string.Empty;
        Status = "Đã duyệt · Chưa giao";
    }

    public void AssignToNewHire(string newHire)
    {
        if (!IsApproved || IsAssigned)
            throw new InvalidOperationException("Chỉ chương trình đã duyệt và chưa giao mới có thể được phân công.");
        ArgumentException.ThrowIfNullOrWhiteSpace(newHire);

        TargetNewHire = newHire;
        Status = "Đã duyệt · Đã giao";
    }

    private void OnStepsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.OldItems is not null)
            foreach (CompanyTrainingTask step in args.OldItems)
                step.PropertyChanged -= OnStepPropertyChanged;
        if (args.NewItems is not null)
            foreach (CompanyTrainingTask step in args.NewItems)
                step.PropertyChanged += OnStepPropertyChanged;
        NotifyProgressChanged();
    }

    private void OnStepPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(CompanyTrainingTask.IsCompleted))
            NotifyProgressChanged();
    }

    private void NotifyProgressChanged()
    {
        OnPropertyChanged(nameof(CompletedStepCount));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(IsComplete));
    }

    public void Reject(string reviewNote)
    {
        if (!IsPendingReview)
            throw new InvalidOperationException("Chỉ chương trình đang chờ duyệt mới có thể bị từ chối.");
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewNote);

        ReviewNote = reviewNote;
        Status = "Không duyệt";
    }
}
