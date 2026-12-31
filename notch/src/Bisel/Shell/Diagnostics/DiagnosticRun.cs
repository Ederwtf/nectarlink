using Bisel.Core;
using Bisel.Modules;

namespace Bisel.Shell.Diagnostics;

/// <summary>What App hands a diagnostic run: the live shell (as the snapshot scene), its registries and modules.</summary>
internal sealed record DiagnosticHost(SnapshotScene Scene, GeneralSettings Settings, SettingsStore Store, Shortcuts Shortcuts, CardLayout Layout,
    Registry<CardDescriptor> Cards, Registry<SettingsSectionDescriptor> Sections, Registry<SegmentDescriptor> Segments, Registry<SearchSource> Search,
    IReadOnlyList<(string Id, INotchModule Module)> Modules)
{
    public NotchWindow Window => Scene.Window;
    public ShellController Shell => Scene.Shell;
    public Registry<TabDescriptor> Tabs => Scene.Tabs;
}
