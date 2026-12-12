---
name: goldsrc-sound-converter
description: Use when working anywhere in the GoldsrcSoundConverter repository — the cross-platform Avalonia (.NET 10) utility that converts audio to Counter-Strike 1.6 / GoldSrc formats. Covers architecture and dependency rules (Core vs App), MVVM with CommunityToolkit conventions, DI composition, build/test/publish commands for Windows and Linux, FFmpeg platform manifests, CI and release flow, and where new code belongs.
---

# Goldsrc Sound Converter — правила работы с репозиторием

## Что это

Кроссплатформенная Avalonia 12 утилита (`net10.0`) для конвертации звуков и
музыки в `.wav`/`.mp3` для Counter-Strike 1.6 / GoldSrc. Конвертация через
FFmpeg (скачивается при первом запуске, проверка SHA-256), пакетная обработка,
нормализация, редактор волновой формы, прослушивание исходника/результата.
Поддерживаются Windows 10/11 и Linux x64 (X11/Wayland).

## Карта репозитория

| Путь | Что там |
|---|---|
| `src/GoldsrcSoundConverter.Core` (`net10.0`) | Бизнес-логика: `Audio/` (AudioConverter, BatchConverter, PeakNormalizer, PreviewCache, WaveformExtractor), `Ffmpeg/` (обвязка + платформенный манифест), `Files/` (ConversionPlanner, FileNameSanitizer, OutputPathResolver, InputFileDiscoverer, PathSemantics), `Models/`, `Settings/` |
| `src/GoldsrcSoundConverter.App` (`net10.0`) | Avalonia: `ViewModels/`, `Services/`, `Infrastructure/` (Audio/SoundFlow, FilePicker/StorageProvider, Shell), `Controls/` (WaveformControl), `Localization/` (ru/en resx, `LocalizationService`, `{loc:Tr}`), `Resources/Styles.axaml`, `Composition/` (DI), `App.axaml.cs` (Generic Host) |
| `tests/GoldsrcSoundConverter.Core.Tests` | xUnit-тесты Core |
| `tests/GoldsrcSoundConverter.App.Tests` | xUnit-тесты App на fake-сервисах |
| `tests/Shared` | Общие фейки: FakeProcessRunner, TempDirectory |
| `publish.ps1` | Локальная сборка релиза для `win-x64` или `linux-x64` |
| `packaging/linux` | `.desktop`-файл для Linux-архива |
| `.github/workflows/ci.yml`, `release.yml` | CI (Windows + Ubuntu) и релиз |
| `docs/avalonia-migration-plan.md` | История и критерии переезда с WPF |

## Правила зависимостей (соблюдать всегда)

- Core **не знает** про Avalonia, диалоги, `Application.Current` и не запускает
  процессы напрямую — только через `IProcessRunner`.
- ViewModel не создаёт инфраструктуру (`new`) — только конструкторная инъекция.
- Application-сервисы (`ConversionService`, `ConversionRunController`) работают
  только с Core-моделями.
- `QueueItemViewModel` мутируют только presentation-сервисы (`QueueManager`,
  `WaveformLoader`, `QueueConversionPresenter`) и сама ViewModel.
- UI-специфичный код (drag&drop, автоскролл журнала, размер окна) живёт в
  `MainWindow.axaml.cs`; файловые диалоги идут через Avalonia `StorageProvider`.
- Не добавлять WPF, `Microsoft.Win32` и NAudio. Звук — SoundFlow, пути — через
  `PathSemantics` (Windows регистронезависим, Linux регистрозависим).

## Конвенции кода

- MVVM: CommunityToolkit.Mvvm — `[ObservableProperty]`, `[RelayCommand]`;
  не смешивать с ручным `INotifyPropertyChanged`.
- Модели — `sealed record`; включены nullable и implicit usings; async-код —
  с `CancellationToken`.
- DI: регистрация только в `Composition/ServiceCollectionExtensions.AddGoldsrcSoundConverter()`.
  Оконные сервисы (QueueManager, ConversionRunController, ViewModel-ы, MainWindow) —
  `Scoped`: на окно создаётся scope в `App.OnFrameworkInitializationCompleted`.
