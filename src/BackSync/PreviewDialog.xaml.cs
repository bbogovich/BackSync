using System.Windows;
using System.Windows.Controls;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Shows what a run would do (DLG-TASK-01). Only its button "Do this now" lets the task run.</summary>
public partial class PreviewDialog : Window
{
    public PreviewDialog(PreviewViewModel preview)
    {
        InitializeComponent();
        DataContext = preview;
    }

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);

    private void OnRun(object sender, RoutedEventArgs e) => DialogResult = true;
}
