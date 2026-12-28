using System.Runtime.InteropServices;
using NAudio.Wave;

namespace ToneGenerator.Audio;

/// <summary>
/// An endless sine wave. Changes of the frequency keep the phase and changes of the volume are spread over a few
/// milliseconds, so neither they nor starting and stopping can be heard as a click.
/// </summary>
public sealed class ToneSource : IWaveProvider
{
    public const int SampleRate = 48000;
    private const int Channels = 2;

    /// <summary>The most the gain moves from one sample to the next: from silence to full volume in 10 ms.</summary>
    internal const double GainStep = 1.0 / (SampleRate / 100);

    private double _frequency = 1000, _volume = 0.5, _phase, _gain;
    private volatile bool _audible;

    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, Channels);

    /// <summary>In Hz.</summary>
    public double Frequency
    {
        get => Volatile.Read(ref _frequency);
        set => Volatile.Write(ref _frequency, value);
    }

    /// <summary>0 (silent) to 1 (as loud as the format allows).</summary>
    public double Volume
    {
        get => Volatile.Read(ref _volume);
        set => Volatile.Write(ref _volume, Math.Clamp(value, 0, 1));
    }

    /// <summary>False fades the tone out.</summary>
    public bool Audible
    {
        get => _audible;
        set => _audible = value;
    }

    public int Read(byte[] buffer, int offset, int count)
    {
        var samples = MemoryMarshal.Cast<byte, float>(buffer.AsSpan(offset, count));
        double step = Frequency / SampleRate, target = Audible ? Volume : 0;
        for (int i = 0; i + 1 < samples.Length; i += Channels)
        {
            _gain += Math.Clamp(target - _gain, -GainStep, GainStep);
            samples[i] = samples[i + 1] = (float)(Math.Sin(2 * Math.PI * _phase) * _gain);
            _phase += step;
            _phase -= Math.Floor(_phase); // kept small: a growing phase would lose precision over the hours
        }
        return count;
    }
}
