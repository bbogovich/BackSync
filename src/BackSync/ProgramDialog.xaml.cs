using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Installs or updates BackSync (DLG-SET-03), or removes it (DLG-SET-04).</summary>
public partial class ProgramDialog : Window
{
    private readonly ProgramViewModel _program;

    public ProgramDialog(ProgramViewModel program)
    {
        InitializeComponent();
        DataContext = _program = program;
    }

    /// <summary>While it works the window stays, so that what came of it is seen; copying ends then.</summary>
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (_program.IsWorking)
        {
            e.Cancel = true;
            _program.CancelCommand.Execute(null);
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();

    private void OnLiveLoaded(object sender, RoutedEventArgs e) => LiveText.Follow((TextBlock)sender);
}
