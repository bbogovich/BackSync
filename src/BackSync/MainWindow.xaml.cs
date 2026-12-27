using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Home (SCR-HOME-01). Closing it only hides it (R-RUN-001.C2).</summary>
public partial class MainWindow : Window
{
    private readonly HomeViewModel _home;
    private readonly Action? _openPlaces;
    private object? _page;

    /// <param name="openPlaces">Opens "Drives and places"; null when BackSync cannot work.</param>
    public MainWindow(HomeViewModel home, Action? openPlaces)
    {
        InitializeComponent();
        _openPlaces = openPlaces;
        PlacesButton.IsEnabled = openPlaces is not null;
        DataContext = _home = home;
        home.PropertyChanged += OnHomeChanged;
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

    private void OnStatusLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is TextBlock { DataContext: TaskCard card } line)
        {
            LiveText.FollowStatus(line, card);
        }
    }

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);

    private void OnTitleLoaded(object sender, RoutedEventArgs e) => ((UIElement)sender).Focus();

    /// <summary>A click on a card, or its button, opens the page of the task (SCR-HOME-01.E2).</summary>
    private void OnOpen(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is TaskCard card)
        {
            _home.Open(card);
        }
    }

    /// <summary>Another page begins at its top. It takes the focus when it is there; Home takes it back.</summary>
    private void OnHomeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (ReferenceEquals(_page, _home.Page))
        {
            return;
        }

        _page = _home.Page;
        Scroller.ScrollToTop();
        if (_page is null)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => HomeTitle.Focus());
        }
    }

    private void OnPlaces(object sender, RoutedEventArgs e) => _openPlaces?.Invoke();

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel = true; // without effect when the app is ending
        Hide();
    }
}
