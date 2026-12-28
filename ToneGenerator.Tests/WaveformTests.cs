using System.IO;
using System.Runtime.InteropServices;
using NAudio.Wave;
using ToneGenerator.Audio;
using Xunit;

namespace ToneGenerator.Tests;

public sealed class WaveformTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("tone").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private Waveform LoadText(string content, string name = "wave.csv")
    {
        string path = Path.Combine(_folder, name);
        File.WriteAllText(path, content);
        return WaveformFile.Load(path);
    }

    private static float[] Play(Waveform waveform, double frequency, int samples)
    {
        ToneSource source = new() { Frequency = frequency, Volume = 1, Audible = true, Waveform = waveform };
        source.Read(new byte[8 * 4800], 0, 8 * 4800);
        byte[] buffer = new byte[8 * samples];
        source.Read(buffer, 0, buffer.Length);
        return [.. MemoryMarshal.Cast<byte, float>(buffer).ToArray().Where((_, i) => i % 2 == 0)];
    }

    /// <summary>How strong a frequency is in the samples.</summary>
    private static double Strength(float[] samples, double frequency)
    {
        double sin = 0, cos = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double angle = 2 * Math.PI * frequency * i / ToneSource.SampleRate;
            sin += samples[i] * Math.Sin(angle);
            cos += samples[i] * Math.Cos(angle);
        }
        return 2 * Math.Sqrt((sin * sin) + (cos * cos)) / samples.Length;
    }

    [Fact]
    public void ShapesLookLikeTheirNames()
    {
        int level = Waveform.LevelFor(20);
        double square = Waveform.Square.At(0.25, level), triangle = Waveform.Triangle.At(0.25, level);
        Assert.True(square > 0.7);
        Assert.Equal(square, Waveform.Square.At(0.1, level), 1);
        Assert.Equal(-square, Waveform.Square.At(0.75, level), 3);
        Assert.Equal(1, triangle, 2);
        Assert.Equal(0.5, Waveform.Triangle.At(0.125, level), 2);
        Assert.Equal(Waveform.Sawtooth.At(0.2, level) * 2, Waveform.Sawtooth.At(0.4, level), 1);
        Assert.True(Waveform.Sawtooth.At(0.6, level) < 0);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(1000)]
    [InlineData(7000)]
    [InlineData(20000)]
    public void NothingClipsAtFullVolume(double frequency) =>
        Assert.All(Waveform.BuiltIn, shape => Assert.InRange(Play(shape, frequency, 4800).Max(Math.Abs), 0.3f, 1.0001f));

    [Fact]
    public void OvertonesThatDoNotFitAreLeftOut()
    {
        // The third harmonic of 9 kHz is 27 kHz. It would be heard as 21 kHz.
        var samples = Play(Waveform.Square, 9000, 48000);
        Assert.True(Strength(samples, 9000) > 0.5);
        Assert.True(Strength(samples, 21000) < 0.001);
        // At 1 kHz it is there, a third as strong.
        samples = Play(Waveform.Square, 1000, 48000);
        Assert.Equal(Strength(samples, 1000) / 3, Strength(samples, 3000), 2);
    }

    [Fact]
    public void ChangingTheShapeDoesNotClick()
    {
        ToneSource source = new() { Frequency = 200, Volume = 1, Audible = true };
        List<float> all = [];
        foreach (var shape in (Waveform[])[Waveform.Sine, Waveform.Triangle, Waveform.Sine])
        {
            source.Waveform = shape;
            byte[] buffer = new byte[8 * 1111];
            source.Read(buffer, 0, buffer.Length);
            all.AddRange(MemoryMarshal.Cast<byte, float>(buffer).ToArray().Where((_, i) => i % 2 == 0));
        }
        double steepest = (2 * Math.PI * 200 / ToneSource.SampleRate) + (2 * ToneSource.GainStep);
        Assert.All(all.Zip(all.Skip(1)), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 0, steepest));
    }

    [Theory]
    [InlineData("0\n1\n0\n-1\n")]
    [InlineData("0, 1, 0, -1")]
    [InlineData("5;15;5;-5")]
    [InlineData("time,value\r\n0,0\r\n1,1\r\n2,0\r\n3,-1\r\n")]
    public void ReadsNumbers(string content)
    {
        var waveform = LoadText(content);
        Assert.Equal("wave", waveform.Name);
        Assert.Equal(1, waveform.At(0.25, 0), 2);
        Assert.Equal(0.5, waveform.At(0.125, 0), 2);
        Assert.Equal(-1, waveform.At(0.75, 0), 2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("7")]
    [InlineData("3\n3\n3")]
    [InlineData("0\n0\n0")]
    public void SaysWhenThereIsNoWave(string content) => Assert.Throws<InvalidDataException>(() => LoadText(content));

    [Fact]
    public void RefusesRecordings() =>
        Assert.Throws<InvalidDataException>(() => LoadText(string.Join('\n', Enumerable.Range(0, WaveformFile.MostSamples + 1).Select(i => i % 100))));

    [Theory]
    [InlineData(16, 1, 480)]
    [InlineData(24, 2, 480)]
    [InlineData(32, 2, 50_000)]
    public void ReadsWavFiles(int bits, int channels, int count)
    {
        string path = Path.Combine(_folder, "period.WAV");
        var format = bits == 32 ? WaveFormat.CreateIeeeFloatWaveFormat(48000, channels) : new WaveFormat(48000, bits, channels);
        using (WaveFileWriter writer = new(path, format))
        {
            for (int i = 0; i < count; i++)
                for (int c = 0; c < channels; c++)
                    writer.WriteSample(c == 0 ? (float)Math.Sin(2 * Math.PI * i / count) * 0.25f : 0.9f); // only the left one counts
        }
        var waveform = WaveformFile.Load(path);
        for (double phase = 0; phase < 1; phase += 0.01)
            Assert.InRange(waveform.At(phase, 0) - Math.Sin(2 * Math.PI * phase), -0.002, 0.002);
    }

    [Fact]
    public void ABrokenWavFileIsNotAWave() => Assert.Throws<InvalidDataException>(() => LoadText("RIFF....", "broken.wav"));
}
