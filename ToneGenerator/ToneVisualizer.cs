using System.Windows;
using System.Windows.Media;

namespace ToneGenerator;

/// <summary>Draws the first 10 ms of the tone.</summary>
public sealed class ToneVisualizer : FrameworkElement
{
    private const double Seconds = 0.01;

    public static readonly DependencyProperty FrequencyProperty = Register(nameof(Frequency), 1000.0);
    public static readonly DependencyProperty VolumeProperty = Register(nameof(Volume), 0.5);
    public static readonly DependencyProperty StrokeProperty = Register<Brush?>(nameof(Stroke), null);
    public static readonly DependencyProperty CenterLineProperty = Register<Brush?>(nameof(CenterLine), null);

    public double Frequency
    {
        get => (double)GetValue(FrequencyProperty);
        set => SetValue(FrequencyProperty, value);
    }

    public double Volume
    {
        get => (double)GetValue(VolumeProperty);
        set => SetValue(VolumeProperty, value);
    }

    public Brush? Stroke
    {
        get => (Brush?)GetValue(StrokeProperty);
        set => SetValue(StrokeProperty, value);
    }

    public Brush? CenterLine
    {
        get => (Brush?)GetValue(CenterLineProperty);
        set => SetValue(CenterLineProperty, value);
    }

    private static DependencyProperty Register<T>(string name, T value) => DependencyProperty.Register(
        name, typeof(T), typeof(ToneVisualizer), new FrameworkPropertyMetadata(value, FrameworkPropertyMetadataOptions.AffectsRender));

    protected override void OnRender(DrawingContext context)
    {
        double width = ActualWidth, height = ActualHeight, scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        if (width <= 0 || height <= 0) return;

        // The line is one physical pixel, laid exactly on a row of pixels.
        double pixel = 1 / scale, middle = Math.Floor(height / 2 * scale) / scale;
        context.DrawRectangle(CenterLine, null, new Rect(0, middle, width, pixel));

        // One point per physical pixel at least, more when the wave is steep: 200 periods still show their full height.
        int points = (int)Math.Max(Math.Ceiling(width * scale), Frequency * Seconds * 16);
        double amplitude = Volume * ((height / 2) - 1);
        StreamGeometry wave = new();
        using (var path = wave.Open())
        {
            path.BeginFigure(new Point(0, middle), isFilled: false, isClosed: false);
            for (int i = 1; i <= points; i++)
            {
                double x = (double)i / points;
                path.LineTo(new Point(x * width, middle - (Math.Sin(2 * Math.PI * Frequency * Seconds * x) * amplitude)), isStroked: true, isSmoothJoin: true);
            }
        }
        wave.Freeze();
        context.DrawGeometry(null, new Pen(Stroke, 1.5) { LineJoin = PenLineJoin.Round }, wave);
    }
}
