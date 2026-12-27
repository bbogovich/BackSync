using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using BackSync.Presentation;

namespace BackSync;

/// <summary>"Settings" (SCR-SET-01).</summary>
public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

    private void OnFocusLoaded(object sender, RoutedEventArgs e) => ((UIElement)sender).Focus();

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);

    private void OnNameKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is SettingsViewModel settings)
        {
            settings.AddCommand.Execute(null);
            e.Handled = true;
        }
    }

    /// <summary>The button goes away with its name, and the keyboard would be nowhere.</summary>
    private void OnRemove(object sender, RoutedEventArgs e) => NewName.Focus();
}
