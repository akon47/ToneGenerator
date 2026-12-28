using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Hwans.Wpf.Controls;

/// <summary>
/// 전체 화면(<see cref="CanFullScreen"/> 인 창만): 작업 표시줄까지 덮고 제목 표시줄을 치운다. 제목 표시줄은 마우스를 화면 맨 위에
/// 잠깐 대면 내려오고, 벗어나면 올라간다.
/// <list type="bullet">
/// <item>창을 최대화하는 대신 모니터 크기로 놓는다(최대화한 창은 작업 표시줄을 남긴다). 그래서 WindowState 는 Normal 이다.</item>
/// <item>내려오는 제목 표시줄은 따로 뜬 창(Popup)이다 — 창 안에 자식 창(HWND)이 있으면 WPF 요소로는 그 위를 덮을 수 없다.
///       제목 표시줄은 한 벌뿐이고, 전체 화면 동안 그 창으로 옮겨 두었다가 되돌린다.</item>
/// <item>맨 위에는 탭 줄이 있다. 탭을 누르러 온 마우스를 가로막지 않게, 맨 끝 줄에 잠깐 머물렀을 때만 내린다(누르면 내리지 않는다).</item>
/// </list>
/// </summary>
public partial class ThemedWindow
{
    /// <summary>맨 위에 이만큼 머물러야 내려온다.</summary>
    private static readonly TimeSpan RevealDelay = TimeSpan.FromMilliseconds(180);

    /// <summary>벗어난 뒤 이만큼 있다가 올라간다(잠깐 스친 것으로 사라지지 않게).</summary>
    private static readonly TimeSpan HideDelay = TimeSpan.FromMilliseconds(350);

    /// <summary>전체 화면이 된 직후에는 이만큼 보여 주고 올린다 — 제목 표시줄이 어디로 갔는지 눈으로 보게.</summary>
    private static readonly TimeSpan IntroTime = TimeSpan.FromSeconds(1.8);

    /// <summary>내려온 줄의 아래로 이만큼(픽셀)은 아직 그 위에 있는 것으로 친다.</summary>
    private const int LeaveSlop = 8;

    /// <summary>전체 화면을 켜고 끈다(단축키 · 제목 표시줄의 버튼).</summary>
    public static RoutedCommand ToggleFullScreenCommand { get; } = new(nameof(ToggleFullScreenCommand), typeof(ThemedWindow));

    public static readonly DependencyProperty CanFullScreenProperty = DependencyProperty.Register(
        nameof(CanFullScreen), typeof(bool), typeof(ThemedWindow), new PropertyMetadata(false));

    /// <summary>이 창에 전체 화면이 있는지(있으면 제목 표시줄에 버튼이 보인다).</summary>
    public bool CanFullScreen
    {
        get => (bool)GetValue(CanFullScreenProperty);
        set => SetValue(CanFullScreenProperty, value);
    }

    public static readonly DependencyProperty FullScreenTipProperty = DependencyProperty.Register(
        nameof(FullScreenTip), typeof(string), typeof(ThemedWindow), new PropertyMetadata(null));

    /// <summary>전체 화면 버튼의 툴팁.</summary>
    public string? FullScreenTip
    {
        get => (string?)GetValue(FullScreenTipProperty);
        set => SetValue(FullScreenTipProperty, value);
    }

    public static readonly DependencyProperty FullScreenHintProperty = DependencyProperty.Register(
        nameof(FullScreenHint), typeof(string), typeof(ThemedWindow), new PropertyMetadata(null));

    /// <summary>전체 화면 동안 제목 옆에 보이는 글(끝내는 방법).</summary>
    public string? FullScreenHint
    {
        get => (string?)GetValue(FullScreenHintProperty);
        set => SetValue(FullScreenHintProperty, value);
    }

    private static readonly DependencyPropertyKey IsFullScreenKey = DependencyProperty.RegisterReadOnly(
        nameof(IsFullScreen), typeof(bool), typeof(ThemedWindow), new PropertyMetadata(false));

    public static readonly DependencyProperty IsFullScreenProperty = IsFullScreenKey.DependencyProperty;

    public bool IsFullScreen => (bool)GetValue(IsFullScreenProperty);

