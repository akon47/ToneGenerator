using System.Globalization;

namespace ToneGenerator;

/// <summary>The few words of the window, in the display language of Windows (Korean or English).</summary>
public static class Texts
{
    private static bool Korean => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";

    public static string Frequency => Korean ? "주파수" : "Frequency";
    public static string Volume => Korean ? "볼륨" : "Volume";
    public static string Play => Korean ? "재생" : "Play";
    public static string Stop => Korean ? "정지" : "Stop";
    public static string NoDevice => Korean ? "소리를 낼 장치가 없습니다. 연결하면 바로 재생합니다." : "No audio output device. It plays as soon as one is connected.";
}
