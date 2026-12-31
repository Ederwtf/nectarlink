using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Bisel.Core;
using Bisel.Modules;

namespace Bisel.Shell;

/// <summary>
/// The detailed pill: every registered segment, built into one display's strip (the notch window's or a <see cref="Satellite"/>'s). PillLeft segments first,
/// then PillRight, each by Order. The shell owns the margins; a collapsed segment drops its margin, so nothing needs a wrapper.
/// </summary>
internal sealed class SegmentStrips : IDisposable
{
    static readonly DependencyPropertyDescriptor Visible = DependencyPropertyDescriptor.FromProperty(UIElement.VisibilityProperty, typeof(UIElement));
    readonly Panel _pill;
    readonly WindowsPresentationSettings _presentation;
    readonly List<(SegmentDescriptor D, FrameworkElement View, Border Host)> _segments = [];

    public SegmentStrips(Registry<SegmentDescriptor> segments, WindowsPresentationSettings presentation, Panel pill)
    {
        (_pill, _presentation) = (pill, presentation);
        foreach (var slot in new[] { SegmentSlot.PillLeft, SegmentSlot.PillRight })
            foreach (var d in segments.Items)
                if (d.Slot == slot && SegmentHost.Build(d) is { } view) Add(d, view);
        Sync();
    }

    void Add(SegmentDescriptor d, FrameworkElement view)
    {
        view.Margin = new Thickness(0);
        var host = new Border { Child = view, Tag = d.Id };
        _pill.Children.Add(host);
        _segments.Add((d, view, host));
        // Hooked once per element: no polling. The descriptor keeps a hooked element alive until Dispose.
        Visible.AddValueChanged(view, OnVisible);
    }

    void OnVisible(object? sender, EventArgs e) => Sync();

    /// <summary>Applies every segment's visibility, and the gaps between the visible ones.</summary>
    public void Sync()
    {
        Border? before = null;
        foreach (var (d, view, host) in _segments)
        {
            host.Visibility = (d.Presented is not null || _presentation.SegmentVisible(d.Id)) && view.Visibility == Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
            host.Margin = default;
            if (host.Visibility != Visibility.Visible) continue;
            if (before is not null) host.Margin = new Thickness(12, 0, 0, 0);
            before = host;
        }
    }

    public void Dispose()
    {
        foreach (var (_, view, _) in _segments) Visible.RemoveValueChanged(view, OnVisible);
        _segments.Clear();
    }
}
