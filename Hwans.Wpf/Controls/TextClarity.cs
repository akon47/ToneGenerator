using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Hwans.Wpf.Controls;

/// <summary>
/// 화면 배율에 맞는 글자 그리기 방식을 정한다.
/// <para>
/// 100% 에서는 글자를 픽셀에 맞추는 방식(<see cref="TextFormattingMode.Display"/>)이라야 작은 한글이 번지지 않는다. 그 방식은 글자 폭도
/// 픽셀 단위로 반올림하므로, 배율이 높아지면 글자 사이가 들쭉날쭉 벌어진다. 125% 부터는 획이 두 픽셀에 가까워져 픽셀에 맞추지 않아도
/// 또렷하므로 원래의 글자 폭을 그대로 쓰는 방식(<see cref="TextFormattingMode.Ideal"/>)으로 바꾼다.
/// </para>
/// </summary>
public static class TextClarity
{
    /// <summary>이 배율부터 원래의 글자 폭으로 그린다.</summary>
    private const double IdealScale = 1.25;

    /// <summary>요소와 그 아래의 글자에 배율에 맞는 방식을 정한다.</summary>
    /// <param name="element">글자 그리기 방식을 정할 요소</param>
    /// <param name="dpi">그 요소가 놓인 화면의 배율</param>
    public static void Apply(DependencyObject element, DpiScale dpi)
        => TextOptions.SetTextFormattingMode(element, dpi.PixelsPerDip >= IdealScale ? TextFormattingMode.Ideal : TextFormattingMode.Display);

    /// <summary>
    /// 창에 속하지 않고 따로 뜨는 것(메뉴·풍선 도움말)에도 열릴 때마다 정하게 한다. 이들은 창에 정해 둔 방식을 물려받지 않는다.
    /// 한 번만 부르면 된다.
    /// </summary>
    public static void RegisterPopups()
    {
        EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler(OnPopupOpened));
        EventManager.RegisterClassHandler(typeof(ToolTip), ToolTip.OpenedEvent, new RoutedEventHandler(OnPopupOpened));
    }

    private static void OnPopupOpened(object sender, RoutedEventArgs e)
    {
        if (sender is Visual visual)
        {
            Apply(visual, VisualTreeHelper.GetDpi(visual));
        }
    }
}
