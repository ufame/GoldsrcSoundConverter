param(
  [switch]$SkipTests,
  [switch]$NoZip,
  [string]$Version,
  [ValidateSet("win-x64", "linux-x64")]
  [string]$Runtime = "win-x64"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$solution = Join-Path $root "GoldsrcSoundConverter.slnx"
$project = Join-Path $root "src/GoldsrcSoundConverter.App/GoldsrcSoundConverter.App.csproj"
$dist = Join-Path $root "publish"
$output = Join-Path $dist $Runtime
$isWindowsTarget = $Runtime -eq "win-x64"

if (-not $Version)
{
  [xml]$csproj = Get-Content -LiteralPath $project
  $Version = [string](($csproj.Project.PropertyGroup | Where-Object { $_.Version }) | Select-Object -First 1).Version
}

if (-not $Version) { throw "Не удалось определить версию, укажите -Version x.y.z" }
Write-Host "Версия: $Version"
Write-Host "Платформа: $Runtime"

if (-not $SkipTests)
{
  Write-Host "`nТесты..."
  dotnet test $solution -c Release --nologo
  if ($LASTEXITCODE -ne 0) { throw "Тесты не прошли, публикация отменена" }
}

if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }
New-Item -ItemType Directory -Path $output -Force | Out-Null

Write-Host "`nПубликация (self-contained, single-file)..."
dotnet publish $project -c Release -r $Runtime --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None `
  -p:DebugSymbols=false `
  -p:Version=$Version `
  -o $output
if ($LASTEXITCODE -ne 0) { throw "Публикация не удалась" }

Get-ChildItem -LiteralPath $output -Filter "*.pdb" -File -ErrorAction SilentlyContinue |
  Remove-Item -Force

if ($isWindowsTarget)
{
  $guide = @"
Goldsrc Sound Converter — как пользоваться
==========================================

1. Запустите GoldsrcSoundConverter.exe. Установка не требуется, .NET ставить
   не нужно. Если Windows покажет предупреждение SmartScreen — нажмите
   «Подробнее» и «Всё равно запустить».

2. При первой конвертации программе нужен интернет: она сама скачает FFmpeg
   (~80 МБ). Если интернета нет, укажите свой ffmpeg.exe в настройках.

3. Добавьте файлы или папки (кнопками или перетащите в окно).

4. Выберите формат и пресет:
     WAV — звуки ....... для папки sound\ в CS 1.6 (22050 Hz, 16-bit, mono)
     WAV — голос/UI .... 11025 Hz, для голоса и старых звуков Half-Life
     MP3 — музыка ...... для папки mp3\ (команда mp3 play в игре)

5. Укажите папку результатов и нажмите «Начать конвертацию».

Куда класть готовые файлы:
     WAV -> <папка игры>\cstrike\sound\...
     MP3 -> <папка игры>\cstrike\mp3\...

Программа сама приводит имена к нижнему регистру и ASCII (транслит кириллицы)
и сохраняет структуру папок.

Служебные данные (можно удалять, пересоздаются автоматически):
     настройки: %AppData%\GoldsrcSoundConverter
     FFmpeg:    %LocalAppData%\GoldsrcSoundConverter\ffmpeg
"@
  $guidePath = Join-Path $output "Как пользоваться.txt"
  Set-Content -LiteralPath $guidePath -Value $guide -Encoding utf8
}
else
{
  $guide = @"
Goldsrc Sound Converter — как пользоваться (Linux)
==================================================

1. Распакуйте архив и запустите:
     chmod +x GoldsrcSoundConverter
     ./GoldsrcSoundConverter
   Установка не требуется, .NET ставить не нужно.

2. При первой конвертации программе нужен интернет: она сама скачает FFmpeg
   (~145 МБ). Если интернета нет, укажите свой ffmpeg в настройках.

3. Добавьте файлы или папки (кнопками или перетащите в окно).

4. Выберите формат и пресет:
     WAV — звуки ....... для папки sound/ в CS 1.6 (22050 Hz, 16-bit, mono)
     WAV — голос/UI .... 11025 Hz, для голоса и старых звуков Half-Life
     MP3 — музыка ...... для папки mp3/ (команда mp3 play в игре)

5. Укажите папку результатов и нажмите «Начать конвертацию».

Куда класть готовые файлы:
     WAV -> <папка игры>/cstrike/sound/...
     MP3 -> <папка игры>/cstrike/mp3/...

Программа сама приводит имена к нижнему регистру и ASCII (транслит кириллицы)
и сохраняет структуру папок.

Служебные данные (можно удалять, пересоздаются автоматически):
     настройки: ~/.config/GoldsrcSoundConverter
     FFmpeg:    ~/.local/share/GoldsrcSoundConverter/ffmpeg

Необязательная интеграция с рабочим столом:
     mkdir -p ~/.local/bin ~/.local/share/applications ~/.local/share/icons/hicolor/64x64/apps
     cp GoldsrcSoundConverter ~/.local/bin/
     cp goldsrc-sound-converter.desktop ~/.local/share/applications/
     cp goldsrc-sound-converter.png ~/.local/share/icons/hicolor/64x64/apps/
"@
  $guidePath = Join-Path $output "README-linux.txt"
  Set-Content -LiteralPath $guidePath -Value $guide -Encoding utf8

  Copy-Item (Join-Path $root "packaging/linux/goldsrc-sound-converter.desktop") $output -Force
  Copy-Item (Join-Path $root "src/GoldsrcSoundConverter.App/Assets/icon.png") `
    (Join-Path $output "goldsrc-sound-converter.png") -Force
}

