# Goldsrc Sound Converter

**English** · [Русский](README.md)

![Goldsrc Sound Converter interface in English](assets/preview-en.png)

A Windows and Linux utility that converts sounds and music into formats playable
in **Counter-Strike 1.6 / GoldSrc** (`.wav` and `.mp3`).

Parameters are selected automatically from engine presets. The app supports batch
processing, volume normalization, waveform trimming, and source/result playback
directly in the UI.

## Requirements

- Windows 10/11 or Linux x64 (glibc 2.28+, X11 or Wayland).
- Internet access on the first conversion: the app downloads FFmpeg itself
  (a pinned version with SHA-256 verification) to
  `%LocalAppData%\GoldsrcSoundConverter\ffmpeg` on Windows or
  `~/.local/share/GoldsrcSoundConverter/ffmpeg` on Linux. You can also specify
  your own `ffmpeg` in the settings.
- .NET 10 SDK to build from source.

Minimal Linux systems need `libicu`, `libfontconfig1`, `libfreetype6`,
`libx11-6`, `libxrandr2`, `libxi6`, `libgl1`, `libegl1`, `libxkbcommon0`;
playback needs ALSA or PulseAudio. A regular Ubuntu Desktop already has them.

## Quick start

1. Add files or folders (buttons or drag and drop; folders are scanned recursively).
2. Choose the **WAV** or **MP3** format and a preset.
3. Set the output folder.
4. Click **▶ Start conversion**.

## Presets (GoldSrc / CS 1.6)

| Preset | Parameters | Use for |
| --- | --- | --- |
| WAV — sounds | 22050 Hz, 16-bit, mono | server sounds (`sound/`), 3D via `ambient_generic`, `spk` |
| WAV — voice/UI | 11025 Hz, 16-bit, mono | voice, UI, older Half-Life sounds |
| WAV — compact | 22050 Hz, 8-bit, mono | smallest size, 8-bit PCM |
| WAV — music/2D | 44100 Hz, 16-bit, stereo | 2D sounds only (3D sounds must be mono) |
| MP3 — music | 44100 Hz, CBR 128k, stereo | music in `mp3/`, `mp3 play` command |
| MP3 — music HQ | 44100 Hz, CBR 192k, stereo | music when you need extra quality headroom |
| MP3 — voice/radio | 22050 Hz, CBR 64k, mono | long recordings, radio |

MP3 is written in **CBR** (the engine does not support VBR) and **without ID3v2
tags**. For `sound/`, mono is used by default: stereo does not work for positional
3D sounds. GoldSrc reliably supports 8/16-bit PCM and 11025/22050 Hz sample rates
(44100 Hz may be resampled by the engine).

## Interface languages

- Russian (neutral language and fallback) and English.
- On first launch the system language is used; if it is not supported, Russian is
  used. The language selector is in the bottom bar; changes apply immediately and
  are saved to `settings.json`.
- Core messages (part of the log, FFmpeg download, error details) remain in
  Russian for now; the app UI and statuses are localized.
- How to add a language: [docs/localization.md](docs/localization.md).

## Features

- Multi-threaded batch conversion, progress, ETA, cancellation, logging, and
  continuing after individual file errors.
- Peak normalization (default target −0.3 dBFS, gain limit 24 dB).
- Effects for the selected file: fade in/out up to 10 seconds and pitch shift
  ±12 semitones while preserving duration. Applied during conversion and in
  **▶ Result**; **▶ Play** plays the source without processing.
- Editor: waveform; click sets the cursor, drag selects a range, and the edges
  can be dragged; selection playback stops exactly at its boundaries; source and
  result playback with trim.
- ASCII names (Cyrillic transliteration), lowercase names, preserving folder
  structure, and name-collision policies (rename/overwrite/skip).
- Settings and window size are saved to
  `%AppData%\GoldsrcSoundConverter\settings.json` on Windows or
  `~/.config/GoldsrcSoundConverter/settings.json` on Linux.

## Input formats

Anything FFmpeg can decode: wav, mp3, ogg/opus, flac, m4a/aac, wma, aiff, ac3, wv,
ape, as well as audio tracks from mp4/mkv/mov/avi/webm.

## Build

```powershell
dotnet build
dotnet test
.\publish.ps1                          # tests + self-contained single-file exe + zip (win-x64)
.\publish.ps1 -SkipTests               # without running tests
.\publish.ps1 -Version 2.0.0           # version without editing csproj
.\publish.ps1 -Runtime linux-x64       # Linux binary + tar.gz
.\publish.ps1 -NoZip                   # only the publish/<rid> folder
```

Release output:

- `publish/win-x64/GoldsrcSoundConverter.exe`: self-contained single-file exe;
  .NET is not required on the user's machine; FFmpeg is still downloaded on the
  first conversion.
