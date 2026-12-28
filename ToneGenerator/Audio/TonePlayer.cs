using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wave;

namespace ToneGenerator.Audio;

/// <summary>
/// Plays the tone on the default output device and follows it when another device becomes the default. The device is only
/// open while something is playing.
/// </summary>
public sealed class TonePlayer : INotifyPropertyChanged, IDisposable
{
    public const double MinFrequency = 1, MaxFrequency = 20000;

    /// <summary>How much sound is prepared ahead; changes are heard after this time.</summary>
    private const int LatencyMs = 40;

    private readonly ToneSource _source = new();
    private readonly AutoResetEvent _wake = new(false);
    private Thread? _worker;
    private volatile bool _isPlaying, _reopen, _disposed;
    private bool _hasDevice = true;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>In Hz. A value outside the range becomes the nearest one inside it.</summary>
    public double Frequency
    {
        get => _source.Frequency;
        set
        {
            if (!double.IsFinite(value)) return;
            value = Math.Clamp(value, MinFrequency, MaxFrequency);
            if (value == _source.Frequency) return;
            _source.Frequency = value;
            Changed();
        }
    }

    /// <summary>0 to 1.</summary>
    public double Volume
    {
        get => _source.Volume;
        set
        {
            if (!double.IsFinite(value) || value == _source.Volume) return;
            _source.Volume = value;
            Changed();
        }
    }

    public Waveform Waveform
    {
        get => _source.Waveform;
        set
        {
            if (value is null || value == _source.Waveform) return;
            _source.Waveform = value;
            Changed();
        }
    }

    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (value == _isPlaying) return;
            _isPlaying = value;
            Changed();
            Changed(nameof(IsWaitingForDevice));
            _wake.Set();
        }
    }

    /// <summary>It should play, but there is nothing to play on.</summary>
    public bool IsWaitingForDevice => IsPlaying && !_hasDevice;

    public void Start()
    {
        _worker = new Thread(Work) { Name = "TonePlayer", IsBackground = true };
        _worker.Start();
    }

    private void Work()
    {
        using MMDeviceEnumerator devices = new();
        DefaultDeviceWatcher watcher = new(() =>
        {
            _reopen = true;
            _wake.Set();
        });
        devices.RegisterEndpointNotificationCallback(watcher);
        try
        {
            while (!_disposed)
            {
                if (!_isPlaying)
                {
                    _wake.WaitOne();
                    continue;
                }

                bool played;
                try
                {
                    played = Play(devices);
                }
                catch (Exception ex) when (ex is COMException or InvalidOperationException or ArgumentException or NotSupportedException)
                {
                    played = false; // the device went away or is in use by an application that wants it for itself
                }

                if (!played && !_disposed)
                {
                    SetHasDevice(false);
                    _wake.WaitOne(500);
                }
            }
        }
        finally
        {
            devices.UnregisterEndpointNotificationCallback(watcher);
        }
    }

    /// <summary>Plays until it is stopped or another device has to be opened.</summary>
    /// <returns>False when there is no device or it stopped by itself.</returns>
    private bool Play(MMDeviceEnumerator devices)
    {
        _reopen = false;
        if (!devices.HasDefaultAudioEndpoint(DataFlow.Render, Role.Console)) return false;

        using var device = devices.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
        using WasapiOut output = new(device, AudioClientShareMode.Shared, useEventSync: true, LatencyMs);
        output.PlaybackStopped += (_, _) => _wake.Set();
        output.Init(_source);
        _source.Audible = true;
        output.Play();
        SetHasDevice(true);

        while (!_reopen && output.PlaybackState == PlaybackState.Playing)
        {
            if (_disposed || !_isPlaying)
            {
                // Let the tone fade out before the device is closed. Pressing play meanwhile just goes on.
                _source.Audible = false;
                Thread.Sleep(LatencyMs * 3);
                if (_disposed || !_isPlaying) return true;
                _source.Audible = true;
            }
            _wake.WaitOne();
        }
        return _reopen;
    }

    private void SetHasDevice(bool value)
    {
        if (_hasDevice == value) return;
        _hasDevice = value;
        Changed(nameof(IsWaitingForDevice));
    }

    private void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _wake.Set();
        // The event is left to the garbage collector if a driver hangs: the thread may still be using it.
        if (_worker?.Join(2000) != false) _wake.Dispose();
    }

    private sealed class DefaultDeviceWatcher(Action changed) : IMMNotificationClient
    {
        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            if (flow == DataFlow.Render && role == Role.Console) changed();
        }

        public void OnDeviceStateChanged(string deviceId, DeviceState newState) { }
        public void OnDeviceAdded(string pwstrDeviceId) { }
        public void OnDeviceRemoved(string deviceId) { }
        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }
    }
}