- XAML — Avalonia 12 с compiled bindings: `x:DataType` на окне и шаблонах.
- Сборка должна проходить **без предупреждений**: `AnalysisLevel=latest-recommended`,
  `EnforceCodeStyleInBuild` (CA1716 подавлен сознательно, имена `Stop` — контракт).
- UI-тексты — только через `App/Localization/Strings.resx` (ru, нейтральный) и
  `Strings.en.resx`; в XAML — `{loc:Tr Key}`, в коде — `ILocalizationService`.
  Сообщения Core пока остаются на русском (осознанный UI-only этап).

## Команды

```powershell
dotnet restore
dotnet build
dotnet test                                      # интеграционные пропустятся без FFmpeg
dotnet test --filter "Category!=Integration"     # только unit
dotnet test --filter "Category=Integration"      # нужен FFmpeg
.\publish.ps1 [-SkipTests] [-NoZip] [-Version x.y.z] [-Runtime win-x64|linux-x64]
```

- Интеграционные тесты ищут FFmpeg: `GSC_FFMPEG` → `%LocalAppData%\GoldsrcSoundConverter\ffmpeg`
  (Windows) или `~/.local/share/GoldsrcSoundConverter/ffmpeg` (Linux) → `PATH`;
  помечены категорией `Integration`.
- Тесты: xUnit; в Core дополнительно `Xunit.SkippableFact`.

## FFmpeg

- Версия и платформы зафиксированы в
  `src/GoldsrcSoundConverter.Core/Ffmpeg/ffmpeg.manifest.json`
  (`version` + `platforms.win-x64`/`linux-x64`: url, sha256, archive, binaries).
- Манифест встраивается как ресурс (`FfmpegManifestLoader`); CI читает тот же файл.
- Windows — zip от gyan.dev, Linux — статический `tar.xz` от FFmpeg-Builds.
  Распаковка через SharpCompress; Linux-бинарникам выставляется `+x`.
- Обновление версии — отдельное осознанное изменение: version, URL и checksums
  меняются вместе.
- Пользователь может указать свой `ffmpeg`/`ffmpeg.exe` или папку `bin` в настройках.

## CI / релиз

- push/PR → `ci.yml`: матрица `windows-latest`/`ubuntu-latest`, restore,
  Release-сборка, полный прогон тестов; FFmpeg скачивается по платформенному
  манифесту, SHA-256 проверяется, путь через `GSC_FFMPEG`.
- Тег `vX.Y.Z` → `release.yml`: матрица публикует `win-x64` и `linux-x64`,
  затем GitHub Release получает оба архива.
- Версия — `<Version>` в `src/GoldsrcSoundConverter.App/GoldsrcSoundConverter.App.csproj`;
  `publish.ps1` без `-Version` читает её сам.

## Куда что добавлять

- Новый пресет → `Core/Models/Cs16Preset.cs` (`Cs16Presets.All`) + ключ
  `Preset_<id>` в обоих resx + таблица пресетов в `README.md`.
- Новый параметр конвертации → `Core/Models/ConversionOptions.cs` (+ `Validate()`),
  при необходимости `Ffmpeg/` и UI настроек.
- Новый эффект выбранного файла → `Core/Models/AudioEffects.cs`, `FfmpegArguments`,
  `ConversionJob`/`ConversionWorkItem`, `QueueItemViewModel` и панель эффектов в
  `MainWindow.axaml`. Эффекты применяются в `▶ Результат` и при конвертации,
  но не в исходном `▶ Играть`.
- Новый сервис → `App/Services` + регистрация в `ServiceCollectionExtensions`.
- Настройки → `Core/Settings/AppSettings.cs` + `SettingsStore`
  (`%AppData%\GoldsrcSoundConverter\settings.json` на Windows,
  `~/.config/GoldsrcSoundConverter/settings.json` на Linux).
- Кастомный контрол → `App/Controls` + стили в `Resources/Styles.axaml`.
- Новую UI-строку — в оба resx (`Strings.resx` + `Strings.en.resx`) с одинаковыми
  ключом и нумерованными плейсхолдерами; пресет/правило — синхронизировать с
  `README.md` (он источник пользовательской документации).
