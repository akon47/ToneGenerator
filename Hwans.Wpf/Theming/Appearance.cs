using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace Hwans.Wpf.Theming;

/// <summary>
/// 고른 테마와 유리 배경을 작은 파일에 적어 둔다. 자기 설정 파일이 없는 앱을 위한 것이고, 고르는 단추는 <c>AppearanceButton</c> 이다.
/// 설정 파일이 따로 있는 앱은 쓰지 않아도 된다(<see cref="ThemeManager"/> 를 바로 부른다).
/// </summary>
public static class Appearance
{
    private sealed record Choice(string? Theme, string? Glass);

    private static string? _file;

    /// <summary>Windows 의 표시 언어가 한국어인지(이 라이브러리가 스스로 쓰는 몇 마디에만 쓴다).</summary>
    internal static bool IsKorean => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";

    /// <summary>적어 둔 것을 읽어 입힌다. 첫 창을 만들기 전에 부른다. 파일이 없거나 읽지 못하면 Windows 의 설정을 따른다.</summary>
    /// <param name="file">적어 둘 파일. null 이면 아무 데도 적지 않는다.</param>
    public static void Load(string? file)
    {
        _file = file;
        Choice? choice = null;
        try
        {
            if (file is not null && File.Exists(file)) choice = JsonSerializer.Deserialize<Choice>(File.ReadAllText(file));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // 모습을 못 읽었다고 앱을 못 켤 일은 아니다.
        }

        if (IsKorean && Application.Current is { } app)
        {
            foreach (var (name, text) in new[] { ("FullScreen", "전체 화면"), ("Minimize", "최소화"), ("Maximize", "최대화"), ("Restore", "이전 크기로"), ("Close", "닫기") })
            {
                app.Resources[$"Win_{name}Text"] = text;
            }
        }
        Set(Known(choice?.Theme, AppTheme.System), Known(choice?.Glass, WindowGlass.None));
    }

    /// <summary>고른 것을 입히고 적어 둔다.</summary>
    public static void Choose(AppTheme theme, WindowGlass glass)
    {
        Set(theme, glass);
        if (_file is null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_file))!);
            File.WriteAllText(_file, JsonSerializer.Serialize(new Choice(theme.ToString(), glass.ToString())));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // 적지 못해도 이번에 켜 둔 동안은 고른 대로 보인다.
        }
    }

    private static void Set(AppTheme theme, WindowGlass glass)
    {
        ThemeManager.Glass = glass;
        ThemeManager.Apply(theme);
    }

    private static T Known<T>(string? name, T fallback) where T : struct, Enum =>
        Enum.TryParse(name, out T value) && Enum.IsDefined(value) ? value : fallback;
}
