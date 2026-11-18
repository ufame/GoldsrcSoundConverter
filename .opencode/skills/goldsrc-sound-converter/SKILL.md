---
name: goldsrc-sound-converter
description: Use when working anywhere in the GoldsrcSoundConverter repository — the WPF (.NET 10) utility that converts audio to Counter-Strike 1.6 / GoldSrc formats. Covers architecture and dependency rules (Core vs App), MVVM with CommunityToolkit conventions, DI composition, build/test/publish commands, FFmpeg bootstrap policy, CI and release flow, and where new code belongs.
---

# Goldsrc Sound Converter — правила работы с репозиторием

## Что это

WPF-утилита (`net10.0-windows`) для конвертации звуков и музыки в `.wav`/`.mp3`
для Counter-Strike 1.6 / GoldSrc. Конвертация через FFmpeg (скачивается при
первом запуске, проверка SHA-256), пакетная обработка, нормализация, редактор
волновой формы, прослушивание исходника/результата.

## Карта репозитория

| Путь | Что там |
|---|---|
| `src/GoldsrcSoundConverter.Core` (`net10.0`) | Бизнес-логика: `Audio/` (AudioConverter, BatchConverter, PeakNormalizer, PreviewCache, WaveformExtractor), `Ffmpeg/` (обвязка + манифест), `Files/` (ConversionPlanner, FileNameSanitizer, OutputPathResolver, InputFileDiscoverer), `Models/` (Cs16Preset, ConversionOptions), `Settings/` |
| `src/GoldsrcSoundConverter.App` (`net10.0-windows`) | WPF: `ViewModels/`, `Services/`, `Infrastructure/` (Audio/NAudio, FilePicker, Shell), `Controls/` (WaveformControl), `Composition/` (DI), `App.xaml.cs` (Generic Host) |
| `tests/GoldsrcSoundConverter.Core.Tests` | xUnit-тесты Core |
| `tests/GoldsrcSoundConverter.App.Tests` | xUnit-тесты App на fake-сервисах |
| `tests/Shared` | Общие фейки: FakeProcessRunner, TempDirectory |
| `publish.ps1` | Локальная сборка релиза |
| `.github/workflows/ci.yml`, `release.yml` | CI и релиз |

## Правила зависимостей (соблюдать всегда)

- Core **не знает** про WPF, диалоги, `Application.Current` и не запускает
  процессы напрямую — только через `IProcessRunner`.
- ViewModel не создаёт инфраструктуру (`new`) — только конструкторная инъекция.
- Application-сервисы (`ConversionService`, `ConversionRunController`) работают
  только с Core-моделями.
- `QueueItemViewModel` мутируют только presentation-сервисы (`QueueManager`,
  `WaveformLoader`, `QueueConversionPresenter`) и сама ViewModel.
- UI-специфичный код (DWM-тёмный заголовок, drag&drop, автоскролл журнала)
  живёт в `MainWindow.xaml.cs`.

## Конвенции кода

- MVVM: CommunityToolkit.Mvvm — `[ObservableProperty]`, `[RelayCommand]`;
  не смешивать с ручным `INotifyPropertyChanged`.
- Модели — `sealed record`; включены nullable и implicit usings; async-код —
  с `CancellationToken`.
- DI: регистрация только в `Composition/ServiceCollectionExtensions.AddGoldsrcSoundConverter()`.
  Оконные сервисы (QueueManager, ConversionRunController, ViewModel-ы, MainWindow) —
  `Scoped`: на окно создаётся scope в `App.OnStartup`.
- Сборка должна проходить **без предупреждений**: `AnalysisLevel=latest-recommended`,
  `EnforceCodeStyleInBuild` (CA1716 подавлен сознательно, имена `Stop` — контракт).
- Пользовательские тексты (UI, исключения) — на русском.

## Команды

```powershell
dotnet restore
dotnet build
dotnet test                                      # интеграционные пропустятся без FFmpeg
dotnet test --filter "Category!=Integration"     # только unit
dotnet test --filter "Category=Integration"      # нужен FFmpeg
.\publish.ps1 [-SkipTests] [-NoZip] [-Version x.y.z]
```

- Интеграционные тесты ищут FFmpeg: `GSC_FFMPEG` → `%LocalAppData%\GoldsrcSoundConverter\ffmpeg`
  → `PATH`; помечены категорией `Integration`.
- Тесты: xUnit; в Core дополнительно `Xunit.SkippableFact`.

## FFmpeg

- Версия зафиксирована в `src/GoldsrcSoundConverter.Core/Ffmpeg/ffmpeg.manifest.json`
  (version/url/sha256), встраивается как ресурс (`FfmpegManifestLoader`).
- Обновление версии — отдельное осознанное изменение: version, URL и checksum
  меняются вместе; CI читает тот же манифест.
- Пользователь может указать свой `ffmpeg.exe` в настройках.

## CI / релиз

- push/PR → `ci.yml`: restore, Release-сборка, полный прогон тестов (FFmpeg
  скачивается, SHA-256 проверяется, путь через `GSC_FFMPEG`).
- Тег `vX.Y.Z` → `release.yml`: `publish.ps1 -SkipTests` → GitHub Release с
  `GoldsrcSoundConverter-<версия>-win-x64.zip`.
- Версия — `<Version>` в `src/GoldsrcSoundConverter.App/GoldsrcSoundConverter.App.csproj`;
  `publish.ps1` без `-Version` читает её сам.

## Куда что добавлять

- Новый пресет → `Core/Models/Cs16Preset.cs` (`Cs16Presets.All`) + таблица пресетов
  в `README.md`.
- Новый параметр конвертации → `Core/Models/ConversionOptions.cs` (+ `Validate()`),
  при необходимости `Ffmpeg/` и UI настроек.
- Новый сервис → `App/Services` + регистрация в `ServiceCollectionExtensions`.
- Настройки → `Core/Settings/AppSettings.cs` + `SettingsStore`
  (`%AppData%\GoldsrcSoundConverter\settings.json`).
- Кастомный контрол → `App/Controls`.
- Новую UI-строку/пресет/правило — синхронизировать с `README.md` (он источник
  пользовательской документации).
