using System.Windows;
using System.Windows.Controls;

namespace BackSync;

/// <summary>How long changed and deleted files are kept, with the warning about it (DLG-SETUP-03, SCR-TASK-01).</summary>
public partial class KeepDaysView : UserControl
{
    public KeepDaysView() => InitializeComponent();

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);
}
