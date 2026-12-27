using System.ComponentModel;
using System.Windows;
using System.Windows.Threading;
using BackSync.Core;
using BackSync.Presentation;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace BackSync;

/// <summary>
/// The icon beside the clock with its menu (SCR-HOME-02). NotifyIcon adds itself again when Windows restarts
/// its taskbar (R-RUN-001.C7).
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private const int LongestTooltip = 127;

    private readonly HomeViewModel _home;
    private readonly PlacesViewModel? _places;
    private readonly Dictionary<string, Drawing.Icon> _icons = [];
    private readonly Forms.ToolStripMenuItem _status = new() { Enabled = false };
    private readonly Forms.ToolStripMenuItem _update = new(Texts.MenuUpdateAll);
    private readonly Forms.ToolStripMenuItem _pause = new();
    private readonly Forms.ContextMenuStrip _menu = new();
    private readonly Forms.NotifyIcon _icon;

    // Before the last separator: one entry for each connected drive, and a separator of their own.
    private readonly List<Forms.ToolStripItem> _drives = [];
    private readonly Forms.ToolStripSeparator _last = new();

    /// <param name="places">Null when BackSync could not open what it remembers; there is no drive to unplug then.</param>
    public TrayIcon(HomeViewModel home, PlacesViewModel? places, Action open, Action stop)
    {
        _home = home;
        _places = places;
        var dispatcher = Dispatcher.CurrentDispatcher;

        var openItem = new Forms.ToolStripMenuItem(Texts.MenuOpen);
        var stopItem = new Forms.ToolStripMenuItem(Texts.MenuStop);
        OnClick(openItem, open);
        OnClick(_update, () => _home.UpdateCommand.Execute(null));
        OnClick(_pause, () => _home.PauseCommand.Execute(null));
        OnClick(stopItem, stop);
        _menu.Items.AddRange(
            [_status, new Forms.ToolStripSeparator(), openItem, _update, _pause, _last, stopItem]);
        _menu.Opening += (_, _) => ShowDrives();

        _icon = new Forms.NotifyIcon { ContextMenuStrip = _menu };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                dispatcher.BeginInvoke(open);
            }
        };
        _icon.BalloonTipClicked += (_, _) => dispatcher.BeginInvoke(_home.Notifier.Click);
        _home.Notifier.Due += OnDue;
        _home.PropertyChanged += OnHomeChanged;
        ShowStatus();
        _icon.Visible = true;
    }

    public void Dispose()
    {
        _home.Notifier.Due -= OnDue;
        _home.PropertyChanged -= OnHomeChanged;
        _icon.Visible = false; // otherwise it stays until the mouse passes over it
        _icon.Dispose();
        _menu.Dispose();
        foreach (var icon in _icons.Values)
        {
            icon.Dispose();
        }
    }

    // Later, so that the menu is closed before a window opens.
    private static void OnClick(Forms.ToolStripItem item, Action action)
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        item.Click += (_, _) => dispatcher.BeginInvoke(action);
    }

    /// <summary>Windows itself decides how long it is shown.</summary>
    private void OnDue(object? sender, Notification e) => _icon.ShowBalloonTip(
        10_000, e.Title, e.Text, e.Kind == NotificationKind.LateOrProblem ? Forms.ToolTipIcon.Warning : Forms.ToolTipIcon.Info);

    /// <summary>One entry for each drive that is connected now (E2).</summary>
    private void ShowDrives()
    {
        foreach (var item in _drives)
        {
            _menu.Items.Remove(item);
            item.Dispose();
        }

        _drives.Clear();
        foreach (var card in (_places?.Cards ?? []).Where(c => c.HasUnplug))
        {
            var item = new Forms.ToolStripMenuItem(card.UnplugText.Replace("&", "&&", StringComparison.Ordinal))
            {
                Enabled = card.CanUnplug,
            };
            OnClick(item, () => card.UnplugCommand.Execute(null));
            _drives.Add(item);
        }

        if (_drives.Count > 0)
        {
            _drives.Insert(0, new Forms.ToolStripSeparator());
        }

        foreach (var item in _drives)
        {
            _menu.Items.Insert(_menu.Items.IndexOf(_last), item);
        }
    }

    private void OnHomeChanged(object? sender, PropertyChangedEventArgs e) => ShowStatus();

    private void ShowStatus()
    {
        var tooltip = $"{Texts.AppName}: {_home.StatusText}";
        _icon.Text = tooltip.Length > LongestTooltip ? tooltip[..LongestTooltip] : tooltip;
        _icon.Icon = IconFor(_home.Overall);
        _status.Text = _home.StatusText.Replace("&", "&&", StringComparison.Ordinal);
        _update.Enabled = _home.UpdateCommand.CanExecute(null);
        _pause.Text = _home.PauseText;
        _pause.Enabled = _home.PauseCommand.CanExecute(null);
    }

    private Drawing.Icon IconFor(LinkStatus status)
    {
        var name = status switch
        {
            LinkStatus.UpToDate => "ok",
            LinkStatus.Working => "busy",
            LinkStatus.Problem => "problem",
            LinkStatus.Away => "away",
            LinkStatus.NeedsYou => "question",
            LinkStatus.Paused => "paused",
            _ => "attention",
        };
        if (!_icons.TryGetValue(name, out var icon))
        {
            using var stream = Application.GetResourceStream(new Uri($"Assets/{name}.ico", UriKind.Relative)).Stream;
            _icons[name] = icon = new Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
        }

        return icon;
    }
}
