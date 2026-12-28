using System.Globalization;
using System.IO;
using NAudio.Wave;

namespace ToneGenerator.Audio;

/// <summary>Reads one period of a wave from a file: a WAV file, or a text file with numbers.</summary>
public static class WaveformFile
{
    /// <summary>More than this is a recording, not one period.</summary>
    public const int MostSamples = 100_000;

    private const long MostTextBytes = 8 * 1024 * 1024;

    private static readonly char[] Separators = [',', ';', '\t', ' '];

    /// <exception cref="InvalidDataException">The file has no usable wave; the message says why.</exception>
    /// <exception cref="IOException">The file cannot be read.</exception>
    public static Waveform Load(string path)
    {
        var samples = Path.GetExtension(path).Equals(".wav", StringComparison.OrdinalIgnoreCase) ? ReadWav(path) : ReadText(path);
        return Waveform.FromPeriod(Path.GetFileNameWithoutExtension(path), samples);
    }

    private static List<float> ReadWav(string path)
    {
        try
        {
            using WaveFileReader reader = new(path);
            var provider = reader.ToSampleProvider();
            int channels = provider.WaveFormat.Channels;
            float[] frame = new float[channels * 1024];
            List<float> samples = [];
            for (int read; (read = provider.Read(frame, 0, frame.Length)) > 0;)
            {
                for (int i = 0; i + channels <= read; i += channels) samples.Add(Finite(frame[i])); // the left channel
                if (samples.Count > MostSamples) throw new InvalidDataException(Texts.TooLong);
            }
            return samples;
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException or NotSupportedException or EndOfStreamException or OverflowException)
        {
            throw new InvalidDataException(Texts.NotAWave, ex);
        }
    }

    /// <summary>
    /// Numbers separated by line breaks, spaces, commas or semicolons. When every line is a pair, as in the table of a
    /// waveform editor, the first number is the time and the second one the value. Lines with other text are headings.
    /// </summary>
    private static List<float> ReadText(string path)
    {
        if (new FileInfo(path).Length > MostTextBytes) throw new InvalidDataException(Texts.TooLong);

        List<float[]> rows = [];
        int count = 0;
        foreach (string line in File.ReadLines(path))
        {
            string[] fields = line.Split(Separators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            float[] row = new float[fields.Length];
            bool numbers = fields.Length > 0;
            for (int i = 0; i < fields.Length && numbers; i++)
                numbers = float.TryParse(fields[i], NumberStyles.Float, CultureInfo.InvariantCulture, out row[i]) && float.IsFinite(row[i]);
            if (!numbers) continue;
            rows.Add(row);
            if ((count += row.Length) > MostSamples * 2) throw new InvalidDataException(Texts.TooLong);
        }
        if (rows.Count == 0) throw new InvalidDataException(Texts.NotAWave);

        bool pairs = rows.Count > 1 && rows.TrueForAll(row => row.Length == 2);
        List<float> samples = pairs ? [.. rows.Select(row => row[1])] : [.. rows.SelectMany(row => row)];
        return samples.Count <= MostSamples ? samples : throw new InvalidDataException(Texts.TooLong);
    }

    private static float Finite(float value) => float.IsFinite(value) ? value : throw new InvalidDataException(Texts.NotAWave);
}
