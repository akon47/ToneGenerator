using System.Globalization;
using System.Windows.Data;
using ToneGenerator.Audio;

namespace ToneGenerator;

/// <summary>
/// The slider's position (0 to 1) for a frequency. Every octave gets the same width, the way pitch is heard, so low tones
/// can be set as finely as high ones. The slider rounds to whole numbers; exact values are typed.
/// </summary>
public sealed class FrequencyScale : IValueConverter
{
    private const double Low = 20, High = TonePlayer.MaxFrequency;

    public static FrequencyScale Instance { get; } = new();

    public static double ToPosition(double frequency) => Math.Clamp(Math.Log(Math.Max(frequency, Low) / Low) / Math.Log(High / Low), 0, 1);
    public static double ToFrequency(double position) => Math.Round(Low * Math.Pow(High / Low, position));

    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture) => ToPosition((double)value);
    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture) => ToFrequency((double)value);
}

/// <summary>Shows 0 to 1 as 0 to 100.</summary>
public sealed class PercentScale : IValueConverter
{
    public static PercentScale Instance { get; } = new();

    public object Convert(object value, Type targetType, object? parameter, CultureInfo culture) =>
        Math.Round((double)value * 100, 1).ToString(culture);

    public object ConvertBack(object value, Type targetType, object? parameter, CultureInfo culture) =>
        double.TryParse(value as string, NumberStyles.Float, culture, out double percent) && double.IsFinite(percent)
            ? Math.Clamp(percent, 0, 100) / 100
            : Binding.DoNothing;
}