Write-Host "`nСодержимое $output :"
Get-ChildItem -LiteralPath $output | Select-Object Name, Length | Format-Table -AutoSize

if (-not $NoZip)
{
  if ($isWindowsTarget)
  {
    $zip = Join-Path $dist "GoldsrcSoundConverter-$Version-win-x64.zip"
    if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory(
      $output, $zip,
      [System.IO.Compression.CompressionLevel]::Optimal,
      $false,
      [System.Text.Encoding]::UTF8)

    Write-Host "Готово: $zip"
  }
  else
  {
    $archive = Join-Path $dist "GoldsrcSoundConverter-$Version-linux-x64.tar.gz"
    if (Test-Path -LiteralPath $archive) { Remove-Item -LiteralPath $archive -Force }

    $folder = "GoldsrcSoundConverter-$Version-linux-x64"
    $fileStream = [System.IO.File]::Create($archive)
    try
    {
      $gzip = [System.IO.Compression.GZipStream]::new(
        $fileStream,
        [System.IO.Compression.CompressionLevel]::Optimal)
      try
      {
        $writer = [System.Formats.Tar.TarWriter]::new(
          $gzip,
          [System.Formats.Tar.TarEntryFormat]::Pax,
          $true)
        try
        {
          $directory = [System.Formats.Tar.PaxTarEntry]::new(
            [System.Formats.Tar.TarEntryType]::Directory,
            "$folder/")
          $directory.Mode = [System.IO.UnixFileMode]493
          $writer.WriteEntry($directory)

          foreach ($file in Get-ChildItem -LiteralPath $output -File)
          {
            $entry = [System.Formats.Tar.PaxTarEntry]::new(
              [System.Formats.Tar.TarEntryType]::RegularFile,
              "$folder/$($file.Name)")
            $entry.Mode = if ($file.Name -eq "GoldsrcSoundConverter") {
              [System.IO.UnixFileMode]493
            } else {
              [System.IO.UnixFileMode]420
            }
            $entry.DataStream = [System.IO.File]::OpenRead($file.FullName)
            try
            {
              $writer.WriteEntry($entry)
            }
            finally
            {
              $entry.DataStream.Dispose()
            }
          }
        }
        finally
        {
          $writer.Dispose()
        }
      }
      finally
      {
        $gzip.Dispose()
      }
    }
    finally
    {
      $fileStream.Dispose()
    }

    Write-Host "Готово: $archive"
  }
}
else
{
  Write-Host "Готово: $output"
}
