using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using BackSync.Presentation;
using Microsoft.Win32;

namespace BackSync;

/// <summary>Sets up a task, one step after the other (DLG-SETUP-01 to DLG-SETUP-05). Closing it before the start leaves nothing.</summary>
public partial class SetupDialog : Window
{
    private readonly SetupViewModel _setup;
    private SetupStep _step;

    public SetupDialog(SetupViewModel setup)
    {
        InitializeComponent();
        DataContext = _setup = setup;
        _step = setup.Step;
        setup.PropertyChanged += OnChanged;
        Loaded += (_, _) => StepTitle.Focus();
        Closed += (_, _) =>
        {
            setup.PropertyChanged -= OnChanged;
            setup.Dispose();
        };
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_setup.IsDone)
        {
            Close();
        }
        else if (_step != _setup.Step)
        {
            _step = _setup.Step;
            StepTitle.Focus();
        }
    }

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
        foreach (var offer in _setup.Offers)
        {
            Add(offer.Name, () => Browse(folder, offer.Path));
        }

        Add(Texts.SetupTypePath, () => ((TextBox)button.Tag).Focus());
        (menu.PlacementTarget, menu.IsOpen) = (button, true);

        // A name is not read for access keys.
        void Add(string text, Action action)
        {
            var item = new MenuItem { Header = new TextBlock { Text = text } };
            System.Windows.Automation.AutomationProperties.SetName(item, text);
            item.Click += (_, _) => action();
            menu.Items.Add(item);
        }
    }

    private void Browse(SetupFolder folder, string start)
    {
        var dialog = new OpenFolderDialog { Title = folder.ChooseText, InitialDirectory = start };
        if (dialog.ShowDialog(this) == true)
        {
            folder.Path = dialog.FolderName;
        }
    }

    /// <summary>A text that changes while the user is somewhere else is told to screen readers.</summary>
    private void OnLiveLoaded(object sender, RoutedEventArgs e)
    {
        var text = (TextBlock)sender;
        var changes = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));
        changes.AddValueChanged(text, Tell);
        text.Unloaded += Stop;

        void Tell(object? source, EventArgs args)
        {
            if (text.Text.Length > 0)
            {
                UIElementAutomationPeer.CreatePeerForElement(text)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }
        }

        void Stop(object source, RoutedEventArgs args)
        {
            changes.RemoveValueChanged(text, Tell);
            text.Unloaded -= Stop;
        }
    }
}
