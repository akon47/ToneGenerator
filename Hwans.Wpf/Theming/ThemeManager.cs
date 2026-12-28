using System.Collections;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Hwans.Wpf.Theming;

/// <summary>앱의 테마. <see cref="System"/> 은 Windows 의 설정(고대비 · 밝게 · 어둡게)을 따라간다.</summary>
public enum AppTheme
{
    System,
    Light,
    Dark,
    HighContrast,
}

/// <summary>창 뒤에 까는 유리 배경(Windows 11 22H2 이상).</summary>
public enum WindowGlass
{
    /// <summary>불투명한 테마 배경.</summary>
    None,

    /// <summary>은은하게: 바탕 화면의 색이 옅게 배어난다(Mica).</summary>
    Mica,

    /// <summary>유리: 창 뒤에 있는 것이 흐리게 비친다(아크릴).</summary>
    Acrylic,
}

/// <summary>
/// 테마를 오간다. 스타일과 뷰는 테마의 브러시를 모두 <c>DynamicResource</c> 로 쓰고, 여기서는 고른 테마의 색으로 만든 브러시 묶음을
/// 앱의 리소스 맨 뒤에 갈아 끼운다(뒤에 끼운 것이 먼저 찾아진다) — 열려 있는 창까지 그 자리에서 다 바뀐다.
/// <para>
/// 색 <c>XxxColor…</c> 의 짝은 브러시 <c>XxxBrush…</c> 다. 앱은 <see cref="UsePalette"/> 로 자기 색을 얹는다. 브러시가 아닌 것(창의 시스템
/// 테두리 등)은 <see cref="Changed"/> 를 듣고 스스로 맞춘다.
/// </para>
/// <para>
/// 브러시의 색을 그 자리에서 바꾸는 방식은 안 된다 — WPF 가 앱 리소스의 브러시를 얼리고, 얼지 않게 해 두어도 스타일이 값을 복사해 쥐어서
/// 일부만 바뀐다.
/// </para>
/// </summary>
public static class ThemeManager
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string LibraryRoot = "pack://application:,,,/Hwans.Wpf;component/Theme/";
    private const string GlassSuffix = ".Glass";

    private static readonly List<string> Palettes = [LibraryRoot];
    private static ResourceDictionary? _brushes, _palette;
    private static (AppTheme Theme, bool Glass, Color? Accent, bool SystemColors)? _applied;
    private static bool _watching;

    /// <summary>스타일 사전들이 같이 끼워 넣는 브러시 사전(처음 값 = 어두운 테마. <see cref="SharedBrushes"/>).</summary>
    public static ResourceDictionary Brushes => _brushes ??= Load(LibraryRoot, "Brushes");

    /// <summary>사용자가 고른 것.</summary>
    public static AppTheme Preference { get; private set; } = AppTheme.Dark;

    /// <summary>지금 실제로 쓰는 테마(<see cref="AppTheme.System"/> 이 풀린 결과).</summary>
    public static AppTheme Effective { get; private set; } = AppTheme.Dark;

    /// <summary>지금 밝은 테마인지. 고대비는 바탕의 밝기로 정한다.</summary>
    public static bool IsLight { get; private set; }

    /// <summary>테마가 바뀌었다(색 · 유리 배경).</summary>
    public static event Action? Changed;

    /// <summary>시스템이 유리 배경을 그려 줄 수 있는 Windows 인지(11 22H2 이상).</summary>
    public static bool SupportsGlass { get; } = OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621);

    /// <summary>창 뒤에 깔 유리 배경. 지원하지 않는 Windows 에서는 늘 없음이다. 바꾸면 열려 있는 창이 따라온다.</summary>
    public static WindowGlass Glass
    {
        get;
        set
        {
            value = SupportsGlass ? value : WindowGlass.None;
            if (field == value) return;
            field = value;
            if (_applied is null) return; // 첫 테마를 정하기 전이면 그때 함께 쓴다
            if (!Refresh()) Changed?.Invoke();
        }
    }

    /// <summary>지금 창에 깔 유리 배경. 고대비에서는 글자가 읽히는 것이 먼저라 깔지 않는다.</summary>
    public static WindowGlass EffectiveGlass => Effective == AppTheme.HighContrast ? WindowGlass.None : Glass;

    /// <summary>테마의 강조색 대신 쓸 색을 정한다(Windows 의 강조색 등). 밝은 테마인지를 받아 색을 돌려주고, null 이면 테마의 색을 쓴다.</summary>
    public static Func<bool, Color?>? AccentSource { get; set; }

    /// <summary>
    /// 앱의 색을 얹는다. <paramref name="root"/> 아래의 <c>Colors.xaml</c>(어둡게) · <c>Colors.Light.xaml</c> · <c>Colors.HighContrast.xaml</c> 을
    /// 읽는다. 첫 <see cref="Apply"/> 보다 먼저 부른다.
    /// </summary>
    /// <param name="root">사전이 있는 곳(<c>pack://application:,,,/앱;component/Themes/</c>)</param>
    public static void UsePalette(string root)
    {
        if (!Palettes.Contains(root)) Palettes.Add(root);
    }

    /// <summary>테마를 정한다(앱을 켤 때 · 설정에서 바꿀 때). Windows 의 설정이 바뀌면 알아서 따라간다.</summary>
    public static void Apply(AppTheme preference)
    {
        Preference = preference;
        WatchSystem();
        Refresh();
    }

    /// <summary>지금 설정대로 다시 맞춘다. 바뀐 것이 없으면 아무 일도 하지 않는다.</summary>
    /// <returns>바뀌었는지</returns>
    public static bool Refresh()
    {
        AppTheme theme = Preference != AppTheme.System ? Preference
            : SystemParameters.HighContrast ? AppTheme.HighContrast
            : SystemUsesLight() ? AppTheme.Light : AppTheme.Dark;
        bool contrast = theme == AppTheme.HighContrast, systemColors = contrast && SystemParameters.HighContrast;
        bool glass = !contrast && Glass != WindowGlass.None;
        Color? accent = contrast ? null : AccentSource?.Invoke(theme == AppTheme.Light);
        var wanted = (theme, glass, accent, systemColors);
        // 시스템의 고대비 색은 이름이 같아도 값이 바뀌었을 수 있으므로 늘 다시 읽는다.
        if (_applied == wanted && !systemColors) return false;
        if (Application.Current is not { } app) return false;

        var colors = ReadColors(theme, glass, accent, systemColors);
        ResourceDictionary palette = [];
        foreach (var (key, color) in colors)
        {
            SolidColorBrush brush = new(color);
            brush.Freeze();
            palette[key] = color;
            palette[key.Replace("Color", "Brush")] = brush;
        }

        _applied = wanted;
        Effective = theme;
        IsLight = contrast ? IsBright(colors["WindowBackgroundColor"]) : theme == AppTheme.Light;
        // 한 묶음을 한 번에 갈아 끼운다(리소스가 바뀌었다는 소식이 한 번만 나간다).
        var merged = app.Resources.MergedDictionaries;
        merged.Add(palette);
        if (_palette is not null) merged.Remove(_palette);
        _palette = palette;
        Changed?.Invoke();
        return true;
    }

    private static Dictionary<string, Color> ReadColors(AppTheme theme, bool glass, Color? accent, bool systemColors)
    {
        Dictionary<string, Color> colors = [];
        string name = theme switch { AppTheme.Light => "Colors.Light", AppTheme.HighContrast => "Colors.HighContrast", _ => "Colors" };
        foreach (string root in Palettes)
        {
            Dictionary<string, Color> layer = [];
            foreach (DictionaryEntry entry in Load(root, name))
            {
                if (entry is { Key: string key, Value: Color color }) layer[key] = color;
            }
            Merge(colors, layer);
        }
        if (accent is { } own) Merge(colors, AccentColors(own, theme == AppTheme.Light));
        if (systemColors) Merge(colors, SystemContrastColors());

        foreach (string key in colors.Keys.Where(k => k.EndsWith(GlassSuffix, StringComparison.Ordinal)).ToArray())
        {
            if (glass) colors[key[..^GlassSuffix.Length]] = colors[key];
            colors.Remove(key);
        }
        return colors;
    }

    /// <summary>색을 얹는다. 색을 바꾸면 그 색의 옅은 단계(<c>…ColorOpacity30</c>)도, 따로 정하지 않은 것은 새 색으로 다시 만든다.</summary>
    internal static void Merge(Dictionary<string, Color> colors, Dictionary<string, Color> layer)
    {
        foreach (var (key, color) in layer)
        {
            colors[key] = color;
            if (!key.EndsWith("Color", StringComparison.Ordinal)) continue;
            foreach (string faded in colors.Keys.Where(k => k.StartsWith(key + "Opacity", StringComparison.Ordinal) && !layer.ContainsKey(k)).ToArray())
            {
                colors[faded] = Color.FromArgb(colors[faded].A, color.R, color.G, color.B);
            }
        }
    }

    /// <summary>강조색 하나에서 함께 쓰는 색들을 만든다.</summary>
    internal static Dictionary<string, Color> AccentColors(Color accent, bool light) => new()
    {
        ["AccentColor"] = accent,
        ["SelectionColor"] = accent,
        ["AccentForegroundColor"] = IsBright(accent) ? Colors.Black : Colors.White,
        ["AccentTextColor"] = light ? Blend(accent, Colors.Black, 0.25) : Blend(accent, Colors.White, 0.45),
    };

    // Windows 의 고대비 테마를 쓰는 중이면 사용자가 고른 색을 그대로 쓴다.
    private static Dictionary<string, Color> SystemContrastColors()
    {
        Color window = SystemColors.WindowColor, text = SystemColors.WindowTextColor, highlight = SystemColors.HighlightColor;
        return new()
        {
            ["WindowBackgroundColor"] = window,
            ["PanelBackgroundColor"] = window,
            ["ControlBackgroundColor"] = window,
            ["ControlFillColor"] = SystemColors.ControlColor,
            ["BorderColor"] = text,
            ["BorderStrongColor"] = text,
            ["SeparatorColor"] = text,
            ["ScrollThumbColor"] = text,
            ["ForegroundColor"] = text,
            ["SoftForegroundColor"] = text,
            ["SecondaryForegroundColor"] = text,
            ["AccentColor"] = highlight,
            ["AccentForegroundColor"] = SystemColors.HighlightTextColor,
            ["AccentTextColor"] = SystemColors.HotTrackColor,
            ["SelectionColor"] = highlight,
        };
    }

    private static bool IsBright(Color color) => (0.299 * color.R) + (0.587 * color.G) + (0.114 * color.B) > 150;

    private static Color Blend(Color from, Color to, double amount) => Color.FromRgb(
        (byte)(from.R + ((to.R - from.R) * amount)), (byte)(from.G + ((to.G - from.G) * amount)), (byte)(from.B + ((to.B - from.B) * amount)));

    private static ResourceDictionary Load(string root, string name) => new() { Source = new Uri($"{root}{name}.xaml", UriKind.Absolute) };

    /// <summary>Windows 의 "앱 모드"가 밝게인지. 그 설정이 없는 Windows 면 어둡게로 친다.</summary>
    public static bool SystemUsesLight()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme") is int value && value != 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            return false;
        }
    }

    // Windows 의 설정(밝기 · 강조색 · 고대비)이 바뀌면 다시 본다. 소식은 다른 스레드에서 오므로 UI 스레드로 넘긴다.
    private static void WatchSystem()
    {
        if (_watching) return;
        _watching = true;
        var dispatcher = Dispatcher.CurrentDispatcher;
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.Accessibility)
            {
                dispatcher.BeginInvoke(() => Refresh());
            }
        };
    }
}

/// <summary>
/// 테마의 브러시 사전을 끼워 넣는 자리(<c>&lt;theming:SharedBrushes /&gt;</c>). 스타일 사전마다 따로 불러오지 않고 한 벌을 같이 쓴다.
/// </summary>
public sealed class SharedBrushes : ResourceDictionary
{
    public SharedBrushes() => MergedDictionaries.Add(ThemeManager.Brushes);
}
