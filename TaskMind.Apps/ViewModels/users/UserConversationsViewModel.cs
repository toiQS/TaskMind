using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserConversationsViewModel : ViewModelBase
{
    private UserConversation? _selectedConversation;
    private string _messageText = string.Empty;
    private string _selectedTab = "Messages";

    public UserConversationsViewModel()
    {
        Conversations = UserConversationStore.Conversations;
        _selectedConversation = Conversations.FirstOrDefault();
        SendMessageCommand = new RelayCommand(_ =>
        {
            if (SelectedConversation is null || string.IsNullOrWhiteSpace(MessageText))
                return;
            SelectedConversation.Messages.Add(new("Bạn", MessageText.Trim(), DateTime.Now));
            MessageText = string.Empty;
        }, _ => !string.IsNullOrWhiteSpace(MessageText));
        SelectConversationCommand = new RelayCommand(conversation =>
        {
            if (conversation is UserConversation selected && Conversations.Contains(selected))
                SelectedConversation = selected;
        });
        SelectTabCommand = new RelayCommand(tab =>
        {
            if (tab is string value)
            {
                _selectedTab = value;
                OnPropertyChanged(nameof(IsMessagesSelected));
                OnPropertyChanged(nameof(IsMembersSelected));
            }
        });
    }

    public ObservableCollection<UserConversation> Conversations { get; }
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand SelectTabCommand { get; }
    public RelayCommand SelectConversationCommand { get; }
    public bool IsMessagesSelected => _selectedTab == "Messages";
    public bool IsMembersSelected => _selectedTab == "Members";
    public UserConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
                OnPropertyChanged(nameof(HasSelectedConversation));
        }
    }
    public bool HasSelectedConversation => SelectedConversation is not null;
    public string MessageText
    {
        get => _messageText;
        set => SetProperty(ref _messageText, value);
    }
}
