using System.Text.Json;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bisel.Core;

public enum ThemeChoice { System, Dark, Light }

/// <summary>What opens the panel from the pill: resting the pointer on it (with <see cref="GeneralSettings.HoverDwellMs"/>) or a click.</summary>
public enum PanelOpenTrigger { Hover, Click }

/// <summary>Where a moved pill stays: one spot whatever app is in front, or a spot per app.</summary>
public enum NotchPositionMode { Everywhere, PerApp }

/// <summary>What the notch is made of. Melt: black like the screen's edge while it rests, glass once it is open. Black: always black. Glass: always glass.</summary>
public enum NotchMaterial { Melt, Black, Glass }

/// <summary>Notch: it grows out of the screen's upper edge. Island: it floats a little under it.</summary>
public enum NotchForm { Notch, Island }

/// <summary>Minimal: only what is going on right now. Detailed: every segment the user did not hide.</summary>
public enum PillStyle { Minimal, Detailed }

/// <summary>Shell settings (general.json). Live object: bind to it, mutate it; the shell persists changes automatically.</summary>
public sealed partial class GeneralSettings : ObservableObject
{
    /// <summary>Index into <c>Monitors.List()</c> (primary is always 0).</summary>
    [ObservableProperty] int _monitorIndex;
    /// <summary>Every display shows the pill.</summary>
    [ObservableProperty] bool _allDisplays;
    [ObservableProperty] int _hoverDwellMs = 120;
    [ObservableProperty] int _leaveDelayMs = 400;
    /// <summary>Click: only a click on the pill opens the panel, with the keyboard; the pointer leaving never closes it.</summary>
    [ObservableProperty] PanelOpenTrigger _openOn = PanelOpenTrigger.Hover;
    [ObservableProperty] bool _pinned;
    // Only the defaults of the "toggle" and "gamemode" shortcuts now (a value saved here before hotkeys.json existed still counts).
    [ObservableProperty] string _toggleHotkey = "Ctrl+Alt+N";
    [ObservableProperty] string _gameModeHotkey = "Ctrl+Alt+G";
    /// <summary>A color, or empty for the one chosen in Windows.</summary>
    [ObservableProperty] string _accentColor = "#0A84FF";
    [ObservableProperty] ThemeChoice _theme = ThemeChoice.System;

    // ---------- how the notch looks ----------

    [ObservableProperty] [property: JsonConverter(typeof(LenientEnum<NotchMaterial>))] NotchMaterial _material = NotchMaterial.Melt;
    [ObservableProperty] [property: JsonConverter(typeof(LenientEnum<NotchForm>))] NotchForm _form = NotchForm.Notch;
    [ObservableProperty] [property: JsonConverter(typeof(LenientEnum<PillStyle>))] PillStyle _pillStyle = PillStyle.Minimal;
    /// <summary>0: the clearest glass text stays readable on. 100: tinted almost black.</summary>
    [ObservableProperty] int _glassTint = 35;
    /// <summary>The glass turns light, and its text dark, over a light background. Off: it is always dark.</summary>
    [ObservableProperty] bool _adaptiveGlass;
    /// <summary>Glass for a weak graphics chip: a smaller copy, fewer looks at it, fewer pictures.</summary>
    [ObservableProperty] bool _ecoGlass;

    /// <summary>The five bars beside what plays move with its sound.</summary>
    [ObservableProperty] bool _soundBars = true;
    [ObservableProperty] bool _reduceMotion;
    [ObservableProperty] bool _startWithWindows;
    /// <summary>General, Hide from screen sharing: the notch's windows are left out of screen capture.</summary>
    [ObservableProperty] bool _hideFromCapture;
    [ObservableProperty] string _lastTab = "home";
    /// <summary>Interface language code; "" follows the Windows display language. Applies on restart.</summary>
    [ObservableProperty] string _language = "";

    /// <summary>Ids of modules the user turned off (Settings, Features). They are never created; a change applies on restart.</summary>
    public List<string> DisabledModules { get; set; } = new();
    /// <summary>Explicit local opt-ins for default-off modules.</summary>
    [ObservableProperty] List<string> _localEnabledModules = new();

    /// <summary>Card ids in display order, including hidden ones (hidden cards keep their slot).</summary>
    public List<string> CardOrder { get; set; } = new();

    /// <summary>Tab ids in strip order (Edit mode). Tabs not listed follow in their default order; ids of tabs that are gone keep their slot.</summary>
    public List<string> TabOrder { get; set; } = new();

    /// <summary>Where the notch sits while an app is in front: process name ("chrome.exe") to DIPs from the monitor center
    /// (+-10000 means flush with that edge). Missing means centered. Saved by NotchNudge, not through PropertyChanged.</summary>
    public Dictionary<string, double> NotchSpots { get; set; } = new();

    /// <summary>Settings, General, Notch position. Null only until startup decides it (<see cref="NotchPlacement.Resolve"/>).</summary>
    [ObservableProperty] NotchPositionMode? _notchPosition;

    /// <summary>Settings, General, Make room for tabs: the pill slides off or tucks away from the tabs of the window in front.</summary>
    [ObservableProperty] bool _makeRoomForTabs = true;
    /// <summary>Settings, General, Shrink to a thin line: the collapsed pill always rests as the tucked line. Make room for tabs has nothing to do then.</summary>
    [ObservableProperty] bool _thinLine;

    /// <summary>The one spot used with <see cref="NotchPositionMode.Everywhere"/>, stored like a <see cref="NotchSpots"/> value. Saved by NotchNudge.</summary>
    public double NotchX { get; set; }

    /// <summary>The one-time "Each app keeps its own pill spot" peek was shown, or the user changed Notch position. Saved by NotchNudge.</summary>
    public bool NotchSpotHintShown { get; set; }

    /// <summary>Explicit visibility overrides by card id; missing means the descriptor default.</summary>
    public Dictionary<string, bool> CardVisible { get; set; } = new();

    /// <summary>Home card size names by id. Unknown or unsupported sizes fall back to the descriptor default.</summary>
    public Dictionary<string, string> CardSizes { get; set; } = new();
}

/// <summary>An enum by its name. A value this version does not know (a newer one wrote it, or a person) is the default, and the rest of the file still counts.</summary>
public sealed class LenientEnum<T> : JsonConverter<T> where T : struct, Enum
{
    public override T Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String) return Enum.TryParse<T>(reader.GetString(), true, out var v) && Enum.IsDefined(v) ? v : default;
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var n) && Enum.IsDefined(typeof(T), n)) return (T)Enum.ToObject(typeof(T), n);
        reader.Skip();
        return default;
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());
}
