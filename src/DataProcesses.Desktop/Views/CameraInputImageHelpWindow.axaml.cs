using Avalonia.Controls;
using Avalonia.Interactivity;

namespace DataProcesses.Desktop.Views;

public partial class CameraInputImageHelpWindow : Window
{
    public CameraInputImageHelpWindow()
    {
        InitializeComponent();
    }

    private void CloseButtonClicked(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
