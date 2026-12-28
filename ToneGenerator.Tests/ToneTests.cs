using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Data;
using ToneGenerator.Audio;
using Xunit;

namespace ToneGenerator.Tests;

public class ToneTests
{
    /// <summary>The left channel of the next samples.</summary>
    private static float[] Read(ToneSource source, int samples)
    {
        byte[] buffer = new byte[samples * 8];
        Assert.Equal(buffer.Length, source.Read(buffer, 0, buffer.Length));
        var all = MemoryMarshal.Cast<byte, float>(buffer);
        float[] left = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            left[i] = all[i * 2];
            Assert.Equal(left[i], all[(i * 2) + 1]);
        }
        return left;
    }

    [Theory]
    [InlineData(20)]
    [InlineData(440)]
    [InlineData(1000)]
    [InlineData(20000)]
    public void HasTheRequestedFrequency(double frequency)
    {
        ToneSource source = new() { Frequency = frequency, Volume = 1, Audible = true };
        Read(source, ToneSource.SampleRate); // past the fade-in
        float[] second = Read(source, ToneSource.SampleRate);
        int rising = second.Zip(second.Skip(1)).Count(pair => pair.First < 0 && pair.Second >= 0);
        Assert.InRange(rising, frequency - 1, frequency + 1);
    }

    [Fact]
    public void ReachesTheRequestedVolumeAndNeverClips()
    {
        ToneSource source = new() { Frequency = 1000, Volume = 0.5, Audible = true };
        Read(source, 1000);
        Assert.Equal(0.5, Read(source, 4800).Max(), 3);
        source.Volume = 7;
        Read(source, 1000);
        Assert.Equal(1.0, Read(source, 4800).Max(), 3);
    }

    [Fact]
    public void IsSilentUntilItIsAudible() => Assert.All(Read(new ToneSource(), 4800), sample => Assert.Equal(0, sample));

    [Fact]
    public void ChangesDoNotClick()
    {
        ToneSource source = new() { Frequency = 200, Volume = 1 };
        List<float> samples = [];
        void Next() => samples.AddRange(Read(source, 1111));
        Next();
        source.Audible = true;
        Next();
        source.Frequency = 230;
        Next();
        source.Volume = 0.1;
        Next();
        source.Audible = false;
        Next();
        // The steepest a 230 Hz wave gets, plus the fade.
        double steepest = (2 * Math.PI * 230 / ToneSource.SampleRate) + ToneSource.GainStep;
        Assert.All(samples.Zip(samples.Skip(1)), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, steepest));
        Assert.Equal(0, samples[^1]);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(440.5, 440.5)]
    [InlineData(1e9, 20000)]
    [InlineData(double.NaN, 1000)]
    public void FrequencyStaysInRange(double typed, double expected)
    {
        using TonePlayer player = new() { Frequency = typed };
        Assert.Equal(expected, player.Frequency);
    }

    [Fact]
    public void SliderReturnsToTheSameFrequency()
    {
        for (int frequency = 20; frequency <= 20000; frequency += 7)
            Assert.Equal(frequency, FrequencyScale.ToFrequency(FrequencyScale.ToPosition(frequency)));
        Assert.Equal(0, FrequencyScale.ToPosition(1));
        Assert.Equal(20000, FrequencyScale.ToFrequency(1));
    }

    [Theory]
    [InlineData("50", 0.5)]
    [InlineData("150", 1)]
    [InlineData("-3", 0)]
    public void PercentIsRead(string typed, double expected) =>
        Assert.Equal(expected, PercentScale.Instance.ConvertBack(typed, typeof(double), null, CultureInfo.InvariantCulture));

    [Fact]
    public void WhatIsNotANumberChangesNothing() =>
        Assert.Same(Binding.DoNothing, PercentScale.Instance.ConvertBack("loud", typeof(double), null, CultureInfo.InvariantCulture));

    [Fact]
    public void PlaysStopsAndEndsWithOrWithoutADevice()
    {
        // The volume is zero: this may run on a PC somebody is sitting at.
        TonePlayer player = new() { Volume = 0 };
        player.Start();
        for (int i = 0; i < 3; i++)
        {
            player.IsPlaying = true;
            Thread.Sleep(150);
            player.IsPlaying = false;
            Thread.Sleep(i * 100);
        }
        player.IsPlaying = true;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        player.Dispose();
        Assert.True(watch.ElapsedMilliseconds < 1900, $"took {watch.ElapsedMilliseconds} ms");
    }
}
