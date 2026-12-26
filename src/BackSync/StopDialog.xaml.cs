using System.Windows;

namespace BackSync;

/// <summary>Asks before BackSync is stopped (DLG-HOME-01).</summary>
public partial class StopDialog : Window
{
    public StopDialog() => InitializeComponent();

    private void OnStop(object sender, RoutedEventArgs e) => DialogResult = true;
}
