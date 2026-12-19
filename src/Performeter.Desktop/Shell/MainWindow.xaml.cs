using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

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

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
        {
            const int useImmersiveDarkMode = 20;
            int enabled = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, useImmersiveDarkMode, ref enabled, sizeof(int));
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(nint window, int attribute, ref int value, int size);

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
