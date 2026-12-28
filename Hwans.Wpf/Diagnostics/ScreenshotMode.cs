using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Hwans.Wpf.Controls;
using Hwans.Wpf.Theming;

namespace Hwans.Wpf.Diagnostics;

/// <summary>
/// 개발용: <c>--screenshot &lt;png&gt; [--page 이름|theme-menu] [--theme Dark|Light|HighContrast] [--glass Mica|Acrylic] [--lang en|ko] [--dpi 144] [--size 900x500]</c>.
/// 창 하나를 그림으로 저장하고 끝난다. 적어 둔 설정은 읽지도 쓰지도 않는다. 바인딩의 잘못은 <c>&lt;png&gt;.binding.log</c> 에 남는다.
/// </summary>
public static class ScreenshotMode
{
    /// <param name="app">켜지는 중인 앱</param>
    /// <param name="args">앱에 준 인자</param>
    /// <param name="createWindow">화면 이름(<c>--page</c>, 없으면 "main")을 받아 꾸며 낸 자료로 채운 창을 만든다</param>
    /// <returns>그림을 찍으러 켠 것이면 true — 앱은 더 할 일이 없다</returns>
    public static bool TryRun(Application app, string[] args, Func<string, Window> createWindow)
    {
        if (Value(args, "--screenshot") is not { } file) return false;
        if (Value(args, "--lang") is { } language) CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(language);
        _ = RunAsync(app, args, Path.GetFullPath(file), createWindow);
        return true;
    }

    private static string? Value(string[] args, string name)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    private static async Task RunAsync(Application app, string[] args, string file, Func<string, Window> createWindow)
    {
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        int exitCode = 1;
        try
        {
            PresentationTraceSources.Refresh();
            PresentationTraceSources.DataBindingSource.Listeners.Add(new TextWriterTraceListener(file + ".binding.log"));
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;

            Appearance.Load(null);
            Appearance.Choose(Enum.Parse<AppTheme>(Value(args, "--theme") ?? "Dark"), Enum.Parse<WindowGlass>(Value(args, "--glass") ?? "None"));

            string page = Value(args, "--page") ?? "main";
            if (page == "theme-menu")
            {
                await SaveMenuAsync(AppearanceButton.CreateMenu(), file);
            }
            else
            {
                var window = createWindow(page);
                if (Value(args, "--size")?.Split('x') is [var width, var height])
                {
                    window.Width = double.Parse(width, CultureInfo.InvariantCulture);
                    window.Height = double.Parse(height, CultureInfo.InvariantCulture);
                }
                window.Show();
                if (int.TryParse(Value(args, "--dpi"), out int dpi)) Snapshot.SimulateDpi(window, dpi);
                await Task.Delay(1200);
                Snapshot.Save(window, file);
            }
            exitCode = 0;
        }
        catch (Exception ex)
        {
            File.WriteAllText(file + ".error.log", ex.ToString());
        }
        finally
        {
            PresentationTraceSources.DataBindingSource.Flush();
            app.Shutdown(exitCode);
        }
    }

    private static async Task SaveMenuAsync(ContextMenu menu, string file)
    {
        menu.Placement = PlacementMode.AbsolutePoint;
        menu.HorizontalOffset = menu.VerticalOffset = 200;
        menu.IsOpen = true;
        await Task.Delay(500);
        // 마우스가 없으면 아무 줄도 밝아지지 않으므로 하나를 켜서 본다.
        if (menu.Items[1] is MenuItem item) typeof(MenuItem).GetProperty(nameof(MenuItem.IsHighlighted))?.SetValue(item, true);
        await Task.Delay(300);
        Snapshot.Save(menu, file);
        menu.IsOpen = false;
    }
}
