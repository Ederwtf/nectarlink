using Bisel.Theme;

namespace Bisel.Modules.Notes;

/// <summary>A personal note in its own tab, and as a card, saved to note.txt. Nothing runs on a cadence.</summary>
public sealed class NoteModule : INotchModule
{
    public void Initialize(ModuleContext ctx)
    {
        var s = new NoteState();
        var note = new NoteStore(ctx, s);

        ctx.Cards.Register(new CardDescriptor("note", Bisel.Core.L.T("note.name"), 45, () => new NoteCard(s), DefaultVisible: false));
        ctx.Tabs.Register(new TabDescriptor("note", Bisel.Core.L.T("note.name"), Glyphs.Note, 58, () => new NoteTab(s)));

        ctx.Search.Register(new SearchSource("note", Bisel.Core.L.T("note.name"), Glyphs.Note, 30, q => s.NoteText.Split('\n')
            .Where(l => l.Contains(q, StringComparison.OrdinalIgnoreCase))
            .Select(l => new SearchHit(SearchHit.Snippet(l, q), "", () => ctx.Shell.SelectTab("note")))));

        note.Start();
    }
}
