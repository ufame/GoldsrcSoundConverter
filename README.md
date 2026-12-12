# Goldsrc Sound Converter

**Русский** · [English](README.en.md)

![Интерфейс Goldsrc Sound Converter с русским языком](assets/preview.png)

Утилита для Windows и Linux, которая конвертирует любые звуки и музыку в форматы,
пригодные для воспроизведения в **Counter-Strike 1.6 / GoldSrc** (`.wav` и `.mp3`).

Параметры подбираются автоматически по пресетам движка, поддерживается пакетная
обработка, нормализация громкости, обрезка по волновой форме и прослушивание
исходника/результата прямо в программе.

## Требования

- Windows 10/11 или Linux x64 (glibc 2.28+, X11 или Wayland).
- Интернет при первом запуске конвертации — программа сама скачает FFmpeg
  (фиксированная версия с проверкой SHA-256) в
  `%LocalAppData%\GoldsrcSoundConverter\ffmpeg` на Windows или
  `~/.local/share/GoldsrcSoundConverter/ffmpeg` на Linux. Можно вместо этого
  указать свой `ffmpeg` в настройках.
- Для сборки из исходников — .NET 10 SDK.

На минимальных Linux-системах нужны `libicu`, `libfontconfig1`, `libfreetype6`,
`libx11-6`, `libxrandr2`, `libxi6`, `libgl1`, `libegl1`, `libxkbcommon0`;
для прослушивания — ALSA или PulseAudio. На обычном Ubuntu Desktop они уже есть.

## Быстрый старт

1. Добавьте файлы или папки (кнопки или drag&drop, папки обходятся рекурсивно).
2. Выберите формат **WAV** или **MP3** и пресет.
3. Укажите папку результатов.
4. Нажмите **▶ Начать конвертацию**.

## Пресеты (GoldSrc / CS 1.6)

| Пресет | Параметры | Для чего |
| --- | --- | --- |
| WAV — звуки | 22050 Hz, 16-bit, mono | серверные звуки (`sound/`), 3D через `ambient_generic`, `spk` |
| WAV — голос/UI | 11025 Hz, 16-bit, mono | голос, интерфейс, старые звуки Half-Life |
| WAV — экономичный | 22050 Hz, 8-bit, mono | минимальный размер, 8-bit PCM |
| WAV — музыка/2D | 44100 Hz, 16-bit, stereo | только 2D-звуки (3D-звуки должны быть mono) |
| MP3 — музыка | 44100 Hz, CBR 128k, stereo | музыка в `mp3/`, команда `mp3 play` |
| MP3 — музыка HQ | 44100 Hz, CBR 192k, stereo | музыка, если нужен запас по качеству |
| MP3 — голос/радио | 22050 Hz, CBR 64k, mono | длинные записи, радио |

MP3 пишется в **CBR** (VBR движок не поддерживает) и **без ID3v2-тегов**.
Для `sound/` по умолчанию используется mono — stereo не работает для позиционных
3D-звуков. Движок GoldSrc гарантированно поддерживает 8/16-bit PCM и частоты
11025/22050 Hz (44100 движок может ресемплить сам).

## Языки интерфейса

- Русский (нейтральный язык и fallback) и английский.
- При первом запуске выбирается язык системы; если он не поддерживается —
  русский. Переключатель языка находится в нижней панели, применяется сразу и
  сохраняется в `settings.json`.
- Сообщения Core (часть журнала, загрузка FFmpeg, детали ошибок) пока остаются на
  русском; интерфейс и статусы приложения локализованы.
- Как добавить язык: [docs/localization.md](docs/localization.md).

## Возможности

- Пакетная конвертация в несколько потоков, прогресс, ETA, отмена, журнал и
  продолжение при ошибках отдельных файлов.
- Нормализация пика (по умолчанию цель −0.3 dBFS, ограничение усиления 24 dB).
- Эффекты для выбранного файла: fade in/out до 10 секунд и сдвиг тона ±12
  полутонов с сохранением длительности. Применяются при конвертации и в
  «▶ Результат»; «▶ Играть» проигрывает исходник без обработки.
- Редактор: волновая форма; клик ставит курсор, протяжка выделяет диапазон, границы
  можно тянуть мышью; прослушивание выделенного обрывается точно по его границам;
  воспроизведение исходника и результата с обрезкой.
- ASCII-имена (транслит кириллицы), нижний регистр, сохранение структуры папок,
  политики при совпадении имён (переименовать/перезаписать/пропустить).
- Настройки и размер окна сохраняются в `%AppData%\GoldsrcSoundConverter\settings.json`
  на Windows или `~/.config/GoldsrcSoundConverter/settings.json` на Linux.

## Входные форматы

Всё, что декодирует FFmpeg: wav, mp3, ogg/opus, flac, m4a/aac, wma, aiff, ac3, wv,
ape, а также аудиодорожки из mp4/mkv/mov/avi/webm.

## Сборка

```powershell
dotnet build
dotnet test
.\publish.ps1                          # тесты + self-contained single-file exe + zip (win-x64)
.\publish.ps1 -SkipTests               # без прогона тестов
.\publish.ps1 -Version 2.0.0           # версия без правки csproj
.\publish.ps1 -Runtime linux-x64       # Linux-бинарник + tar.gz
.\publish.ps1 -NoZip                   # только папка publish/<rid>
```

