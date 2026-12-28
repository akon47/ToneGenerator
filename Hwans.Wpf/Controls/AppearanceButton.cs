using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Hwans.Wpf.Theming;

namespace Hwans.Wpf.Controls;

/// <summary>누르면 테마와 유리 배경을 고르는 메뉴가 열리는 단추. 설정 창이 없는 앱의 제목 표시줄(<c>TitleBarContent</c>)에 둔다.</summary>
public class AppearanceButton : Button
{
    public AppearanceButton()
    {
        SetResourceReference(StyleProperty, "IconButtonStyle");
        Content = "\uE790";
        ToolTip = Appearance.IsKorean ? "테마" : "Theme";
        AutomationProperties.SetName(this, (string)ToolTip);
    }

    protected override void OnClick()
    {
        base.OnClick();
        var menu = CreateMenu();
        menu.PlacementTarget = this;
        menu.Placement = PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    /// <summary>지금 고른 것에 표시가 된 메뉴를 만든다.</summary>
    public static ContextMenu CreateMenu()
    {
        ContextMenu menu = new();
        bool korean = Appearance.IsKorean;
        AddTheme(korean ? "Windows 설정 따르기" : "Follow Windows", AppTheme.System);
        AddTheme(korean ? "밝게" : "Light", AppTheme.Light);
        AddTheme(korean ? "어둡게" : "Dark", AppTheme.Dark);
        AddTheme(korean ? "고대비" : "High contrast", AppTheme.HighContrast);
        if (ThemeManager.SupportsGlass)
        {
            menu.Items.Add(new Separator());
            AddGlass(korean ? "불투명한 배경" : "Solid background", WindowGlass.None);
            AddGlass(korean ? "은은한 유리 (Mica)" : "Subtle glass (Mica)", WindowGlass.Mica);
            AddGlass(korean ? "비치는 유리 (Acrylic)" : "Clear glass (Acrylic)", WindowGlass.Acrylic);
        }
        return menu;

        void AddTheme(string text, AppTheme theme) =>
            Add(text, ThemeManager.Preference == theme, () => Appearance.Choose(theme, ThemeManager.Glass));

        void AddGlass(string text, WindowGlass glass) =>
            Add(text, ThemeManager.Glass == glass, () => Appearance.Choose(ThemeManager.Preference, glass),
                ThemeManager.Effective != AppTheme.HighContrast);

        void Add(string text, bool chosen, Action choose, bool enabled = true)
        {
            MenuItem item = new() { Header = text, IsChecked = chosen, IsEnabled = enabled };
            item.Click += (_, _) => choose();
            menu.Items.Add(item);
        }
    }
}
