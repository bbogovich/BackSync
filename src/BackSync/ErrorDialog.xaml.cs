using System.Windows;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Says that something unexpected went wrong, and what to do (DLG-HOME-02).</summary>
public partial class ErrorDialog : Window
{
    public ErrorDialog(ErrorViewModel error)
    {
        InitializeComponent();
        DataContext = error;
    }
}
