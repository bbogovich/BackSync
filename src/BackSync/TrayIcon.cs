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
    private readonly Dictionary<string, Drawing.Icon> _icons = [];
    private readonly Forms.ToolStripMenuItem _status = new() { Enabled = false };
    private readonly Forms.ToolStripMenuItem _update = new(Texts.MenuUpdateAll);
    private readonly Forms.ContextMenuStrip _menu = new();
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon(HomeViewModel home, Action open, Action stop)
    {
        _home = home;
        var dispatcher = Dispatcher.CurrentDispatcher;

        // Later, so that the menu is closed before a window opens.
        void OnClick(Forms.ToolStripItem item, Action action) =>
            item.Click += (_, _) => dispatcher.BeginInvoke(action);

        var openItem = new Forms.ToolStripMenuItem(Texts.MenuOpen);
        var stopItem = new Forms.ToolStripMenuItem(Texts.MenuStop);
        OnClick(openItem, open);
        OnClick(_update, () => _home.UpdateCommand.Execute(null));
        OnClick(stopItem, stop);
        _menu.Items.AddRange(
            [_status, new Forms.ToolStripSeparator(), openItem, _update, new Forms.ToolStripSeparator(), stopItem]);

        _icon = new Forms.NotifyIcon { ContextMenuStrip = _menu };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                dispatcher.BeginInvoke(open);
            }
        };
        _icon.BalloonTipClicked += (_, _) => dispatcher.BeginInvoke(open);
        _home.ReminderDue += OnReminderDue;
        _home.PropertyChanged += OnHomeChanged;
        ShowStatus();
        _icon.Visible = true;
    }

    public void Dispose()
    {
        _home.ReminderDue -= OnReminderDue;
        _home.PropertyChanged -= OnHomeChanged;
        _icon.Visible = false; // otherwise it stays until the mouse passes over it
        _icon.Dispose();
        _menu.Dispose();
        foreach (var icon in _icons.Values)
        {
            icon.Dispose();
        }
    }

    // Windows itself decides how long it is shown, and keeps it in its list of notifications.
    private void OnReminderDue(object? sender, Reminder e) =>
        _icon.ShowBalloonTip(10_000, e.Title, e.Text, Forms.ToolTipIcon.Warning);

    private void OnHomeChanged(object? sender, PropertyChangedEventArgs e) => ShowStatus();

    private void ShowStatus()
    {
        var tooltip = $"{Texts.AppName}: {_home.StatusText}";
        _icon.Text = tooltip.Length > LongestTooltip ? tooltip[..LongestTooltip] : tooltip;
        _icon.Icon = IconFor(_home.Overall);
        _status.Text = _home.StatusText.Replace("&", "&&", StringComparison.Ordinal);
        _update.Enabled = _home.UpdateCommand.CanExecute(null);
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
