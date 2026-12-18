using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using ShanksitoTweaker.Core;
using static ShanksitoTweaker.Ui.W;

namespace ShanksitoTweaker.Ui;

public sealed class InstallerWindow : Window
{
    public InstallerWindow(ISystemApi sys)
    {
        Title = $"Installer {Installer.Product}";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = B("Bg");
        FontFamily = F("TextFont");

        var defaults = Installer.DefaultOptions(true);
        var root = new StackPanel { Margin = new Thickness(28, 24, 28, 24) };
        var mark = new Grid();
        mark.Children.Add(new Border { CornerRadius = new CornerRadius(13), Background = B("AccentGradient") });
        mark.Children.Add(new Border { CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(1), BorderBrush = B("SheenEdge") });
        mark.Children.Add(Icon("\uEB42", 21).With(i =>
        {
            i.Foreground = System.Windows.Media.Brushes.White;
            i.HorizontalAlignment = HorizontalAlignment.Center;
        }));
        var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        names.Children.Add(Display(Installer.Product, 25));
        names.Children.Add(Label($"Version {Installer.Version} · Valorant · Fortnite", "Faint", 11));
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 22) };
        brand.Children.Add(new Border { Width = 46, Height = 46, Margin = new Thickness(0, 0, 14, 0), Child = mark });
        brand.Children.Add(names);
        root.Children.Add(brand);

        root.Children.Add(Label("Dossier d'installation").With(t => t.Margin = new Thickness(0, 0, 0, 6)));
        var folder = new TextBox { Text = defaults.Folder, Margin = new Thickness(0, 0, 0, 14), Height = 40 };
        root.Children.Add(folder);

        CheckBox Option(string label)
        {
            CheckBox box = Switch(true);
            DockPanel.SetDock(box, Dock.Right);
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            row.Children.Add(box);
            row.Children.Add(Text(label, 13.5).With(t => t.VerticalAlignment = VerticalAlignment.Center));
            root.Children.Add(row);
            return box;
        }

        var desktop = Option("Raccourci sur le bureau");
        var launch = Option("Ouvrir après l'installation");
        root.Children.Add(Card(Text(Installer.Notice, 12, "Muted").With(t => t.LineHeight = 18)).With(c => c.Margin = new Thickness(0, 10, 0, 14)));

        var status = Text("", 12.5, "Warn").With(t => t.Margin = new Thickness(0, 0, 0, 10));
        root.Children.Add(status);
        var install = new Button { Content = "Installer", Style = (Style)Application.Current.Resources["Primary"], Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Annuler" };
        cancel.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(install);
        buttons.Children.Add(cancel);
        root.Children.Add(buttons);
        Content = root;

        install.Click += async (_, _) =>
        {
            var path = folder.Text.Trim();
            if (!Path.IsPathFullyQualified(path))
            {
                status.Text = "Choisis un dossier complet, par exemple C:\\Program Files\\Shanksito Tweaker.";
                return;
            }
            install.IsEnabled = false;
            cancel.IsEnabled = false;
            status.Text = "Installation…";
            var options = defaults with { Folder = path, DesktopFolder = desktop.IsChecked == true ? Installer.DefaultOptions(true).DesktopFolder : null };
            try
            {
                var source = Environment.ProcessPath!;
                var exe = await Task.Run(() => Installer.Install(sys, source, options));
                if (launch.IsChecked == true) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
                Close();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                status.Text = ex is IOException
                    ? "Fichier occupé : ferme Shanksito Tweaker puis réessaie."
                    : $"Installation impossible : {ex.Message}";
                install.IsEnabled = true;
                cancel.IsEnabled = true;
            }
        };
    }
}
