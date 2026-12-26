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

    public MainWindow(HomeViewModel home)
    {
        InitializeComponent();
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

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel = true; // without effect when the app is ending
        Hide();
    }
}
