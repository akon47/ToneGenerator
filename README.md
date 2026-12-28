🌏 [한국어](./README-ko.md)

# Tone Generator

A tone audio generation program that can be used in situations where testing of audio equipment or other constant audio signals are required.
Set the frequency and the volume with the sliders, or type the exact value.

## 🖼️ Screenshot
<p>
  <img src="docs/dark-en.png" width="360" alt="">
  <img src="docs/light-en.png" width="360" alt="">
</p>

## ✨ Features
- Sine, square, triangle and sawtooth waves, or your own, from 1 Hz to 20,000 Hz. The slider gives every octave the same width; the arrow keys move it by 1 Hz.
- Starting, stopping and changing the tone never clicks.
- Plays on the default output device of Windows and follows it when you switch devices.
- Light, dark and high-contrast themes (or whatever Windows uses) and an optional glass background, from the palette button in the title bar.
- English and Korean, by the display language of Windows.

## 〰️ Your own waveform
The folder button next to the waveform loads one period from a file:
- **WAV**: the whole file is one period (left channel, up to 100,000 samples).
- **CSV or text**: numbers separated by line breaks, spaces, commas or semicolons, with a point as the decimal separator. If every line has two numbers, the first is the time and the second the value.

```
0
1
0.5
-1
```
The size of the numbers does not matter: the average is taken out and the peak becomes full scale. Overtones above 24 kHz are left out, as they would be heard as wrong tones.

## 📥 Download
Get `ToneGenerator_x.y.z_Portable.zip` from [Releases](https://github.com/akon47/ToneGenerator/releases), unzip it and start `ToneGenerator.exe`. Nothing has to be installed (Windows 10 or later, 64-bit).

## 🔨 Build
With the [.NET 10 SDK](https://dotnet.microsoft.com/download):
```
dotnet run --project ToneGenerator
dotnet test
```

## 📦 Third party libraries
- NAudio: https://github.com/naudio/NAudio

## 🐞 Bug Report
If you find a bug, please report to us posting [issues](https://github.com/akon47/ToneGenerator/issues) on GitHub.
