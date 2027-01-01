using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Bisel.Core;

namespace Bisel.Modules.Notes;

public partial class NoteCard : UserControl
{
    readonly NoteState _s;

    /// <param name="large">It has a tab to itself.</param>
    public NoteCard(NoteState state, bool large = false)
    {
        _s = state;
        DataContext = state;
        InitializeComponent();
        if (large) (Box.FontSize, Hint.FontSize, Box.Padding, Hint.Margin) = (14, 14, new Thickness(12, 9, 12, 9), new Thickness(16, 11, 16, 0));
        _s.PropertyChanged += OnChanged;
        Box.IsKeyboardFocusedChanged += (_, _) => Update();
        Update();
    }

    internal void FocusText() => Box.Focus();

    void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(NoteState.NoteText) or nameof(NoteState.NoteWordsText) or nameof(NoteState.NoteDateText)) Update();
    }

    void Update()
    {
        Hint.Visibility = _s.NoteText.Length == 0 && !Box.IsKeyboardFocused ?Visibility.Visible : Visibility.Collapsed;
        Meta.Text = $"{_s.NoteDateText} · {_s.NoteWordsText}";
    }
}
