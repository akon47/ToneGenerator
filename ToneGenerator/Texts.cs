using System.Globalization;

namespace ToneGenerator;

/// <summary>The few words of the window, in the display language of Windows (Korean or English).</summary>
public static class Texts
{
    private static bool Korean => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";

    public static string Frequency => Korean ? "주파수" : "Frequency";
    public static string Shape => Korean ? "파형" : "Waveform";
    public static string Sine => Korean ? "사인파" : "Sine";
    public static string Square => Korean ? "사각파" : "Square";
    public static string Triangle => Korean ? "삼각파" : "Triangle";
    public static string Sawtooth => Korean ? "톱니파" : "Sawtooth";
    public static string Volume => Korean ? "볼륨" : "Volume";
    public static string Play => Korean ? "재생" : "Play";
    public static string Stop => Korean ? "정지" : "Stop";
    public static string OpenFile => Korean ? "파일에서 한 주기 불러오기 (WAV · CSV · 텍스트)" : "Load one period from a file (WAV, CSV or text)";
    public static string FileFilter => Korean
        ? "파형 파일|*.wav;*.csv;*.txt|모든 파일|*.*"
        : "Waveform files|*.wav;*.csv;*.txt|All files|*.*";
    public static string TooShort => Korean ? "값이 두 개 이상 있어야 합니다." : "At least two values are needed.";
    public static string TooLong => Korean ? "너무 깁니다. 파형의 한 주기만 담은 파일이어야 합니다." : "Too long. The file should hold just one period of the wave.";
    public static string Flat => Korean ? "값이 모두 같아 소리가 나지 않습니다." : "All values are the same, which makes no sound.";
    public static string NotAWave => Korean ? "파형으로 읽을 수 없는 파일입니다." : "This file cannot be read as a waveform.";
    public static string NoDevice => Korean ? "소리를 낼 장치가 없습니다. 연결하면 바로 재생합니다." : "No audio output device. It plays as soon as one is connected.";
}
