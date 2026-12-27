using System.Windows;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Asks how two filled folders are to be matched, for a task that exists already (DLG-SETUP-04).</summary>
public partial class MatchDialog : Window
{
    public MatchDialog(MatchViewModel match)
    {
        InitializeComponent();
        DataContext = match;
    }

    private void OnConfirm(object sender, RoutedEventArgs e) => DialogResult = true;
}
