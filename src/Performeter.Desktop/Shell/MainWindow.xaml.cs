using System.Windows;

namespace Performeter.Desktop.Shell;

public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += (_, _) => viewModel.Start();
        Closing += OnClosing;
    }

    private async void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        e.Cancel = true;
        if (!IsEnabled) return;
        IsEnabled = false;
        await ((MainWindowViewModel)DataContext).StopAsync();
        await System.Windows.Threading.Dispatcher.Yield();
        Closing -= OnClosing;
        Close();
    }
}