Результат релиза:

- `publish/win-x64/GoldsrcSoundConverter.exe` — автономный (self-contained),
  .NET у пользователя не требуется; FFmpeg по-прежнему скачивается при первом
  запуске конвертации;
- `publish/GoldsrcSoundConverter-<версия>-win-x64.zip` — exe и инструкция
  «Как пользоваться.txt»;
- `publish/linux-x64/GoldsrcSoundConverter` — автономный Linux-бинарник;
- `publish/GoldsrcSoundConverter-<версия>-linux-x64.tar.gz` — бинарник,
  `.desktop`, иконка и `README-linux.txt`.

Перед публикацией папка `publish/<rid>` полностью очищается, символы отладки
и папки локализаций не создаются. Linux-бинарник в архиве имеет права `+x`.

## Архитектура

```
Core  — бизнес-логика: AudioConverter/BatchConverter/ConversionPlanner,
        InputFileDiscoverer, Ffmpeg-обвязка и платформенный манифест FFmpeg,
        настройки, пресеты, волновая форма, кэш предпросмотра.
        Не зависит от UI-фреймворка.

App   — Avalonia 12 и платформенные интеграции:
        ViewModels/{MainViewModel, QueueItemViewModel};
        Services/{ConversionService, ConversionRunController, QueueManager,
                  PlaybackCoordinator, WaveformLoader, PresetCatalog,
                  ConversionRequestFactory, LogBuffer};
        Infrastructure/{Audio (SoundFlow), FilePicker (StorageProvider), Shell};
        Controls/WaveformControl — кастомный контрол;
        Localization/LocalizationService — ru/en-ресурсы и переключение языка;
        Composition/ServiceCollectionExtensions — DI-композиция,
        App.axaml.cs — Generic Host и Avalonia lifetime.

Tests — GoldsrcSoundConverter.Core.Tests (net10.0) и
        GoldsrcSoundConverter.App.Tests (net10.0) на fake-сервисах;
        интеграционные тесты с реальным FFmpeg помечены категорией Integration
        и пропускаются, если FFmpeg недоступен.
```

Правила зависимостей:

- Core не знает про Avalonia, диалоги, `Application.Current` и не запускает процессы напрямую.
- ViewModel не создаёт инфраструктуру (`new`), а получает сервисы через конструктор.
- Application-сервисы (`ConversionService`, `ConversionRunController`) работают только с
  Core-моделями; `QueueItemViewModel` мутируют только presentation-сервисы (`QueueManager`,
  `WaveformLoader`, `QueueConversionPresenter`) и сама ViewModel.
- UI-специфичный код (drag&drop, автоскролл журнала, размер окна) остаётся в
  `MainWindow.axaml.cs`; файловые диалоги идут через `StorageProvider`.

## Разработка

```powershell
dotnet restore
dotnet build
dotnet test                                      # всё, интеграционные пропустятся без FFmpeg
dotnet test --filter "Category!=Integration"     # только unit-тесты
dotnet test --filter "Category=Integration"      # только интеграционные (нужен FFmpeg)
```

Интеграционные тесты ищут FFmpeg в переменной `GSC_FFMPEG`, затем в
`%LocalAppData%\GoldsrcSoundConverter\ffmpeg` (Windows) или
`~/.local/share/GoldsrcSoundConverter/ffmpeg` (Linux), затем в `PATH`.
На Linux CI использует FFmpeg из того же платформенного манифеста.

В проекте включены `AnalysisLevel=latest-recommended` и
`EnforceCodeStyleInBuild`; сборка должна проходить без предупреждений
(CA1716 подавлен: имена вида `Stop` заданы контрактами).

План переезда интерфейса на Avalonia и выпуска Linux-версии:
[docs/avalonia-migration-plan.md](docs/avalonia-migration-plan.md).

## Политика FFmpeg

Версия FFmpeg зафиксирована в `src/GoldsrcSoundConverter.Core/Ffmpeg/ffmpeg.manifest.json`
(version + платформенные секции `win-x64`/`linux-x64` с url, sha256, форматом
архива и именами бинарников). Манифест встраивается в сборку как ресурс
(`FfmpegManifestLoader`). Windows использует zip-сборку gyan.dev, Linux —
статическую `tar.xz` сборку FFmpeg-Builds; оба архива всегда проверяются по
SHA-256, Linux-бинарникам выставляется `+x`. Обновление версии — отдельное
осознанное изменение: version, URL и checksums меняются вместе; CI читает тот
же манифест.

## Непрерывная интеграция

`.github/workflows/ci.yml` на каждый push и pull request выполняет restore,
Release-сборку и полный прогон тестов (включая интеграционные) на Windows и
Ubuntu. CI скачивает ту же зафиксированную сборку FFmpeg для своей платформы,
проверяет SHA-256 и передаёт путь через `GSC_FFMPEG`.

## Релиз

Тег вида `v2.0.0` запускает `.github/workflows/release.yml`: workflow собирает
оба архива через `publish.ps1 -SkipTests -Runtime <rid>` и создаёт GitHub Release
с `GoldsrcSoundConverter-<версия>-win-x64.zip` и
`GoldsrcSoundConverter-<версия>-linux-x64.tar.gz`. Локально те же архивы дают
`.\publish.ps1 -Version 2.0.0` и `.\publish.ps1 -Version 2.0.0 -Runtime linux-x64`.
