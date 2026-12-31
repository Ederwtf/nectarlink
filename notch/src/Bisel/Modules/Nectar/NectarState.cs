using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bisel.Modules.Nectar;

/// <summary>A paired phone as NectarLink reports it. Its name was written by somebody else: only ever plain text.</summary>
internal sealed record NectarPhone(string Id, string Name, bool Online, string Link, int? Battery, bool Charging, int? FullInMinutes, bool Ringing, DateTimeOffset? LastSeen);

/// <summary>One answer of <c>GET /v1/widget</c>.</summary>
internal sealed record NectarAnswer(string Revision, bool Ready, IReadOnlyList<NectarPhone> Phones)
{
    public static NectarAnswer Parse(byte[] json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var phones = new List<NectarPhone>();
        if (root.TryGetProperty("devices", out var devices) && devices.ValueKind == JsonValueKind.Array)
            foreach (var d in devices.EnumerateArray())
            {
                if (Text(d, "id") is not { Length: > 0 } id) continue;
                var battery = d.TryGetProperty("battery", out var b) && b.ValueKind == JsonValueKind.Object ? b : (JsonElement?)null;
                phones.Add(new(id, Plain(Text(d, "name")) is { Length: > 0 } name ? name : "?", Yes(d, "online"), Text(d, "link") ?? "",
                    battery is { } x && Number(x, "level") is >= 0 and <= 100 and var level ? (int)level : null, battery is { } y && Yes(y, "charging"),
                    battery is { } z && Number(z, "fullInMinutes") is > 0 and < 6000 and var left ? (int)left : null, Yes(d, "ringing"),
                    Number(d, "lastSeen") is > 0 and < 253402300799 and var at ? DateTimeOffset.FromUnixTimeSeconds((long)at) : null));
            }
        return new(Text(root, "revision") ?? "", !root.TryGetProperty("devicesReady", out var ready) || ready.ValueKind != JsonValueKind.False, phones);
    }

    /// <summary>One line, no control characters, not longer than a name needs to be.</summary>
    static string Plain(string? s) => s is null ? "" : new string(s.Where(c => !char.IsControl(c)).Take(80).ToArray()).Trim();
    static string? Text(JsonElement e, string name) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool Yes(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
    static double? Number(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var n) ? n : null;
}

internal enum NectarStatus
{
    /// <summary>Not asked yet.</summary>
    Looking,
    /// <summary>NectarLink is not running, or its local API is off.</summary>
    Closed,
    /// <summary>It answers, and no phone is paired.</summary>
    NoPhone,
    Ready,
}

/// <summary>What the views show. The Nectar module writes it on the UI thread.</summary>
internal sealed partial class NectarState : ObservableObject
{
    [ObservableProperty] NectarStatus _status;
    [ObservableProperty] IReadOnlyList<NectarPhone> _phones = [];
    /// <summary>The phone the card is about: one that is online before one that is not.</summary>
    [ObservableProperty] NectarPhone? _phone;
    /// <summary>How the last thing the user asked for went. Empty again after a moment.</summary>
    [ObservableProperty] string _said = "";
}

/// <summary>When a phone's battery is worth a word: once at 20 % and once at 10 %, on the way down and not on a charger.</summary>
internal sealed class NectarBattery
{
    readonly Dictionary<string, int> _said = [];

    /// <summary>The level to warn about, or null.</summary>
    public int? Next(NectarPhone p)
    {
        if (p.Battery is not { } level) return null;
        var known = _said.TryGetValue(p.Id, out var last);
        var mark = level <= 10 ? 10 : level <= 20 ? 20 : 100;
        if (p.Charging || level > 22) mark = 100;
        else if (mark == 100) mark = known ? last : 100; // a little over 20 again is no new start
        _said[p.Id] = mark;
        // The first reading is where things stand, not something that happened.
        return known && mark < last ? level : null;
    }
}
