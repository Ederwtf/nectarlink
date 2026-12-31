using CommunityToolkit.Mvvm.ComponentModel;

namespace Bisel.Modules.Notes;

public enum NoteStatus { Saved, Editing, Failed }

/// <summary>Note state. Only touch on the UI thread; NoteStore posts results through the bus.</summary>
public sealed partial class NoteState : ObservableObject
{
    [ObservableProperty] string _noteText = "";
    [ObservableProperty] string _noteWordsText = Bisel.Core.L.P("note.words", 0);
    [ObservableProperty] string _noteDateText = "";
    [ObservableProperty] NoteStatus _noteStatus = NoteStatus.Saved;
}