- `publish/GoldsrcSoundConverter-<version>-win-x64.zip`: exe and the Russian
  `Как пользоваться.txt` guide;
- `publish/linux-x64/GoldsrcSoundConverter`: self-contained Linux binary;
- `publish/GoldsrcSoundConverter-<version>-linux-x64.tar.gz`: binary, `.desktop`
  file, icon, and the Russian `README-linux.txt`.

Before publishing, the `publish/<rid>` folder is fully cleaned; debug symbols and
localization folders are not created. The Linux binary in the archive has `+x`
permissions.

## Architecture

```
Core  — business logic: AudioConverter/BatchConverter/ConversionPlanner,
        InputFileDiscoverer, FFmpeg wrapper and platform manifest,
        settings, presets, waveform, preview cache.
        Does not depend on a UI framework.

App   — Avalonia 12 and platform integrations:
        ViewModels/{MainViewModel, QueueItemViewModel};
        Services/{ConversionService, ConversionRunController, QueueManager,
                  PlaybackCoordinator, WaveformLoader, PresetCatalog,
                  ConversionRequestFactory, LogBuffer};
        Infrastructure/{Audio (SoundFlow), FilePicker (StorageProvider), Shell};
        Controls/WaveformControl — custom control;
        Localization/LocalizationService — ru/en resources and language switching;
        Composition/ServiceCollectionExtensions — DI composition,
        App.axaml.cs — Generic Host and Avalonia lifetime.

Tests — GoldsrcSoundConverter.Core.Tests (net10.0) and
        GoldsrcSoundConverter.App.Tests (net10.0) using fake services;
        integration tests with real FFmpeg are marked with the Integration
        category and are skipped when FFmpeg is unavailable.
```

Dependency rules:

- Core knows nothing about Avalonia, dialogs, `Application.Current`, and does not
  launch processes directly.
- ViewModels do not create infrastructure (`new`); they receive services through
  the constructor.
- Application services (`ConversionService`, `ConversionRunController`) work only
  with Core models; `QueueItemViewModel` is mutated only by presentation services
  (`QueueManager`, `WaveformLoader`, `QueueConversionPresenter`) and the ViewModel
  itself.
- UI-specific code (drag and drop, log auto-scroll, window size) stays in
  `MainWindow.axaml.cs`; file dialogs go through `StorageProvider`.

## Development

```powershell
dotnet restore
dotnet build
dotnet test                                      # all tests; integration tests are skipped without FFmpeg
dotnet test --filter "Category!=Integration"     # unit tests only
dotnet test --filter "Category=Integration"      # integration tests only (requires FFmpeg)
```

Integration tests look for FFmpeg in `GSC_FFMPEG`, then in
`%LocalAppData%\GoldsrcSoundConverter\ffmpeg` (Windows) or
`~/.local/share/GoldsrcSoundConverter/ffmpeg` (Linux), then in `PATH`.
On Linux, CI uses FFmpeg from the same platform manifest.

The project enables `AnalysisLevel=latest-recommended` and
`EnforceCodeStyleInBuild`; the build must be warning-free
(CA1716 is suppressed intentionally: `Stop` names are part of the contract).

Avalonia migration and Linux release plan:
[docs/avalonia-migration-plan.md](docs/avalonia-migration-plan.md).

## FFmpeg policy

The FFmpeg version is pinned in
`src/GoldsrcSoundConverter.Core/Ffmpeg/ffmpeg.manifest.json`
(version + platform sections `win-x64`/`linux-x64` with url, sha256, archive
format, and binary names). The manifest is embedded into the build as a resource
(`FfmpegManifestLoader`). Windows uses the gyan.dev zip build; Linux uses a static
FFmpeg-Builds `tar.xz` build. Both archives are always verified with SHA-256, and
Linux binaries are marked `+x`. Updating the version is a separate conscious
change: version, URL, and checksums change together; CI reads the same manifest.

## Continuous integration

`.github/workflows/ci.yml` runs restore, a Release build, and the full test suite
(including integration tests) on Windows and Ubuntu for every push and pull
request. CI downloads the same pinned FFmpeg build for its platform, verifies
SHA-256, and passes the path through `GSC_FFMPEG`.

## Release

A tag such as `v2.0.0` triggers `.github/workflows/release.yml`: the workflow
builds both archives with `publish.ps1 -SkipTests -Runtime <rid>` and creates a
GitHub Release with `GoldsrcSoundConverter-<version>-win-x64.zip` and
`GoldsrcSoundConverter-<version>-linux-x64.tar.gz`. The same archives can be built
locally with `.\publish.ps1 -Version 2.0.0` and
`.\publish.ps1 -Version 2.0.0 -Runtime linux-x64`.
