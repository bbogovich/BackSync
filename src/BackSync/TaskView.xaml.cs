using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using BackSync.Presentation;

namespace BackSync;

/// <summary>One task: what it does, where its folders are, and what can be changed (SCR-TASK-01).</summary>
public partial class TaskView : UserControl
{
    public TaskView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => FolderColumn.Header = (DataContext as TaskViewModel)?.SideColumn; // a column has no data context
    }

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);

    private void OnStatusLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is TaskViewModel task)
        {
            LiveText.FollowStatus((TextBlock)sender, task.Card);
        }
    }

    private void OnFocusLoaded(object sender, RoutedEventArgs e) => ((UIElement)sender).Focus();

    private void OnNameLoaded(object sender, RoutedEventArgs e)
    {
        var name = (TextBox)sender;
        name.Focus();
        if (name.DataContext is TaskChangeViewModel { IsRename: true })
        {
            name.SelectAll();
        }
    }

    /// <summary>The question is not a dialog, so whoever cannot see it is taken to it.</summary>
    private void OnQuestionShown(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true && DataContext is TaskViewModel { IsAskingToRemove: true } or TaskViewModel { DeleteQuestion: not null })
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ((UIElement)sender).Focus());
        }
    }

    /// <summary>A table that has nothing to scroll would keep the wheel for itself, and the page would stand still.</summary>
    private void OnTableWheel(object sender, MouseWheelEventArgs e)
    {
        var table = (FrameworkElement)sender;
        if (FindScroller(table) is { ScrollableHeight: > 0 })
        {
            return;
        }

        e.Handled = true;
        (table.Parent as UIElement)?.RaiseEvent(
            new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = MouseWheelEvent, Source = table });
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
