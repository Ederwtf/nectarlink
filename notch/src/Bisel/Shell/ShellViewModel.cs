using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Bisel.Core;

namespace Bisel.Shell;

/// <summary>DataContext of the notch window. Owned by ShellController.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    public ShellViewModel(GeneralSettings settings, Action openSettings)
    {
        Settings = settings;
        OpenSettingsCommand = new RelayCommand(openSettings);
    }

    public GeneralSettings Settings { get; }
    public IRelayCommand OpenSettingsCommand { get; }

    [ObservableProperty] bool _isHomeSelected = true;
    [ObservableProperty] bool _isEditMode;
    [ObservableProperty] bool _motionEnabled = true;
    /// <summary>The header names the tab that shows, or the one under the pointer; on Home it has the date instead.</summary>
    [ObservableProperty] string _tabTitle = "";
    [ObservableProperty] bool _showsDate = true;
    /// <summary>The header's two lines ("Tuesday", "30 Sep"), read when the panel opens.</summary>
    [ObservableProperty] string _weekdayText = "", _dateText = "";
}
