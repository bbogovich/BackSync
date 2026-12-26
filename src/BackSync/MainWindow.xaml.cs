using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using BackSync.Core;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Home (SCR-HOME-01). Closing it only hides it (R-RUN-001.C2).</summary>
public partial class MainWindow : Window
{
    private LinkStatus _announced;

    private readonly Action? _openPlaces;

    /// <param name="openPlaces">Opens "Drives and places"; null when BackSync cannot work.</param>
    public MainWindow(HomeViewModel home, Action? openPlaces)
    {
        InitializeComponent();
        _openPlaces = openPlaces;
        PlacesButton.IsEnabled = openPlaces is not null;
        DataContext = home;
        _announced = home.Status;
        home.PropertyChanged += (_, _) =>
        {
            // Screen readers hear a new status, not every step of the progress.
            if (home.Status != _announced)
            {
                _announced = home.Status;
                UIElementAutomationPeer.CreatePeerForElement(StatusLine)
                    ?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }
        };
    }

    public void BringToFront()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            SystemCommands.RestoreWindow(this);
        }

        Activate();
    }

    private void OnPlaces(object sender, RoutedEventArgs e) => _openPlaces?.Invoke();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel = true; // without effect when the app is ending
        Hide();
    }
}
