using System.Windows.Controls;
using Bisel.Theme;

namespace Bisel.Modules.Notes;

/// <summary>The note as large as the panel. Choosing the tab is choosing to write, so it takes the keyboard.</summary>
internal sealed class NoteTab : Grid, IPanelKeyboardInput
{
    readonly NoteCard _note;

    public NoteTab(NoteState state)
    {
        Margin = PanelMetrics.Page;
        _note = new NoteCard(state, large: true);
        Children.Add(TabKit.Surface(_note, 14));
    }

    public void FocusInput() => _note.FocusText();
}