    /// <summary>전체 화면이 되기 전의 자리(DIP)와 최대화였는지. 전체 화면이 아니면 null — 창의 자리를 기억할 때 쓴다.</summary>
    public (Rect Bounds, bool Maximized)? BeforeFullScreen
    {
        get
        {
            if (!IsFullScreen) return null;
            var dpi = VisualTreeHelper.GetDpi(this);
            return (new Rect(_restoreRect.Left / dpi.DpiScaleX, _restoreRect.Top / dpi.DpiScaleY,
                (_restoreRect.Right - _restoreRect.Left) / dpi.DpiScaleX, (_restoreRect.Bottom - _restoreRect.Top) / dpi.DpiScaleY), _restoreMaximized);
        }
    }

    private NativeMethods.Rect _restoreRect;
    private bool _restoreMaximized;

    private Border? _titleBar;
    private Decorator? _titleBarHome;
    private Decorator? _titleBarSlot;
    private FrameworkElement? _titleBarSlide;
    private Popup? _titleBarPopup;

    private DispatcherTimer? _barWatch;
    private bool _barShown;
    private bool _edgeBlocked;
    private DateTime? _edgeSince;
    private DateTime? _leftSince;
    private DateTime _holdUntil;

    private void InitializeFullScreen()
    {
        CommandBindings.Add(new CommandBinding(ToggleFullScreenCommand, (_, _) => ToggleFullScreen(), (_, e) => e.CanExecute = CanFullScreen));
        PreviewMouseMove += (_, e) =>
        {
            if (IsFullScreen && !_barShown && e.GetPosition(this).Y <= 1) StartBarWatch();
        };
        PreviewMouseDown += (_, _) => _edgeBlocked = true; // 맨 위의 탭을 누르러 온 것이다 — 이번에는 내리지 않는다
        IsVisibleChanged += (_, _) => HideBar(animate: false);
        Deactivated += (_, _) => { if (_barShown) HideBar(animate: false); }; // 다른 프로그램 위에 남지 않게
    }

    private void ApplyFullScreenTemplate()
    {
        _titleBar = GetTemplateChild("Win_TitleBar") as Border;
        _titleBarHome = GetTemplateChild("Win_TitleBarHome") as Decorator;
        _titleBarSlot = GetTemplateChild("Win_TitleBarSlot") as Decorator;
        _titleBarSlide = GetTemplateChild("Win_TitleBarSlide") as FrameworkElement;
        _titleBarPopup = GetTemplateChild("Win_TitleBarPopup") as Popup;
        if (_titleBar is null) return;
        // 창에 붙어 있을 때는 시스템이 두 번 누르기를 처리한다(최대화). 내려온 줄에서는 전체 화면을 끝낸다.
        _titleBar.MouseLeftButtonDown += (_, e) =>
        {
            if (!IsFullScreen || e.ClickCount != 2) return;
            e.Handled = true;
            ToggleFullScreen();
        };
    }

    public void ToggleFullScreen()
    {
        if (IsFullScreen) ExitFullScreen();
        else EnterFullScreen();
    }

    private void EnterFullScreen()
    {
        nint hwnd = new WindowInteropHelper(this).Handle;
        if (!CanFullScreen || hwnd == 0 || WindowState == WindowState.Minimized) return;

        nint monitor = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MonitorDefaultToNearest); // 최대화를 풀면 다른 모니터로 갈 수 있다
        if (MonitorRect(monitor) is not { } area) return;

        _restoreMaximized = WindowState == WindowState.Maximized;
        SetTransitions(hwnd, enabled: false); // 최대화가 풀리며 줄었다 커지는 움직임을 보이지 않게
        try
        {
            if (_restoreMaximized) WindowState = WindowState.Normal;
            NativeMethods.GetWindowRect(hwnd, out _restoreRect);

            SetValue(IsFullScreenKey, true);
        UpdateChrome();
            MoveTitleBar(toPopup: true);
            ApplyDwmAttributes();
            Place(hwnd, area);
        }
        finally { SetTransitions(hwnd, enabled: true); }

