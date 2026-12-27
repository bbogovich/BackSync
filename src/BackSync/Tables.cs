using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BackSync;

/// <summary>Tables inside a page that scrolls itself.</summary>
internal static class Tables
{
    /// <summary>A table that has nothing to scroll would keep the wheel for itself, and the page would stand still.</summary>
    public static readonly DependencyProperty PassesWheelOnProperty = DependencyProperty.RegisterAttached(
        "PassesWheelOn", typeof(bool), typeof(Tables), new PropertyMetadata(false, OnChanged));

    public static bool GetPassesWheelOn(DependencyObject table) => (bool)table.GetValue(PassesWheelOnProperty);

    public static void SetPassesWheelOn(DependencyObject table, bool value) => table.SetValue(PassesWheelOnProperty, value);

    private static void OnChanged(DependencyObject table, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            ((UIElement)table).PreviewMouseWheel += OnWheel;
        }
    }

    private static void OnWheel(object sender, MouseWheelEventArgs e)
    {
        var table = (FrameworkElement)sender;
        if (FindScroller(table) is { ScrollableHeight: > 0 })
        {
            return;
        }

        e.Handled = true;
        (table.Parent as UIElement)?.RaiseEvent(
            new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent, Source = table });
    }

    private static ScrollViewer? FindScroller(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if ((child as ScrollViewer ?? FindScroller(child)) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
