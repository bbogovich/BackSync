using System.Windows;
using System.Windows.Controls;
using BackSync.Presentation;

namespace BackSync;

/// <summary>The version, the licences, and a report for someone who helps (DLG-SET-02).</summary>
public partial class AboutDialog : Window
{
    public AboutDialog(AboutViewModel about)
    {
        InitializeComponent();
        DataContext = about;
    }
}
