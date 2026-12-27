using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using BackSync.Presentation;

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

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);
}
