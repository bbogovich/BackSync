using System.Windows;
using System.Windows.Controls;

namespace BackSync;

/// <summary>"History": what happened, and what happened to a file (SCR-HIST-01).</summary>
public partial class HistoryView : UserControl
{
    public HistoryView() => InitializeComponent();

    private void OnFocusLoaded(object sender, RoutedEventArgs e) => ((UIElement)sender).Focus();

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);
}
