---
name: goldsrc-audio-formats
description: Use when touching GoldSrc / Counter-Strike 1.6 audio rules in this project — presets, sample rates, bit depth, mono/stereo constraints for 3D sounds, CBR MP3 without ID3v2 tags, peak normalization defaults, and ASCII/translit filename policy. Load before editing Cs16Preset(s), ConversionOptions, FfmpegArguments, PeakNormalizer, or FileNameSanitizer.
---

# GoldSrc / CS 1.6 — правила аудиоформатов

Домен-справка проекта. Источник истины в коде: `Core/Models/Cs16Preset.cs`,
`Core/Models/ConversionOptions.cs`, `Core/Ffmpeg/FfmpegArguments.cs`,
`Core/Audio/PeakNormalizer.cs`, `Core/Files/FileNameSanitizer.cs`.

## Ограничения движка GoldSrc

- WAV — только PCM 8/16-bit. Гарантированные частоты: 11025 и 22050 Hz
  (44100 движок может ресемплить сам).
- 3D/позиционные звуки (`sound/`, `ambient_generic`, `spk`) обязаны быть **mono** —
  stereo для позиционки не работает.
- Музыка играется командой `mp3 play`: MP3 только **CBR** (VBR движок не
  поддерживает) и **без ID3v2-тегов**.
- Куда класть результат: WAV → `<game>\cstrike\sound\...`,
  MP3 → `<game>\cstrike\mp3\...`.

## Пресеты (`Cs16Presets.All`)

| Id | Параметры | Назначение |
|---|---|---|
| `wav-sound` | 22050 Hz, 16-bit, mono | звуки в `sound/` (по умолчанию для WAV) |
| `wav-voice` | 11025 Hz, 16-bit, mono | голос/UI, старые звуки Half-Life |
| `wav-lite` | 22050 Hz, 8-bit, mono | минимальный размер (8-bit PCM) |
| `wav-stereo` | 44100 Hz, 16-bit, stereo | только 2D-звуки |
| `mp3-music` | 44100 Hz, CBR 128k, stereo | музыка (по умолчанию для MP3) |
| `mp3-music-hq` | 44100 Hz, CBR 192k, stereo | музыка с запасом по качеству |
| `mp3-voice` | 22050 Hz, CBR 64k, mono | длинные записи, радио |
| `custom` | любые параметры | `Cs16Presets.Match` находит пресет по параметрам |

`DefaultFor(Format)`: WAV → `wav-sound`, MP3 → `mp3-music`.

## FFmpeg-аргументы (не ломать контракт)

- WAV: `-c:a pcm_u8` для 8-bit, `pcm_s16le` для 16-bit.
- MP3: `libmp3lame`, `-b:a <N>k` (CBR), `-write_xing 1`,
  `-id3v2_version 0`, `-write_id3v1 0`, `-map_metadata -1` — это гарантирует
  CBR без тегов. Не заменять на VBR-флаги (`-q:a`) и не включать ID3.
- Обрезка: `-ss` до `-i`, затем `-t`; измерение громкости — `volumedetect`;
  волновая форма — сырой `s16le` в pipe.

## Валидация (`ConversionOptions.Validate`)

- `Parallelism` 1..16; MP3 bitrate 32..320 kbps; нормализация target −60..0 dB;
  max gain 0..96 dB. Значения вне диапазона бросают `ArgumentOutOfRangeException`.

## Нормализация пика (`PeakNormalizer`)

- Константы: target −0.3 dBFS, max gain 24 dB, порог тишины −70 dB.
- Если пик ниже порога тишины или gain ≤ +0.01 dB — усиление не применяется.

## Имена файлов (`FileNameSanitizer`)

- ASCII-транслит кириллицы, нижний регистр, недопустимые символы → `_`,
  схлопывание повторов, обрезка до 100 символов.
- Зарезервированные DOS-имена (CON, PRN, COM1, LPT1, …) получают префикс `_`.
- Структура папок сохраняется; при совпадении имён — `CollisionPolicy`
  (rename/overwrite/skip, по умолчанию rename).

## При изменениях

- Меняешь пресеты/дефолты — синхронизируй таблицу пресетов в `README.md`
  и проверь `Cs16Presets.Match` / `DefaultFor`.
- Любые изменения этого слоя должны покрываться тестами в
  `tests/GoldsrcSoundConverter.Core.Tests` (тесты — часть контракта).
