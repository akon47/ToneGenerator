using System.IO;
using System.Numerics;

namespace ToneGenerator.Audio;

/// <summary>
/// The shape of one period. Shapes with edges have overtones without end; those that lie above half the sample rate would
/// come back as wrong, lower tones. So a shape is kept as a set of tables with fewer and fewer overtones, and the one that
/// fits the frequency is played.
/// </summary>
public sealed class Waveform
{
    internal const int TableSize = 8192;
    private const int MostHarmonics = 1024;

    // Level n holds the first 1024 / 2^n harmonics; the last level is a plain sine. Null: exactly a sine, no table needed.
    private readonly float[][]? _levels;

    private Waveform(Func<string> name, float[][]? levels)
    {
        GetName = name;
        _levels = levels;
    }

    private Func<string> GetName { get; }

    public string Name => GetName();

    public static Waveform Sine { get; } = new(() => Texts.Sine, null);
    public static Waveform Square { get; } = FromHarmonics(() => Texts.Square, k => k % 2 == 1 ? 4 / (Math.PI * k) : 0);
    public static Waveform Triangle { get; } = FromHarmonics(() => Texts.Triangle, k => k % 4 == 1 ? 8 / (Math.PI * Math.PI * k * k) : k % 4 == 3 ? -8 / (Math.PI * Math.PI * k * k) : 0);
    public static Waveform Sawtooth { get; } = FromHarmonics(() => Texts.Sawtooth, k => (k % 2 == 1 ? 2 : -2) / (Math.PI * k));

    public static IReadOnlyList<Waveform> BuiltIn { get; } = [Sine, Square, Triangle, Sawtooth];

    /// <summary>Makes a waveform of the samples of one period. The average is taken out and the peak becomes full scale.</summary>
    /// <exception cref="InvalidDataException">There is no wave in it.</exception>
    public static Waveform FromPeriod(string name, IReadOnlyList<float> samples)
    {
        if (samples.Count < 2) throw new InvalidDataException(Texts.TooShort);

        var spectrum = Resample(samples);
        Transform(spectrum, forward: true);
        Complex[] harmonics = new Complex[MostHarmonics + 1];
        for (int k = 1; k <= MostHarmonics; k++) harmonics[k] = spectrum[k] * 2 / TableSize;
        // Judged against the size of the numbers, so that rounding errors of a flat line do not count as a wave.
        double size = samples.Max(Math.Abs);
        if (!harmonics.Any(h => h.Magnitude > size * 1e-6)) throw new InvalidDataException(Texts.Flat);
        return new Waveform(() => name, BuildLevels(harmonics));
    }

    /// <summary>Which table to play at this frequency (Hz).</summary>
    internal static int LevelFor(double frequency)
    {
        double allowed = ToneSource.SampleRate / 2.0 / frequency;
        int level = 0;
        while (MostHarmonics >> level > allowed && MostHarmonics >> level > 1) level++;
        return level;
    }

    /// <summary>The value (-1 to 1) at a position in the period (0 to 1, without 1).</summary>
    internal double At(double phase, int level)
    {
        if (_levels is null) return Math.Sin(2 * Math.PI * phase);
        float[] table = _levels[level];
        double position = phase * TableSize;
        int index = (int)position;
        double first = table[index & (TableSize - 1)], second = table[(index + 1) & (TableSize - 1)];
        return first + ((second - first) * (position - index));
    }

    private static Waveform FromHarmonics(Func<string> name, Func<int, double> sine)
    {
        Complex[] harmonics = new Complex[MostHarmonics + 1];
        for (int k = 1; k <= MostHarmonics; k++) harmonics[k] = new Complex(0, -sine(k));
        return new Waveform(name, BuildLevels(harmonics));
    }

    /// <param name="harmonics">By number; the real part belongs to the cosine, the negative imaginary part to the sine.</param>
    private static float[][] BuildLevels(Complex[] harmonics)
    {
        List<double[]> levels = [];
        for (int count = MostHarmonics; count >= 1; count /= 2)
        {
            Complex[] values = new Complex[TableSize];
            Array.Copy(harmonics, 1, values, 1, count);
            Transform(values, forward: false);
            levels.Add([.. values.Select(v => v.Real)]);
        }
        // One factor for all: no level clips, and the volume does not jump when another one is taken.
        double peak = levels.Max(level => level.Max(Math.Abs));
        return [.. levels.Select(level => level.Select(v => (float)(v / peak)).ToArray())];
    }

    /// <summary>Straight lines between few samples, averages of many.</summary>
    private static Complex[] Resample(IReadOnlyList<float> samples)
    {
        Complex[] table = new Complex[TableSize];
        double ratio = (double)samples.Count / TableSize;
        for (int i = 0; i < TableSize; i++)
        {
            double position = i * ratio;
            int index = (int)position;
            if (ratio <= 1)
            {
                double first = samples[index], second = samples[(index + 1) % samples.Count];
                table[i] = first + ((second - first) * (position - index));
            }
            else
            {
                int end = Math.Min(Math.Max(index + 1, (int)(position + ratio)), samples.Count);
                double sum = 0;
                for (int j = index; j < end; j++) sum += samples[j];
                table[i] = sum / (end - index);
            }
        }
        return table;
    }

    /// <summary>The fast Fourier transform, in place and not scaled. The length has to be a power of two.</summary>
    private static void Transform(Complex[] data, bool forward)
    {
        for (int i = 1, j = 0; i < data.Length; i++)
        {
            int bit = data.Length >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) (data[i], data[j]) = (data[j], data[i]);
        }
        for (int length = 2; length <= data.Length; length *= 2)
        {
            for (int k = 0; k < length / 2; k++)
            {
                var turn = Complex.FromPolarCoordinates(1, (forward ? -2 : 2) * Math.PI * k / length);
                for (int i = k; i < data.Length; i += length)
                {
                    Complex even = data[i], odd = data[i + (length / 2)] * turn;
                    data[i] = even + odd;
                    data[i + (length / 2)] = even - odd;
                }
            }
        }
    }
}
