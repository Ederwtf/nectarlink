using CommunityToolkit.Mvvm.ComponentModel;
using Bisel.Core;
using Bisel.Shell;

namespace Bisel.Modules.Headphones;

public sealed class HeadphonesSettings
{
    public bool ShowConnected { get; set; } = true;
    /// <summary>Off by default on Windows: the case-open peek needs a continuous Bluetooth LE scan, which costs more than the idle limit.</summary>
    public bool ShowCase { get; set; }
    public bool LowBattery { get; set; } = true;
}

/// <summary>One paired headset. UI thread only; the module owns it. Names, addresses and levels are never saved or logged.</summary>
internal sealed class Headset(ulong address)
{
    public static readonly TimeSpan Fresh = TimeSpan.FromMinutes(2);

    public ulong Address { get; } = address;
    public string Name { get; set; } = "";
    public bool Connected { get; set; }
    public int? ProductId { get; set; }
    /// <summary>The OS battery property while connected (generic headsets, and AirPods without a broadcast).</summary>
    public int? OsBattery { get; set; }
    public ProximityBroadcast? Broadcast { get; set; }
    public DateTime BroadcastAt { get; set; }
    public DateTime ConnectedAt { get; set; }
    /// <summary>Low-battery thresholds already shown in this connection (20, 10).</summary>
    public int LowShown { get; set; } = 100;

    public bool IsAirPods => ProductId is int p && ProximityPairing.Models.Contains(p);

    /// <summary>The broadcast while it may still be shown: 2 minutes.</summary>
    public ProximityBroadcast? Live(DateTime now) => IsAirPods && Broadcast is { } b && now - BroadcastAt < Fresh ? b : null;

    /// <summary>The headset's one level: the lower known pod for AirPods (the case never counts), else the OS property. Null when unknown.</summary>
    public int? Battery(DateTime now)
    {
        if (Live(now) is { } b && Min(b.Left.Level, b.Right.Level) is int pods) return pods;
        return Connected ? OsBattery : null;
    }

    /// <summary>Whether the part that sets <see cref="Battery"/> is charging (no low-battery warning then).</summary>
    public bool Charging(DateTime now)
    {
        if (Live(now) is not { } b) return false;
        return (b.Left.Level, b.Right.Level) switch
        {
            (int l, int r) => l <= r ? b.Left.Charging : b.Right.Charging,
            (int, null) => b.Left.Charging,
            (null, int) => b.Right.Charging,
            _ => false,
        };
    }

    static int? Min(int? a, int? b) => a is null ? b : b is null ? a : Math.Min(a.Value, b.Value);
}

/// <summary>One part of an AirPods line on the card: "L 80%", and whether the in-ear dot follows it.</summary>
internal sealed record PartText(string Text, bool InEar);

/// <summary>One ring of the tab: the headset's level, or that of one part ("L", "R", "Case").</summary>
internal sealed record HeadsetLevel(string Part, int Percent, bool Charging, string Name);

/// <summary>A card row, ready to render. Generic: <see cref="Trailing"/> at the end of the name line. AirPods: nothing there, and a second
/// line that is <see cref="Parts"/> or, when no part is known, <see cref="Detail"/> (the OS level, "Connected" or "Not connected").
/// <see cref="AirPods"/> picks the earbud icon.</summary>
internal sealed record HeadsetRow(string Name, string? Trailing, IReadOnlyList<PartText>? Parts, string? Detail = null, bool AirPods = false)
{
    public bool Connected { get; init; }
    /// <summary>What is known of the battery now, for the tab.</summary>
    public IReadOnlyList<HeadsetLevel> Levels { get; init; } = [];

    public bool Equals(HeadsetRow? o) => o is not null && Name == o.Name && Trailing == o.Trailing && Detail == o.Detail && AirPods == o.AirPods && Connected == o.Connected && Levels.SequenceEqual(o.Levels) &&
        (Parts is null ? o.Parts is null : o.Parts is not null && Parts.SequenceEqual(o.Parts));
    public override int GetHashCode() => HashCode.Combine(Name, Trailing, Detail, AirPods);
}

internal enum HeadphonesStatus { Loading, NonePaired, BluetoothOff, Rows }

internal sealed partial class HeadphonesState : ObservableObject
{
    [ObservableProperty] HeadphonesStatus _status = HeadphonesStatus.Loading;
    [ObservableProperty] IReadOnlyList<HeadsetRow> _rows = [];
    /// <summary>An AirPods is paired: the case row in Settings shows.</summary>
    [ObservableProperty] bool _airPodsPaired;

