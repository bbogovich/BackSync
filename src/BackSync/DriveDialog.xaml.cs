using System.Windows;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Asks what a drive is (DLG-PLACE-01).</summary>
public partial class DriveDialog : Window
{
    public DriveDialog(DriveDialogViewModel drive)
    {
        InitializeComponent();
        DataContext = drive;
    }

    private void OnConfirm(object sender, RoutedEventArgs e) => DialogResult = true;
}
