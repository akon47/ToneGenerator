using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Hwans.Wpf.Controls;
using Hwans.Wpf.Theming;

namespace Hwans.Wpf.Diagnostics;

/// <summary>화면을 그림으로 저장해 눈으로 확인할 때 쓴다(앱의 --screenshot).</summary>
public static class Snapshot
{
    /// <summary>창이 다른 배율의 모니터로 옮겨진 것처럼 알린다(모니터의 배율을 바꾸지 않고 125% · 150% 화면을 찍으려고).</summary>
    /// <param name="window">떠 있는 창</param>
    /// <param name="dpi">배율(96 = 100%)</param>
    public static void SimulateDpi(Window window, int dpi)
    {
        nint hwnd = new WindowInteropHelper(window).Handle;
        double scale = dpi / VisualTreeHelper.GetDpi(window).PixelsPerInchX;
        if (scale == 1 || !NativeMethods.GetWindowRect(hwnd, out var rect)) return;
        rect.Right = rect.Left + (int)((rect.Right - rect.Left) * scale);
        rect.Bottom = rect.Top + (int)((rect.Bottom - rect.Top) * scale);
        nint suggested = Marshal.AllocHGlobal(Marshal.SizeOf(rect));
        try
        {
            Marshal.StructureToPtr(rect, suggested, fDeleteOld: false);
            NativeMethods.SendMessage(hwnd, NativeMethods.WmDpiChanged, dpi | (dpi << 16), suggested);
        }
        finally
        {
            Marshal.FreeHGlobal(suggested);
        }
    }

    /// <summary>
    /// 요소를 화면 배율 그대로 PNG 로 저장한다. 유리 배경의 창은 뒤가 비어 있어 그대로 찍으면 실제와 다르므로,
    /// Windows 가 까는 것과 비슷한 바탕색을 먼저 칠한다.
    /// </summary>
    public static void Save(FrameworkElement element, string path)
    {
        var dpi = VisualTreeHelper.GetDpi(element);
        RenderTargetBitmap bitmap = new((int)Math.Ceiling(element.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(element.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        if (element is Window && ThemeManager.EffectiveGlass != WindowGlass.None)
        {
            DrawingVisual backdrop = new();
            using (var context = backdrop.RenderOpen())
            {
                var color = ThemeManager.IsLight ? Color.FromRgb(0xF3, 0xF3, 0xF3) : Color.FromRgb(0x20, 0x20, 0x20);
                context.DrawRectangle(new SolidColorBrush(color), null, new Rect(0, 0, element.ActualWidth, element.ActualHeight));
            }
            bitmap.Render(backdrop);
        }
        bitmap.Render(element);
        PngBitmapEncoder encoder = new();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
