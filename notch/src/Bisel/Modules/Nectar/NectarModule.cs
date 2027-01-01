using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Bisel.Core;
using Bisel.Shell;
using Bisel.Theme;

namespace Bisel.Modules.Nectar;

/// <summary>nectar.json</summary>
internal sealed class NectarSettings
{
    public bool LowBattery { get; set; } = true;
}

/// <summary>
/// The phone, through NectarLink on this PC: its battery, finding it, and sending it files, text and the clipboard. One request waits at NectarLink and is
/// answered when something changes, or every 20 seconds: nothing is polled. While NectarLink is closed it is looked for every half minute, and when the panel opens.
/// <para>What the card shows of the link: connection, battery and ringing (<c>GET /v1/widget</c>).</para>
/// <para>TODO(nectarlink): transfers under way. The local API takes files (<c>POST /v1/send</c>) but has no answer that follows them while they run (<c>GET /v1/timeline</c> lists the finished ones); with one, the drop beside the
/// pill can show their progress. TODO(nectarlink): the phone's notifications. <c>GET /v1/notifications</c> exists, only while "Notifications and messages" is on in
/// NectarLink; Windows already shows them, and the Notifications tab reads them there.</para>
/// </summary>
internal sealed class NectarModule : INotchModule, ICadenceAware
{
    public const string Icon = "\uE8EA", RingIcon = "\uE877";

    readonly NectarState _s = new();
    readonly NectarClient _client = new();
    readonly NectarBattery _battery = new();
    readonly PillState _ringing = new("phone-ringing", "nectar.pill", RingIcon);
    readonly CancellationTokenSource _stop = new();
    readonly SemaphoreSlim _look = new(0, 1);
    DispatcherTimer? _quiet;
    NectarSettings _set = new();
    ModuleContext _ctx = null!;

    internal NectarSettings Settings => _set;
    internal NectarState State => _s;

    public void Initialize(ModuleContext ctx)
    {
        _ctx = ctx;
        _set = ctx.Settings.Get<NectarSettings>("nectar");
        ctx.Cards.Register(new CardDescriptor("nectar", L.T("nectar.phone"), 10, () => new NectarCard(this)));
        ctx.Tabs.Register(new TabDescriptor("nectar", L.T("nectar.phone"), Icon, 7, () => new NectarTab(this)));
        ctx.SettingsSections.Register(new SettingsSectionDescriptor("nectar", L.T("nectar.phone"), Icon, 25, () => NectarSection.Create(this)));
        ctx.States.Register(_ringing);
        ctx.Drops.Register(new DropSourceDescriptor("nectar", L.T("nectar.phone"), Icon, 5, Targets));
        if (ctx.Settings.ReadOnly) { Seed(); return; } // snapshot run: demo data, no requests
        Application.Current.Exit += (_, _) => { _stop.Cancel(); _client.Dispose(); };
        _ = Task.Run(Follow);
    }

    public void SetCadence(Cadence cadence)
    {
        if (cadence == Cadence.Fast && _s.Status is NectarStatus.Closed or NectarStatus.Looking) Look();
    }

    /// <summary>Looks for NectarLink now instead of at the end of the wait.</summary>
    void Look() { if (_look.CurrentCount == 0) try { _look.Release(); } catch (SemaphoreFullException) { } }

