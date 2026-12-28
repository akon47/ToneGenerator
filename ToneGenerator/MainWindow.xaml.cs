using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Hwans.Wpf.Controls;
using ToneGenerator.Audio;

namespace ToneGenerator;

public partial class MainWindow : ThemedWindow
{
    private readonly TonePlayer _player;

    public MainWindow(TonePlayer player)
    {
        _player = player;
        InitializeComponent();
        DataContext = player;
        UpdateButtons(moveFocus: false);
        player.PropertyChanged += OnPlayerChanged;
        Closed += (_, _) => player.PropertyChanged -= OnPlayerChanged;
    }

    private void OnPlayerChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TonePlayer.IsPlaying)) UpdateButtons(PlayButton.IsKeyboardFocused || StopButton.IsKeyboardFocused);
    }

    // The two buttons take turns in one place; the keyboard stays on whichever is shown, so Space starts and stops.
    private void UpdateButtons(bool moveFocus)
    {
        PlayButton.Visibility = _player.IsPlaying ? Visibility.Collapsed : Visibility.Visible;
        StopButton.Visibility = _player.IsPlaying ? Visibility.Visible : Visibility.Collapsed;
        if (moveFocus) (_player.IsPlaying ? StopButton : PlayButton).Focus();
    }

    private void OnToggle(object sender, RoutedEventArgs e) => _player.IsPlaying = !_player.IsPlaying;

    // One hertz per key press, however wide a hertz is on the scale.
    private void OnFrequencySliderKeyDown(object sender, KeyEventArgs e)
    {
        int step = e.Key switch { Key.Left or Key.Down => -1, Key.Right or Key.Up => 1, _ => 0 };
        if (step == 0) return;
        _player.Frequency += step;
        e.Handled = true;
    }

    private void OnValueKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Escape) || sender is not TextBox box) return;
        var binding = box.GetBindingExpression(TextBox.TextProperty);
        if (e.Key == Key.Enter) binding.UpdateSource();
        binding.UpdateTarget(); // what was not a number, or lay outside the range, shows the value in force
        box.SelectAll();
        e.Handled = true;
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        foreach (var box in (TextBox[])[FrequencyBox, VolumeBox])
            box.LostKeyboardFocus += (_, _) => box.GetBindingExpression(TextBox.TextProperty).UpdateTarget();
    }
}
