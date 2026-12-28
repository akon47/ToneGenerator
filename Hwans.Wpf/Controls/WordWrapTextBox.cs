using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Hwans.Wpf.Controls;

/// <summary>
/// 골라서 복사할 수 있는 글(읽기 전용 <see cref="TextBox"/>)을 낱말 사이에서만 줄 바꿔 보여 준다(<see cref="WordWrapTextBlock"/> 과 같은 규칙).
/// 글은 <see cref="Source"/> 로 준다. 줄을 바꾸려고 넣은 줄바꿈은 복사한 글에 들어가지 않는다(설치 명령을 복사해 붙여도 한 줄 그대로다).
/// </summary>
public sealed class WordWrapTextBox : TextBox
{
    /// <summary>보여 줄 원래 글.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(
        nameof(Source), typeof(string), typeof(WordWrapTextBox), new PropertyMetadata("", (d, _) => ((WordWrapTextBox)d).Rewrap()));

    public WordWrapTextBox()
    {
        IsReadOnly = true;
        SizeChanged += (_, e) => { if (e.WidthChanged) Rewrap(); };
        Loaded += (_, _) => Rewrap(); // 글꼴·배율이 정해진 뒤에 한 번 더 잰다
        DataObject.AddCopyingHandler(this, OnCopying);
    }

    public string Source
    {
        get => (string)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);
        Dispatcher.InvokeAsync(Rewrap); // 새 배율의 글자 폭은 배치가 끝난 뒤에 잰다
    }

    private void Rewrap()
    {
        // 글 칸은 글의 양옆에 2px 씩 비워 둔다(TextBoxView 의 여백).
        double width = ActualWidth - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right - 4;
        string source = Source ?? "";
        Typeface typeface = new(FontFamily, FontStyle, FontWeight, FontStretch);
        string text = width > 0 && WordWrap.Applies(source)
            ? WordWrap.Wrap(source, width, line => WordWrapTextBlock.MeasureLine(this, line, typeface, FontSize))
            : source;
        if (Text != text) SetCurrentValue(TextProperty, text);
    }

    private void OnCopying(object sender, DataObjectCopyingEventArgs e)
    {
        if (!WordWrap.Applies(Source)) return;
        string text = WordWrap.SourceRange(Source, Text, SelectionStart, SelectionLength).Replace("\n", Environment.NewLine);
        e.DataObject.SetData(DataFormats.UnicodeText, text);
        e.DataObject.SetData(DataFormats.Text, text);
    }
}
