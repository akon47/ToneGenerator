using System.Windows;
using System.Windows.Controls;

namespace Hwans.Wpf.Controls;

/// <summary>안내 띠의 심각도(아이콘과 옅은 바탕색).</summary>
public enum InfoBarSeverity
{
    Info,
    Success,
    Warning,
    Error,

    /// <summary>앱 새 버전(파랑, 내려받기 아이콘).</summary>
    Update,
}

/// <summary>
/// 화면 위쪽에 두는 안내 띠(Windows 11 InfoBar 모양): 심각도 아이콘 + 제목 + 설명 + 오른쪽 동작(Content, 보통 버튼).
/// 심각도 색을 옅게(10%) 깔고 테두리는 30% 로 두른다. 모양은 Theme/Controls/InfoBar.xaml 의 암시적 스타일.
/// </summary>
public sealed class InfoBar : ContentControl
{
    public static readonly DependencyProperty SeverityProperty = DependencyProperty.Register(
        nameof(Severity), typeof(InfoBarSeverity), typeof(InfoBar), new FrameworkPropertyMetadata(InfoBarSeverity.Info));

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(InfoBar), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
        nameof(Message), typeof(string), typeof(InfoBar), new FrameworkPropertyMetadata(null));

    public InfoBarSeverity Severity
    {
        get => (InfoBarSeverity)GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Message
    {
        get => (string?)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }
}
