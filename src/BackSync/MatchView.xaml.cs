using System.Windows;
using System.Windows.Controls;
using BackSync.Core;
using BackSync.Presentation;

namespace BackSync;

/// <summary>What was found in two filled folders, and what to do with the files that differ (DLG-SETUP-04).</summary>
public partial class MatchView : UserControl
{
    public MatchView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            // A column has no data context to bind to.
            (FirstColumn.Header, SecondColumn.Header) = (Match?.FirstName, Match?.SecondName);
        };
    }

    private MatchViewModel? Match => DataContext as MatchViewModel;

    private void OnOpenFirst(object sender, RoutedEventArgs e) => Open(sender, Side.A);

    private void OnOpenSecond(object sender, RoutedEventArgs e) => Open(sender, Side.B);

    private void Open(object sender, Side side) => Match?.Open((MatchDifference)((FrameworkElement)sender).DataContext, side);
}
