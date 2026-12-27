using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Tells screen readers about a text that changes while the user is somewhere else.</summary>
internal static class LiveText
{
    /// <summary>Tells every new text, as long as it is shown.</summary>
    public static void Follow(TextBlock text)
    {
        var changes = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        changes.AddValueChanged(text, Tell);
        text.Unloaded += Stop;

        void Tell(object? source, EventArgs args)
        {
            if (text.Text.Length > 0)
            {
                Raise(text);
            }
        }

        void Stop(object source, RoutedEventArgs args)
        {
            changes.RemoveValueChanged(text, Tell);
            text.Unloaded -= Stop;
        }
    }

    /// <summary>Tells a new status of the task, not every step of its progress.</summary>
    public static void FollowStatus(TextBlock line, TaskCard card)
    {
        var announced = card.Status;
        card.PropertyChanged += Tell;
        line.Unloaded += Stop;

        void Tell(object? source, PropertyChangedEventArgs args)
        {
            if (card.Status != announced)
            {
                announced = card.Status;
                Raise(line);
            }
        }

        void Stop(object source, RoutedEventArgs args)
        {
            card.PropertyChanged -= Tell;
            line.Unloaded -= Stop;
        }
    }

    private static void Raise(TextBlock text) =>
        UIElementAutomationPeer.CreatePeerForElement(text)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
}
