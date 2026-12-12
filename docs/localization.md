# Локализация интерфейса

Приложение поддерживает русский и английский интерфейс. Русский — нейтральный
язык и fallback; английский поставляется как satellite-ресурс.

## Где лежат строки

- `src/GoldsrcSoundConverter.App/Localization/Strings.resx` — русский (нейтральный).
- `src/GoldsrcSoundConverter.App/Localization/Strings.en.resx` — английский.
- `src/GoldsrcSoundConverter.App/Localization/LocalizationService.cs` — выбор языка,
  культура, `Get`/`Format`, список поддерживаемых языков.
- `src/GoldsrcSoundConverter.App/Localization/LocalizeExtension.cs` — XAML-расширение.

Core пока не локализован: сообщения `AudioConverter`, `AudioProbe`,
`FfmpegBootstrapper` и валидации остаются на русском. В английском интерфейсе они
могут появляться в журнале и деталях ошибок как технические сообщения.

## XAML

Добавьте namespace:

```xml
xmlns:loc="using:GoldsrcSoundConverter.App.Localization"
```

Использование:

```xml
<Button Content="{loc:Tr Main_AddFiles}" />
<TextBlock Text="{loc:Tr Status_Ready}" />
```

При смене языка привязка обновляется автоматически: расширение подписано на
`LocalizationService.Revision`.

## Код

```csharp
var text = _localization["Status_Ready"];
var message = _localization.Format("Status_FilesAdded", count);
```

В App-сервисах и ViewModel-ях используется инжектированный `ILocalizationService`.
Статические места вроде `PreviewDecoder` берут `LocalizationService.Current`.

## Как добавить язык

1. Скопируйте `Strings.en.resx` в `Strings.<код>.resx` и переведите значения.
2. В `LocalizationService.SupportedLanguages` добавьте:
   ```csharp
   new("<код>", "<родное название>", "<культура форматирования>"),
   ```
   Например: `new("de", "Deutsch", "de-DE")`.
3. Добавьте код языка в `SatelliteResourceLanguages` в
   `GoldsrcSoundConverter.App.csproj` (сейчас там `en`).
4. Запустите тесты локализации:
   ```powershell
   dotnet test --filter FullyQualifiedName~LocalizationTests
   ```
5. Проверьте `publish.ps1`: satellite-ресурс языка должен попасть в single-file
   сборку. Если нет — добавьте папку языка в архив или вернитесь к обсуждению
   embedded-ресурсов.

## Правила ключей

- `Main_*` — главное окно и панель инструментов.
- `Output_*` — формат, пресет, папка и параметры вывода.
- `Processing_*` — обработка файлов.
- `Queue_*` — очередь и её колонки.
- `Editor_*` — вкладка редактора.
- `Status_*` — статусы и сообщения.
- `Log_*` — записи журнала.
- `Dialog_*` — заголовки диалогов.
- `Preset_<id>` — названия пресетов.
- `Units_*` / `Queue_*Format` — единицы и форматы.

Плейсхолдеры — только нумерованные: `{0}`, `{1}`. Не меняйте их при переводе:
тест `LocalizationTests.RussianAndEnglishResourcesHaveSameKeysAndPlaceholders`
проверяет совпадение ключей и плейсхолдеров.

Плюрализацию стараемся обходить формулировками без «файл(ов)». Если в будущем
понадобятся сложные формы (польский, украинский, арабский), добавим отдельный
plural-хелпер.

## Поведение

- При старте берётся `Language` из `settings.json`; если его нет — язык системы.
- Поддерживаемые языки: `ru`, `en`; всё остальное — `ru`.
- Переключатель находится в нижней панели. Выбор применяется сразу и сохраняется.
- Уже записанные строки журнала не переводятся; новые сообщения используют
  текущий язык.
- Технические токены (`WAV`, `MP3`, `mono`, `stereo`, `ffmpeg`, названия кодеков)
  не переводятся.
