using System.IO;
using System.Windows;
using Hwans.Wpf.Diagnostics;
using Hwans.Wpf.Theming;
using ToneGenerator.Audio;

namespace ToneGenerator;

public partial class App : Application
{
    // --page main | playing | square | <path of a waveform file>
    private static MainWindow CreateDemo(string page)
    {
        MainWindow window = new(new TonePlayer { IsPlaying = page != "main", Waveform = page == "square" ? Waveform.Square : Waveform.Sine });
        if (page.Contains('.')) _ = window.LoadWaveformAsync(page);
        return window;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeManager.UsePalette("pack://application:,,,/ToneGenerator;component/Themes/");
        if (ScreenshotMode.TryRun(this, e.Args, CreateDemo)) return;

        Appearance.Load(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ToneGenerator", "appearance.json"));

        TonePlayer player = new();
        player.Start();
        Exit += (_, _) => player.Dispose();
        MainWindow = new MainWindow(player);
        MainWindow.Show();
    }
}
