using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BackSync.Presentation;

namespace BackSync;

/// <summary>"Get files back": from a checkpoint, a drive of another computer or "Recently removed" (SCR-REST-01).</summary>
public partial class RestoreView : UserControl
{
    public RestoreView() => InitializeComponent();

    private void OnFocusLoaded(object sender, RoutedEventArgs e) => ((UIElement)sender).Focus();

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);

    /// <summary>The space bar ticks the file of the row (A1).</summary>
    private void OnListKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && e.OriginalSource is ListViewItem { Content: TickedRow row })
        {
            row.IsTicked = !row.IsTicked;
            e.Handled = true;
        }
    }
}
