using System.Windows;
using System.Windows.Input;
using BackSync.Presentation;

namespace BackSync;

/// <summary>Drives and places (SCR-PLACE-01).</summary>
public partial class PlacesWindow : Window
{
    public PlacesWindow(PlacesViewModel places)
    {
        InitializeComponent();
        DataContext = places;
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
            {
                Close();
            }
        };
    }
}
