using System.Windows;
using System.Windows.Controls;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Loads the settings of another computer from a drive (DLG-SET-01).</summary>
public partial class LoadSettingsDialog : Window
{
    public LoadSettingsDialog(LoadSettingsViewModel load)
    {
        InitializeComponent();
        DataContext = load;
    }

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);
}
