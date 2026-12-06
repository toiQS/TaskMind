using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class ConversationParticipantOption : ViewModelBase
{
    private bool _isSelected;
    private readonly Action<ConversationParticipantOption> _selectionChanged;

    public ConversationParticipantOption(
        ConversationMember member,
        Action<ConversationParticipantOption> selectionChanged)
    {
        Member = member;
        _selectionChanged = selectionChanged;
    }

    public ConversationMember Member { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                _selectionChanged(this);
        }
    }
}
