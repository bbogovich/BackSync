using System.Windows;
using System.Windows.Controls;

namespace BackSync;

/// <summary>What went wrong, as a sentence with an icon. The sentence is the Tag; without one it is not there.</summary>
public partial class ProblemView : UserControl
{
    public ProblemView() => InitializeComponent();

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);
}
