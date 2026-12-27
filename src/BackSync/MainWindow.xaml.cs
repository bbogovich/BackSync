using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Home (SCR-HOME-01). Closing it only hides it (R-RUN-001.C2).</summary>
public partial class MainWindow : Window
{
    private readonly Action? _openPlaces;

    /// <param name="openPlaces">Opens "Drives and places"; null when BackSync cannot work.</param>
    public MainWindow(HomeViewModel home, Action? openPlaces)
    {
        InitializeComponent();
        _openPlaces = openPlaces;
        PlacesButton.IsEnabled = openPlaces is not null;
        DataContext = home;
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

    /// <summary>Screen readers hear a new status, not every step of the progress.</summary>
    private void OnStatusLoaded(object sender, RoutedEventArgs e)
    {
        var line = (TextBlock)sender;
        if (line.DataContext is not TaskCard card)
        {
            return;
        }

        var announced = card.Status;
        card.PropertyChanged += (_, _) =>
        {
            if (card.Status != announced)
            {
                announced = card.Status;
                UIElementAutomationPeer.CreatePeerForElement(line)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }
        };
    }

    private void OnPlaces(object sender, RoutedEventArgs e) => _openPlaces?.Invoke();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel = true; // without effect when the app is ending
        Hide();
    }
}
