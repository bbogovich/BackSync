using System.Windows;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Asks about an unusually large change (DLG-SAFE-02). It is answered only by its first two buttons.</summary>
public partial class LargeChangeDialog : Window
{
    public LargeChangeDialog(LargeChangeViewModel change)
    {
        InitializeComponent();
        DataContext = change;
        FilesColumn.Header = change.FilesHeader; // a column has no data context to bind to
    }

    /// <summary>Whether the files are to be put back; otherwise the run goes ahead.</summary>
    public bool PutsBack { get; private set; }

    private void OnProceed(object sender, RoutedEventArgs e) => DialogResult = true;

    private void OnPutBack(object sender, RoutedEventArgs e) => (PutsBack, DialogResult) = (true, true);
}
