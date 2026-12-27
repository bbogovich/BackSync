using System.Windows;
using System.Windows.Controls;

namespace BackSync;

/// <summary>"Get files back": what was deleted or changed since a checkpoint (SCR-REST-01).</summary>
public partial class RestoreView : UserControl
{
    public RestoreView() => InitializeComponent();

    private void OnFocusLoaded(object sender, RoutedEventArgs e) => ((UIElement)sender).Focus();

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);
}
