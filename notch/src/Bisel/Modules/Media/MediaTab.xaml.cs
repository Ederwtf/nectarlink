using System.Windows.Controls;
using Bisel.Shell;

namespace Bisel.Modules.Media;

public partial class MediaTab : UserControl
{
    public MediaTab(MediaState m, IShell shell)
    {
        DataContext = m;
        InitializeComponent();
        MediaViews.WirePicker(Picker, m);
        MediaViews.WireStates(m, Live, Empty, MediaViews.Nothing(false), MediaViews.Unavailable(false));
        Seek.SeekRequested += f => m.Seek(f);
    }
}
