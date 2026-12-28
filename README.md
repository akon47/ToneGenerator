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
- A sine wave from 1 Hz to 20,000 Hz. The slider gives every octave the same width; the arrow keys move it by 1 Hz.
- Starting, stopping and changing the tone never clicks.
- Plays on the default output device of Windows and follows it when you switch devices.
- Light, dark and high-contrast themes (or whatever Windows uses) and an optional glass background, from the palette button in the title bar.
- English and Korean, by the display language of Windows.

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
