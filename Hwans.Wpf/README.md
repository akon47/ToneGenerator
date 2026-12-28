# Hwans.Wpf

여러 WPF 앱이 같은 모습을 갖도록 그대로 넣어 쓰는 화면 라이브러리. 앱마다 이 폴더를 통째로 복사해 두고, **한 앱에서 고치면 나머지에도 같은 내용으로 옮긴다**(앱에 맞춘 내용은 여기에 넣지 않는다).

## 쓰는 법

```xml
<!-- App.xaml -->
<ResourceDictionary Source="pack://application:,,,/Hwans.Wpf;component/Theme/Theme.xaml" />
```

```csharp
// App.OnStartup — 첫 창을 만들기 전에
ThemeManager.UsePalette("pack://application:,,,/MyApp;component/Themes/"); // 앱만의 색(강조색 등). 없어도 된다
ThemeManager.Glass = WindowGlass.Mica;
ThemeManager.Apply(AppTheme.System);
```

- 창은 `ui:ThemedWindow` 에 `Style="{StaticResource ThemedWindowStyle}"`.
- 브러시는 늘 `DynamicResource` 로 쓴다. `StaticResource` 로 쓴 곳은 테마를 따라오지 않는다.
- 앱의 색은 `Colors.xaml`(어둡게) · `Colors.Light.xaml` · `Colors.HighContrast.xaml` 에 둔다. 같은 이름이면 라이브러리의 색을 덮고, 새 이름이면 더해진다. `XxxColor` 의 짝으로 `XxxBrush` 가 만들어지고, 강조색을 바꾸면 `AccentBrushOpacity10…50` 도 따라 바뀐다. `XxxColor.Glass` 는 유리 배경일 때 쓰는 값이다.

## 색 이름

| 이름 | 쓰임 |
|---|---|
| `WindowBackground` `PanelBackground` `ControlBackground` | 창 · 떠 있는 것(메뉴 등) · 입력칸과 카드 |
| `ControlFill` `ControlFillPressed` | 버튼과 마우스를 올린 곳 · 누른 곳 |
| `Border` `BorderStrong` `Separator` `ScrollThumb` | 테두리 · 입력칸과 버튼의 테두리 · 가름줄 · 스크롤 막대 |
| `Foreground` `SoftForeground` `SecondaryForeground` | 글자(진하게 → 옅게) |
| `Accent` `AccentForeground` `AccentText` `Selection` | 강조색 · 그 위의 글자 · 바탕 위에 강조색으로 쓰는 글자 · 고른 줄 |
| `Danger` `DangerPressed` `Warning` `Success` | 상태 |

## 또렷하게 보이게 하는 규칙

- 글자 그리기 방식은 `TextClarity` 가 화면 배율로 정한다(100% = 픽셀에 맞춤, 125% 이상 = 원래의 글자 폭).
- 그림은 정수 픽셀 칸에 맞춰 그린다. 작은 그림을 `Stretch` 로 줄이지 않는다. 아이콘은 `IconTextBlockStyle`(Segoe Fluent Icons)로 12 · 14 · 16 · 20 크기만 쓴다.
- 여백·높이는 정수로 두고, 버튼과 입력칸의 높이는 32 로 맞춘다.
- 긴 한글은 `WordWrapTextBlock` 을 써서 낱말 가운데에서 끊기지 않게 한다.
