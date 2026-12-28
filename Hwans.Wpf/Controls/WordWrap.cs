using System.Text;

namespace Hwans.Wpf.Controls;

/// <summary>
/// 글을 낱말 사이(띄어쓴 곳)에서만 줄을 바꾼다. 화면의 글 칸(WordWrapTextBlock)이 쓴다. 글자 폭을 재는 일은 부르는 쪽이 맡는다.
/// </summary>
public static class WordWrap
{
    /// <summary>
    /// 낱말 단위로 줄을 바꿔야 하는 글인지(한글이 들어 있는지). 일본어·중국어는 띄어 쓰지 않으므로 낱말로 나누면 안 되고(문장부호가 줄
    /// 머리에 오지 않게 하는 규칙도 WPF 가 안다), 그 밖의 글자는 WPF 의 줄 바꿈이 이미 낱말 사이에서 끊는다.
    /// </summary>
    public static bool Applies(string? text)
    {
        if (text is null) return false;
        foreach (char c in text)
        {
            if (c is (>= '\uAC00' and <= '\uD7A3') or (>= '\u1100' and <= '\u11FF') or (>= '\u3130' and <= '\u318F')) return true;
        }
        return false;
    }

    /// <summary>
    /// 줄을 바꾼 글(<see cref="Wrap"/> 의 결과)에서 고른 구간이 원래 글의 어디인지. 복사할 때 우리가 넣은 줄바꿈이 섞이지 않게 한다.
    /// </summary>
    /// <param name="text">원래 글</param>
    /// <param name="wrapped">줄을 바꾼 글</param>
    /// <param name="start">줄을 바꾼 글에서 고른 자리의 처음</param>
    /// <param name="length">고른 길이</param>
    /// <returns>원래 글에서 그 구간에 해당하는 글</returns>
    public static string SourceRange(string text, string wrapped, int start, int length)
    {
        text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        int end = Math.Min(start + length, wrapped.Length), at = 0, from = 0;
        for (int i = 0; i < end; i++)
        {
            // 서로 다르면 원래 글의 띄어쓰기가 줄바꿈으로 바뀌었거나 빠진 자리다. 그래도 다르면 긴 낱말의 가운데에 넣은 줄바꿈이다.
            if (at < text.Length && text[at] != wrapped[i])
            {
                while (at < text.Length && text[at] == ' ') at++;
            }
            if (i == start) from = at;
            if (at < text.Length && text[at] == wrapped[i]) at++;
        }
        return start >= end ? "" : text[from..at];
    }

    /// <summary>
    /// 글을 주어진 폭에 맞춰 낱말 사이에서 줄을 바꾼다. 글에 있던 줄바꿈은 그대로 둔다.
    /// </summary>
    /// <param name="text">글</param>
    /// <param name="width">한 줄에 쓸 수 있는 폭. 무한대면 줄을 바꾸지 않는다</param>
    /// <param name="measure">글 한 줄의 폭을 재는 함수</param>
    /// <returns>줄바꿈 문자로 줄을 나눈 글</returns>
    public static string Wrap(string text, double width, Func<string, double> measure)
    {
        ArgumentNullException.ThrowIfNull(measure);

        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        text = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (double.IsNaN(width) || double.IsInfinity(width) || width <= 0)
        {
            return text;
        }

        // 잰 폭과 칸의 폭이 소수점 아래에서 어긋나 딱 맞는 줄이 넘어가는 일이 없게 조금 봐준다.
        var limit = width + 0.01;
        var result = new StringBuilder(text.Length + 8);
        var isFirstParagraph = true;
        foreach (var paragraph in text.Split('\n'))
        {
            if (!isFirstParagraph)
            {
                result.Append('\n');
            }

            isFirstParagraph = false;

            if (paragraph.Length == 0 || measure(paragraph) <= limit)
            {
                result.Append(paragraph);
                continue;
            }

            var line = string.Empty;
            var isFirstLine = true;
            foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = line.Length == 0 ? word : line + " " + word;
                if (measure(candidate) <= limit)
                {
                    line = candidate;
                    continue;
                }

                if (line.Length > 0)
                {
                    AppendLine(line);
                }

                // 낱말 하나가 칸보다 길다(긴 주소, 띄어쓰지 않은 긴 글). 이때만 글자 사이에서 끊는다.
                line = word;
                while (line.Length > 1 && measure(line) > limit)
                {
                    var length = line.Length - 1;
                    while (length > 1 && measure(line[..length]) > limit)
                    {
                        length--;
                    }

                    // 두 칸을 쓰는 글자(이모지)의 가운데를 자르지 않는다.
                    if (length > 1 && char.IsHighSurrogate(line[length - 1]))
                    {
                        length--;
                    }

                    AppendLine(line[..length]);
                    line = line[length..];
                }
            }

            if (line.Length > 0)
            {
                AppendLine(line);
            }

            void AppendLine(string value)
            {
                if (!isFirstLine)
                {
                    result.Append('\n');
                }

                result.Append(value);
                isFirstLine = false;
            }
        }

        return result.ToString();
    }
}
