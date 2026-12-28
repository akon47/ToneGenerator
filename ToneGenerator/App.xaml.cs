using System.IO;
using System.Windows;
using Hwans.Wpf.Diagnostics;
using Hwans.Wpf.Theming;
using ToneGenerator.Audio;

namespace ToneGenerator;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.UsePalette("pack://application:,,,/ToneGenerator;component/Themes/");
        if (ScreenshotMode.TryRun(this, e.Args, page => new MainWindow(new TonePlayer { IsPlaying = page == "playing" }))) return;

        Appearance.Load(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ToneGenerator", "appearance.json"));

        TonePlayer player = new();
        player.Start();
        Exit += (_, _) => player.Dispose();
        MainWindow = new MainWindow(player);
        MainWindow.Show();
    }
}
