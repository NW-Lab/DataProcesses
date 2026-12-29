using Avalonia.Controls;

namespace DataProcesses.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }


    private async void HelpButtonClicked(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var helpWindow = new CameraInputImageHelpWindow
        {
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        await helpWindow.ShowDialog(this);
    }
}