    async Task Follow()
    {
        string? since = null;
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                var now = await _client.Widget(since, _stop.Token);
                since = now.Revision.Length > 0 && now.Ready ? now.Revision : null;
                _ctx.Bus.Run(() => Apply(now));
                if (since is null) await Task.Delay(2000, _stop.Token); // it is still starting
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested) { return; }
            catch (ObjectDisposedException) { return; }
            catch (Exception ex) when (ex is HttpRequestException or NectarException or OperationCanceledException or JsonException or InvalidOperationException or IOException)
            {
                since = null;
                _ctx.Bus.Run(() => Apply(null));
                try { await _look.WaitAsync(TimeSpan.FromSeconds(30), _stop.Token); }
                catch (OperationCanceledException) { return; }
            }
        }
    }

    /// <summary>UI thread. Null: NectarLink does not answer.</summary>
    internal void Apply(NectarAnswer? answer)
    {
        _s.Phones = answer?.Phones ?? [];
        // The one chosen in the tab stays, even while it is out of reach.
        _s.Phone = _s.Phones.FirstOrDefault(p => p.Id == _chosen) ?? Best(_s.Phones, _s.Phone?.Id);
        _s.Status = answer is null ? NectarStatus.Closed : _s.Phones.Count > 0 ? NectarStatus.Ready : answer.Ready ? NectarStatus.NoPhone : NectarStatus.Looking;
        var ringing = _s.Phones.FirstOrDefault(p => p.Ringing);
        _ringing.Set(ringing is not null, ringing?.Name ?? "");
        _ctx.Phones.Set(_s.Phones.Select(p => new Phone(p.Id, p.Name, p.Online, files => Do(c => c.SendFiles(p.Id, files), L.T("nectar.sending-to", p.Name)), text => Do(c => c.SendText(p.Id, text), L.T("nectar.sent-to", p.Name)))));
        foreach (var p in _s.Phones)
            if (_battery.Next(p) is { } level && _set.LowBattery)
                _ctx.Shell.Peek(new PeekContent(Icon, p.Name, level <= 10 ? "DangerBrush" : "WarningBrush", new PeekGauge(level, false, L.T("nectar.battery-of", p.Name, level))));
    }

    /// <summary>One that is online; of those the one shown already, so that two phones do not take turns.</summary>
    internal static NectarPhone? Best(IReadOnlyList<NectarPhone> phones, string? shown) =>
        phones.OrderByDescending(p => p.Online).ThenByDescending(p => p.Id == shown).FirstOrDefault();

    string? _chosen;

    /// <summary>With more than one phone: shows the next one, until Bisel closes.</summary>
    internal void ShowNext()
    {
        if (_s.Phones.Count == 0) return;
        var at = _s.Phones.ToList().FindIndex(p => p.Id == _s.Phone?.Id);
        _s.Phone = _s.Phones[(at + 1) % _s.Phones.Count];
        _chosen = _s.Phone.Id;
    }

    internal void Ring(NectarPhone p) => Do(c => c.Ask(p.Ringing ? "stop_ring" : "ring", p.Id), "");
    internal void SendClipboard(NectarPhone p) => Do(c => c.Ask("send_clipboard", p.Id), L.T("nectar.clipboard-sent"));
    internal void OpenNectar() => Do(c => c.Ask("open", null), "");
    internal void Send(NectarPhone p, string[] files) => _ctx.Phones.Items.FirstOrDefault(x => x.Id == p.Id)?.SendFiles(files);
    internal Task<bool> SendText(NectarPhone p, string text) => Ask(c => c.SendText(p.Id, text), L.T("nectar.sent-to", p.Name));

    /// <summary>Asks which files, and sends them.</summary>
    internal void Choose(NectarPhone p)
    {
        var dialog = new OpenFileDialog { Multiselect = true, Title = L.T("nectar.send-to", p.Name) };
        bool ok;
        using (_ctx.Shell.HoldOpen()) ok = dialog.ShowDialog() == true;
        if (ok) Send(p, dialog.FileNames);
    }

    internal void OpenSettings() => _ctx.Shell.OpenSettings("nectar");
    internal void Save() => _ctx.Settings.Save("nectar", _set);

    void Do(Func<NectarClient, Task> ask, string done) => _ = Ask(ask, done);

    /// <summary>Whether NectarLink took it. What went wrong is said where the phone is shown.</summary>
    async Task<bool> Ask(Func<NectarClient, Task> ask, string done)
    {
        if (_ctx.Settings.ReadOnly) return false;
        try { await Task.Run(() => ask(_client)); Say(done); return true; }
        catch (Exception ex)
        {
            Log.Warn("NectarLink did not take a request", ex);
            Say(L.T((ex as NectarException)?.Code switch
            {
                "offline" or "no_device" or "unknown_device" => "nectar.failed.offline",
                "denied" or "not_allowed" => "nectar.failed.denied",
                _ => "nectar.failed",
            }), failed: true);
            return false;
        }
    }

    void Say(string what, bool failed = false)
    {
        if (what.Length == 0) return;
        _s.Said = what;
        // With the panel closed (files dropped on the pill) the pill says it.
        _ctx.Shell.Peek(Icon, what, failed ? "WarningBrush" : "TextPrimaryBrush", 2600);
        if (_quiet is null)
        {
            _quiet = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(4) };
            _quiet.Tick += (_, _) => { _quiet.Stop(); _s.Said = ""; };
        }
        _quiet.Stop();
        _quiet.Start();
    }

    IReadOnlyList<DropTarget> Targets(IReadOnlyList<string> files) => _ctx.Phones.Items
        .Select(p => new DropTarget(p.Id, p.Name, Icon, p.SendFiles, p.Online ? L.T("nectar.send-now") : L.T("nectar.offline"), p.Online)).ToArray();

    void Seed()
    {
        Apply(new("demo", true, [new("demo", "Pixel de Ana", true, "lan", 84, true, 35, false, null)]));
        _ctx.Demos.Register(new DemoState("nectar.battery", "nectar-battery", 62, () =>
        {
            var peek = _ctx.Shell.Peek(new PeekContent(Icon, "Pixel de Ana", "WarningBrush", new PeekGauge(18, false, "18%")));
            return () => peek?.Dispose();
        }, View: "peek-phone"));
        _ctx.Demos.Register(new DemoState("nectar.ringing", "nectar-ringing", 63, () =>
        {
            _ringing.Set(true, "Pixel de Ana");
            return () => _ringing.Set(false, "");
        }, View: "peek-ringing"));
    }
}