        _holdUntil = DateTime.UtcNow + IntroTime;
        // 창이 새 크기로 자리를 잡은 뒤에 띄운다.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => { if (IsFullScreen && IsVisible) ShowBar(); });
    }

    /// <summary>전체 화면을 끝내고 그 전의 자리(최대화였으면 최대화)로 돌아간다.</summary>
    public void ExitFullScreen() => ExitFullScreen(maximize: _restoreMaximized);

    private void ExitFullScreen(bool maximize)
    {
        if (!IsFullScreen) return;
        nint hwnd = new WindowInteropHelper(this).Handle;
        HideBar(animate: false);
        SetTransitions(hwnd, enabled: false);
        try
        {
            SetValue(IsFullScreenKey, false);
        UpdateChrome();
            MoveTitleBar(toPopup: false);
            if (WindowState != WindowState.Normal) WindowState = WindowState.Normal;
            // 그 사이 모니터가 빠졌으면 지금 모니터 안에 놓는다.
            if (NativeMethods.MonitorFromRect(ref _restoreRect, 0) == 0
                && MonitorRect(NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MonitorDefaultToNearest)) is { } area)
            {
                int width = Math.Min(_restoreRect.Right - _restoreRect.Left, area.Right - area.Left), height = Math.Min(_restoreRect.Bottom - _restoreRect.Top, area.Bottom - area.Top);
                _restoreRect = new NativeMethods.Rect { Left = area.Left, Top = area.Top, Right = area.Left + width, Bottom = area.Top + height };
            }
            ApplyDwmAttributes();
            Place(hwnd, _restoreRect);
            if (maximize) WindowState = WindowState.Maximized;
        }
        finally { SetTransitions(hwnd, enabled: true); }
    }

    private static void Place(nint hwnd, NativeMethods.Rect to) =>
        NativeMethods.SetWindowPos(hwnd, 0, to.Left, to.Top, to.Right - to.Left, to.Bottom - to.Top,
            NativeMethods.SwpNoZOrder | NativeMethods.SwpNoActivate | NativeMethods.SwpFrameChanged);

    private static NativeMethods.Rect? MonitorRect(nint monitor)
    {
        NativeMethods.MonitorInfo info = new() { Size = Marshal.SizeOf<NativeMethods.MonitorInfo>() };
        return NativeMethods.GetMonitorInfo(monitor, ref info) ? info.Monitor : null;
    }

    private static void SetTransitions(nint hwnd, bool enabled)
    {
        int disabled = enabled ? 0 : 1;
        NativeMethods.DwmSetWindowAttribute(hwnd, NativeMethods.DwmwaTransitionsForceDisabled, ref disabled, sizeof(int));
    }

    // 전체 화면인 동안에는 늘 모니터 하나를 꽉 채운다: 창을 다른 모니터로 보내면(Win+Shift+화살표) 그 모니터를 채우고, 화면의 한쪽에
    // 붙이려 해도(Win+화살표) 그대로 있는다. 최소화할 때의 자리(-32000)는 건드리지 않는다.
    private void KeepFullScreen(nint hwnd, nint lParam)
    {
        const uint still = NativeMethods.SwpNoMove | NativeMethods.SwpNoSize;
        var pos = Marshal.PtrToStructure<NativeMethods.WindowPos>(lParam);
        if ((pos.Flags & still) == still || pos.X <= -32000 || NativeMethods.IsIconic(hwnd) || NativeMethods.IsZoomed(hwnd)) return;

        NativeMethods.GetWindowRect(hwnd, out var now);
        int x = (pos.Flags & NativeMethods.SwpNoMove) != 0 ? now.Left : pos.X, y = (pos.Flags & NativeMethods.SwpNoMove) != 0 ? now.Top : pos.Y;
        int width = (pos.Flags & NativeMethods.SwpNoSize) != 0 ? now.Right - now.Left : pos.Width, height = (pos.Flags & NativeMethods.SwpNoSize) != 0 ? now.Bottom - now.Top : pos.Height;
        NativeMethods.Rect asked = new() { Left = x, Top = y, Right = x + width, Bottom = y + height };
        if (MonitorRect(NativeMethods.MonitorFromRect(ref asked, NativeMethods.MonitorDefaultToNearest)) is not { } area) return;

        (pos.X, pos.Y, pos.Width, pos.Height) = (area.Left, area.Top, area.Right - area.Left, area.Bottom - area.Top);
        pos.Flags &= ~still;
        Marshal.StructureToPtr(pos, lParam, fDeleteOld: false);
    }

    // 해상도나 모니터 구성이 바뀌었다 → 지금 모니터에 다시 맞춘다(자리를 묻기만 하면 KeepFullScreen 이 맞춘다).
    private void RefitFullScreen() => Dispatcher.BeginInvoke(() =>
    {
        nint hwnd = new WindowInteropHelper(this).Handle;
        if (!IsFullScreen || hwnd == 0 || NativeMethods.IsIconic(hwnd)) return;
        if (MonitorRect(NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MonitorDefaultToNearest)) is { } area) Place(hwnd, area);
    });

    // ---------------------------------------------------------------- 내려오는 제목 표시줄

    private void MoveTitleBar(bool toPopup)
    {
        if (_titleBar is null || _titleBarHome is null || _titleBarSlot is null) return;
        Decorator from = toPopup ? _titleBarHome : _titleBarSlot, to = toPopup ? _titleBarSlot : _titleBarHome;
        if (!ReferenceEquals(from.Child, _titleBar)) return;
        from.Child = null;
        to.Child = _titleBar;
    }

    private void StartBarWatch()
    {
        _barWatch ??= new DispatcherTimer(TimeSpan.FromMilliseconds(40), DispatcherPriority.Input, (_, _) => WatchBar(), Dispatcher);
        if (_barWatch.IsEnabled) return;
        (_edgeSince, _leftSince, _edgeBlocked) = (null, null, false);
        _barWatch.Start();
    }

    // 마우스는 화면 좌표로 직접 본다: 내려온 줄과 터미널은 서로 다른 창이라 어느 한쪽의 마우스 소식만으로는 벗어났는지 알 수 없다.
    private void WatchBar()
    {
        if (!IsFullScreen || !NativeMethods.GetCursorPos(out var at) || !NativeMethods.GetWindowRect(new WindowInteropHelper(this).Handle, out var window))
        {
            _barWatch?.Stop();
            return;
        }

        var now = DateTime.UtcNow;
        bool within = at.X >= window.Left && at.X < window.Right && at.Y >= window.Top;
        bool pressed = (NativeMethods.GetAsyncKeyState(NativeMethods.VkLButton) & 0x8000) != 0; // 탭을 끌거나 글을 고르는 중

        if (!_barShown)
        {
            if (!within || at.Y > window.Top + 1)
            {
                _barWatch?.Stop();
                return;
            }
            if (pressed) _edgeBlocked = true;
            _edgeSince ??= now;
            if (!_edgeBlocked && now - _edgeSince >= RevealDelay) ShowBar();
            return;
        }

        double height = (_titleBar?.ActualHeight ?? 32) * VisualTreeHelper.GetDpi(this).DpiScaleY;
        if (now < _holdUntil || pressed || (within && at.Y < window.Top + height + LeaveSlop)) _leftSince = null;
        else if (now - (_leftSince ??= now) >= HideDelay) HideBar(animate: true);
    }

    /// <summary>제목 표시줄을 내린다.</summary>
    internal void ShowBar()
    {
        if (_barShown || _titleBarPopup is null || _titleBarSlide is null) return;
        StartBarWatch();
        (_barShown, _leftSince) = (true, null);
        _titleBarPopup.IsOpen = true;
        Slide(from: -BarTravel, to: 0, TimeSpan.FromMilliseconds(170), new CubicEase { EasingMode = EasingMode.EaseOut }, null);
    }

    private void HideBar(bool animate)
    {
        if (!_barShown || _titleBarPopup is not { } popup) return;
        (_barShown, _holdUntil) = (false, default);
        _barWatch?.Stop();
        if (animate) Slide(from: null, to: -BarTravel, TimeSpan.FromMilliseconds(140), new CubicEase { EasingMode = EasingMode.EaseIn }, () => { if (!_barShown) popup.IsOpen = false; });
        else popup.IsOpen = false;
    }

    // 그림자까지 다 올라가는 거리.
    private double BarTravel => (_titleBar?.Height ?? 32) + 8;

    private void Slide(double? from, double to, TimeSpan time, IEasingFunction ease, Action? done)
    {
        if (_titleBarSlide!.RenderTransform is not TranslateTransform { IsFrozen: false } move) _titleBarSlide.RenderTransform = move = new TranslateTransform();
        // Windows 에서 애니메이션을 껐으면 움직임 없이 바로.
        DoubleAnimation animation = new() { From = from, To = to, Duration = SystemParameters.ClientAreaAnimation ? time : TimeSpan.Zero, EasingFunction = ease };
        if (done is not null) animation.Completed += (_, _) => done();
        move.BeginAnimation(TranslateTransform.YProperty, animation);
    }
}
