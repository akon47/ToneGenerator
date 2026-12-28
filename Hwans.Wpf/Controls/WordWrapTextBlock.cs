using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Hwans.Wpf.Controls;

/// <summary>
/// 줄을 낱말 사이(띄어쓴 곳)에서만 바꾸는 글 칸.
/// <para>
/// <see cref="TextBlock"/> 의 줄 바꿈은 한글을 글자 사이 어디서나 끊는다. 그래서 칸이 조금만 좁아도 "접속할 수 있 / 습니다." 처럼
/// 낱말 가운데에서 줄이 넘어간다. 끊을 자리를 줄바꿈 문자로 정해 두어도, 그 줄이 칸보다 길면(화면 배율에 따라 글자 폭이 달라진다)
/// 다시 가운데에서 끊긴다. 이 칸은 주어진 폭에 낱말 단위로 줄을 채워 넣으므로 어느 폭·어느 배율에서도 낱말이 갈라지지 않는다.
/// </para>
/// <para>
/// 글에 들어 있는 줄바꿈은 그대로 지킨다(끊을 자리를 정해 둔 글은 폭이 넉넉하면 정한 대로 보인다). 낱말 하나가 칸보다 길 때만
/// 그 낱말을 글자 사이에서 끊는다. 한글이 없는 글은 WPF 의 줄 바꿈에 맡긴다(<see cref="WordWrap.Applies"/>). 글꼴·크기·색·줄 높이는 <see cref="TextBlock"/> 과 같은 이름의 속성으로 정하고, 정하지 않으면 물려받는다.
/// </para>
/// </summary>
public class WordWrapTextBlock : FrameworkElement
{
    /// <summary>보여 줄 글.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        name: nameof(Text),
        propertyType: typeof(string),
        ownerType: typeof(WordWrapTextBlock),
        typeMetadata: new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(WordWrapTextBlock));

    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(WordWrapTextBlock));

    public static readonly DependencyProperty FontStyleProperty = TextElement.FontStyleProperty.AddOwner(typeof(WordWrapTextBlock));

    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(typeof(WordWrapTextBlock));

    public static readonly DependencyProperty FontStretchProperty = TextElement.FontStretchProperty.AddOwner(typeof(WordWrapTextBlock));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(WordWrapTextBlock));

    public static readonly DependencyProperty LineHeightProperty = Block.LineHeightProperty.AddOwner(typeof(WordWrapTextBlock));

    public static readonly DependencyProperty TextAlignmentProperty = Block.TextAlignmentProperty.AddOwner(typeof(WordWrapTextBlock));

    // 실제로 글을 그리는 칸. 글꼴·색·줄 높이는 이 컨트롤에서 물려받는다.
    private readonly TextBlock _inner = new();

    /// <summary>만든다.</summary>
    public WordWrapTextBlock()
    {
        AddVisualChild(_inner);
        AddLogicalChild(_inner);
    }

    /// <summary>보여 줄 글입니다. 줄바꿈 문자가 있으면 그 자리에서는 늘 줄을 바꾼다.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>글꼴.</summary>
    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    /// <summary>글자 크기.</summary>
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>글자의 기울임.</summary>
    public FontStyle FontStyle
    {
        get => (FontStyle)GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    /// <summary>글자의 굵기.</summary>
    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    /// <summary>글자의 폭.</summary>
    public FontStretch FontStretch
    {
        get => (FontStretch)GetValue(FontStretchProperty);
        set => SetValue(FontStretchProperty, value);
    }

    /// <summary>글자색.</summary>
    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>줄 높이.</summary>
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    /// <summary>줄 안에서 글을 맞추는 쪽.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <inheritdoc/>
    protected override int VisualChildrenCount => 1;

    /// <inheritdoc/>
    protected override IEnumerator LogicalChildren
    {
        get
        {
            yield return _inner;
        }
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
        => index == 0 ? _inner : throw new ArgumentOutOfRangeException(nameof(index));

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        var text = Text ?? string.Empty;
        var words = WordWrap.Applies(text);
        _inner.TextWrapping = words ? TextWrapping.NoWrap : TextWrapping.Wrap; // 낱말로 나눌 때는 줄을 우리가 정해 넣는다
        var wrapped = words ? WordWrap.Wrap(text, availableSize.Width, MeasureLine) : text;
        if (!string.Equals(_inner.Text, wrapped, StringComparison.Ordinal))
        {
            _inner.Text = wrapped;
        }

        _inner.Measure(availableSize);
        return _inner.DesiredSize;
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _inner.Arrange(new Rect(finalSize));
        return finalSize;
    }

    // 글 한 줄의 폭을 안쪽 칸이 그릴 때와 같은 글꼴·크기·글자 맞춤 방식·화면 배율로 잰다.
    private double MeasureLine(string line)
        => MeasureLine(this, line, new Typeface(FontFamily, FontStyle, FontWeight, FontStretch), FontSize);

    /// <summary>글 한 줄의 폭을 <paramref name="owner"/> 가 그릴 때와 같은 방식·배율로 잰다.</summary>
    internal static double MeasureLine(FrameworkElement owner, string line, Typeface typeface, double fontSize)
        => new FormattedText(line, CultureInfo.CurrentUICulture, owner.FlowDirection, typeface, fontSize, Brushes.Black, null,
            TextOptions.GetTextFormattingMode(owner), VisualTreeHelper.GetDpi(owner).PixelsPerDip).WidthIncludingTrailingWhitespace;
}
