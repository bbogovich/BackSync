using System.Windows;
using System.Windows.Threading;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Asks about files with two versions, one after the other (DLG-SAFE-01). Closing it decides nothing.</summary>
public partial class FileQuestionsDialog : Window
{
    private static readonly TimeSpan LookEvery = TimeSpan.FromSeconds(5);

    private readonly FileQuestionsViewModel _files;
    private bool _isLooking;

    public FileQuestionsDialog(FileQuestionsViewModel files)
    {
        InitializeComponent();
        DataContext = _files = files;
        files.Finished += (_, _) => Close();
        var clock = new DispatcherTimer { Interval = LookEvery };
        clock.Tick += async (_, _) => await LookAsync();
        Loaded += (_, _) => clock.Start();
        Closed += (_, _) => clock.Stop();
    }

    /// <summary>A place on a network can take longer to answer than the clock waits.</summary>
    private async Task LookAsync()
    {
        if (_isLooking)
        {
            return;
        }

        _isLooking = true;
        try
        {
            await _files.RefreshAsync();
        }
        finally
        {
            _isLooking = false;
        }
    }

    // The next file is shown after an answer, and again no button has the focus.
    private async void OnKeep(object sender, RoutedEventArgs e)
    {
        await _files.ChooseAsync(VersionOf(sender));
        FileName.Focus();
    }

    private async void OnKeepBoth(object sender, RoutedEventArgs e)
    {
        await _files.KeepBothAsync();
        FileName.Focus();
    }

    private async void OnOpen(object sender, RoutedEventArgs e) => await _files.OpenAsync(VersionOf(sender));

    private static FileVersion VersionOf(object sender) => (FileVersion)((FrameworkElement)sender).DataContext;
}
