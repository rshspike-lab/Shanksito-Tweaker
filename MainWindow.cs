using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ShanksitoTweaker.Core;

namespace ShanksitoTweaker;

public sealed class MainWindow : Window
{
    private const int DarkTitleBar = 20;
    private const int BorderColor = 34;
    private const int CaptionColor = 35;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public MainWindow(AppState state)
    {
        Title = "Shanksito Tweaker";
        Width = 1240;
        Height = 860;
        MinWidth = 1020;
        MinHeight = 620;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = (Brush)Application.Current.Resources["Bg"];
        SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(this).Handle;
            var on = 1;
            DwmSetWindowAttribute(handle, DarkTitleBar, ref on, sizeof(int));
            // Windows 11 only, ignored before: the title bar takes the sidebar color, so the window reads as one piece.
            var side = (Color)Application.Current.Resources["SideColor"];
            var caption = side.R | side.G << 8 | side.B << 16;
            DwmSetWindowAttribute(handle, CaptionColor, ref caption, sizeof(int));
            var border = (Color)Application.Current.Resources["LineColor"];
            var edge = border.R | border.G << 8 | border.B << 16;
            DwmSetWindowAttribute(handle, BorderColor, ref edge, sizeof(int));
        };

        var shell = new Shell(state);
        Content = shell;
        shell.ShowLoading();
        GameWatcher? watcher = null;
        Loaded += async (_, _) =>
        {
            await Task.Run(state.Scan);
            shell.Show("home");
            watcher = new GameWatcher(state.Sys, report => Dispatcher.Invoke(() => shell.OnMatchFinished(report)))
            {
                // The game gets the whole GPU back.
                GameStarted = state.Server.Stop,
            };
            watcher.Start();
        };
        Closed += (_, _) =>
        {
            shell.StopMonitor();
            watcher?.Dispose();
            state.Server.Dispose();
        };
    }
}
