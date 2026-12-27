using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using BackSync.Core;
using BackSync.Presentation;
using Microsoft.Win32;

namespace BackSync;

/// <summary>Chooses one folder of a task, and says what was found out about it (DLG-SETUP-02).</summary>
public partial class FolderView : UserControl
{
    public static readonly DependencyProperty OffersProperty =
        DependencyProperty.Register(nameof(Offers), typeof(IReadOnlyList<PlaceOffer>), typeof(FolderView));

    public FolderView() => InitializeComponent();

    /// <summary>The places to choose from by their names.</summary>
    public IReadOnlyList<PlaceOffer>? Offers
    {
        get => (IReadOnlyList<PlaceOffer>?)GetValue(OffersProperty);
        set => SetValue(OffersProperty, value);
    }

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);

    /// <summary>Enter takes the path, and does not go to the next step before anything has looked at it.</summary>
    private void OnPathKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ((TextBox)sender).GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            e.Handled = true;
        }
    }

    /// <summary>The places by their names, and then the folder there (R-UI-001.C7).</summary>
    private void OnChoose(object sender, RoutedEventArgs e)
    {
        var (button, menu) = ((Button)sender, new ContextMenu());
        var folder = (SetupFolder)button.DataContext;
        Add(Texts.SetupThisComputer, () => Browse(folder, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
        foreach (var offer in Offers ?? [])
        {
            Add(offer.Name, () => Browse(folder, offer.Path));
        }

        Add(Texts.SetupTypePath, () => ((TextBox)button.Tag).Focus());
        (menu.PlacementTarget, menu.IsOpen) = (button, true);

        // A name is not read for access keys.
        void Add(string text, Action action)
        {
            var item = new MenuItem { Header = new TextBlock { Text = text } };
            AutomationProperties.SetName(item, text);
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
    }

    private void Browse(SetupFolder folder, string start)
    {
        var dialog = new OpenFolderDialog { Title = folder.ChooseText, InitialDirectory = start };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
        {
            folder.Path = dialog.FolderName;
        }
    }
}