    public void SetRows(IReadOnlyList<HeadsetRow> rows)
    {
        if (!rows.SequenceEqual(Rows)) Rows = rows;
    }
}

/// <summary>The feature's text, in the shared wording. "--" is not translated.</summary>
internal static class HeadphonesText
{
    public const string Unknown = "--", Charging = "⚡";

    public static string Level(int? level) => level is int v ? L.T("headphones.level", v) : Unknown;

    static string Part(Part p) => (p.Charging && p.Level is not null ? Charging : "") + Level(p.Level);

    /// <summary>The card's AirPods line: every part, unknown ones as "--", or null when no part is known. The in-ear dot follows a known level only.</summary>
    public static IReadOnlyList<PartText>? CardParts(ProximityBroadcast b) => b.Left.Level is null && b.Right.Level is null && b.Case.Level is null ? null :
    [
        new(L.T("headphones.part.left", Part(b.Left)), b.LeftInEar && b.Left.Level is not null),
        new(L.T("headphones.part.right", Part(b.Right)), b.RightInEar && b.Right.Level is not null),
        new(L.T("headphones.part.case", Part(b.Case)), false),
    ];

    /// <summary>"L 80% · R 70% · Case ⚡40%" with unknown parts left out; empty when every part is unknown.</summary>
    public static string PeekParts(ProximityBroadcast b)
    {
        var parts = new List<string>(3);
        if (b.Left.Level is not null) parts.Add(L.T("headphones.part.left", Part(b.Left)));
        if (b.Right.Level is not null) parts.Add(L.T("headphones.part.right", Part(b.Right)));
        if (b.Case.Level is not null) parts.Add(L.T("headphones.part.case", Part(b.Case)));
        return string.Join(" · ", parts);
    }

    /// <summary>Windows shows one line: leading and trailing joined by " · ", or just the name when there is no trailing text.</summary>
    public static string Line(string name, string trailing) => trailing.Length == 0 ? name : $"{name} · {trailing}";

    /// <summary>The connected peek's trailing place: a ring with the headset's level (the lower pod for AirPods), else "Connected", or nothing
    /// once it disconnected.</summary>
    public static (string Text, PeekGauge? Gauge) ConnectedTrailing(Headset h, DateTime now) => h.Battery(now) is int level
        ? ("", new PeekGauge(level, h.Charging(now), h.Charging(now)
            ? L.T("headphones.battery-level-charging", Level(level))
            : L.T("headphones.battery-level", Level(level))))
        : (h.Connected ? L.T("headphones.connected") : "", null);

    /// <summary>The case-open peek's trailing text: the parts, else the level or "Connected" until the first broadcast.</summary>
    public static string CaseTrailing(Headset h, DateTime now)
    {
        if (h.Live(now) is { } b && PeekParts(b) is { Length: > 0 } parts) return parts;
        if (h.IsAirPods && h.Live(now) is not null && !h.Connected) return "";
        return h.Battery(now) is int level ? Level(level) : h.Connected ? L.T("headphones.connected") : "";
    }

    /// <summary>The rings: one for each known part of an AirPods, else one for the whole.</summary>
    static IReadOnlyList<HeadsetLevel> Levels(Headset h, DateTime now)
    {
        HeadsetLevel One(string part, int level, bool charging) =>
            new(part, level, charging, $"{part} {L.T(charging ? "headphones.battery-level-charging" : "headphones.battery-level", Level(level))}".Trim());
        if (h.Live(now) is { } b)
        {
            var parts = new[] { ("headphones.part.left", b.Left), ("headphones.part.right", b.Right), ("headphones.part.case", b.Case) }
                .Where(p => p.Item2.Level is not null).Select(p => One(L.T(p.Item1, "").Trim(), p.Item2.Level!.Value, p.Item2.Charging)).ToList();
            if (parts.Count > 0) return parts;
        }
        return h.Battery(now) is int level ? [One("", level, h.Charging(now))] : [];
    }

    public static HeadsetRow Row(Headset h, DateTime now) => Text(h, now) with { Connected = h.Connected, Levels = Levels(h, now) };

    static HeadsetRow Text(Headset h, DateTime now)
    {
        if (h.IsAirPods)
            return h.Live(now) is { } b && CardParts(b) is { } parts ? new(h.Name, null, parts, AirPods: true)
                : new(h.Name, null, null, !h.Connected ? L.T("headphones.not-connected")
                    : h.OsBattery is int level ? Level(level) : L.T("headphones.connected"), AirPods: true);
        return new(h.Name, h.Connected ? Level(h.OsBattery) : L.T("headphones.not-connected"), null);
    }
}
