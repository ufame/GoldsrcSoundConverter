using System.Globalization;
using GoldsrcSoundConverter.Core.Models;

namespace GoldsrcSoundConverter.Core.Ffmpeg;

public static class FfmpegArguments
{
  private const int PitchProcessingSampleRate = 48000;

  public static IReadOnlyList<string> BuildConvert(
    string inputPath,
    string outputPath,
    ConversionOptions options,
    double? normalizeGainDb,
    TimeSpan trimStart,
    TimeSpan outputDuration,
    AudioEffects? effects = null)
  {
    var args = new List<string>
    {
      "-hide_banner",
      "-nostdin",
      "-y",
      "-loglevel", "error",
      "-progress", "pipe:1",
    };

    if (trimStart > TimeSpan.Zero)
    {
      args.Add("-ss");
      args.Add(Seconds(trimStart.TotalSeconds));
    }

    args.Add("-i");
    args.Add(inputPath);

    args.Add("-vn");
    args.Add("-map");
    args.Add("0:a:0");

    if (outputDuration > TimeSpan.Zero)
    {
      args.Add("-t");
      args.Add(Seconds(outputDuration.TotalSeconds));
    }

    var filter = BuildFilter(
      outputDuration,
      (effects ?? AudioEffects.None).Validate(),
      normalizeGainDb,
      includeFades: true);

    if (filter is not null)
    {
      args.Add("-af");
      args.Add(filter);
    }

    args.Add("-ar");
    args.Add(options.SampleRate.ToString(CultureInfo.InvariantCulture));
    args.Add("-ac");
    args.Add(((int)options.Channels).ToString(CultureInfo.InvariantCulture));

    if (options.Format == OutputAudioFormat.Wav)
    {
      args.Add("-c:a");
      args.Add(options.BitDepth == TargetBitDepth.Eight ? "pcm_u8" : "pcm_s16le");
    }
    else
    {
      args.Add("-c:a");
      args.Add("libmp3lame");
      args.Add("-b:a");
      args.Add(options.Mp3BitrateKbps.ToString(CultureInfo.InvariantCulture) + "k");
      args.Add("-write_xing");
      args.Add("1");
      args.Add("-id3v2_version");
      args.Add("0");
      args.Add("-write_id3v1");
      args.Add("0");
    }

    args.Add("-map_metadata");
    args.Add("-1");
    args.Add(outputPath);
    return args;
  }

  public static IReadOnlyList<string> BuildMeasureVolume(
    string inputPath,
    TimeSpan trimStart,
    TimeSpan outputDuration,
    AudioEffects? effects = null)
  {
    var args = new List<string>
    {
      "-hide_banner",
      "-nostdin",
      "-loglevel", "info",
    };

    if (trimStart > TimeSpan.Zero)
    {
      args.Add("-ss");
      args.Add(Seconds(trimStart.TotalSeconds));
    }

    args.Add("-i");
    args.Add(inputPath);
    args.Add("-vn");
    args.Add("-map");
    args.Add("0:a:0");

    if (outputDuration > TimeSpan.Zero)
    {
      args.Add("-t");
      args.Add(Seconds(outputDuration.TotalSeconds));
    }

    var pitchFilter = BuildFilter(
      outputDuration,
      (effects ?? AudioEffects.None).Validate(),
      normalizeGainDb: null,
      includeFades: false);

    args.Add("-af");
    args.Add(pitchFilter is null ? "volumedetect" : pitchFilter + ",volumedetect");
    args.Add("-f");
    args.Add("null");
    args.Add("-");
    return args;
  }

  public static IReadOnlyList<string> BuildRawWaveform(string inputPath, int sampleRate)
  {
    return new List<string>
    {
      "-hide_banner",
      "-nostdin",
      "-loglevel", "error",
      "-i", inputPath,
      "-vn",
      "-map", "0:a:0",
      "-ac", "1",
      "-ar", sampleRate.ToString(CultureInfo.InvariantCulture),
      "-f", "s16le",
      "-",
    };
  }

  public static IReadOnlyList<string> BuildDecodeToWav(string inputPath, string outputPath, int sampleRate, int channels)
  {
    return new List<string>
    {
      "-hide_banner",
      "-nostdin",
      "-y",
      "-loglevel", "error",
      "-i", inputPath,
      "-vn",
      "-map", "0:a:0",
      "-ar", sampleRate.ToString(CultureInfo.InvariantCulture),
      "-ac", channels.ToString(CultureInfo.InvariantCulture),
      "-c:a", "pcm_s16le",
      "-f", "wav",
      "-map_metadata", "-1",
      outputPath,
    };
  }

  private static string? BuildFilter(
    TimeSpan outputDuration,
    AudioEffects effects,
    double? normalizeGainDb,
    bool includeFades)
  {
    var filters = new List<string>();

    if (Math.Abs(effects.PitchSemitones) > 0.0001)
    {
      var ratio = Math.Pow(2, effects.PitchSemitones / 12.0);
      filters.Add($"aresample={PitchProcessingSampleRate.ToString(CultureInfo.InvariantCulture)}");
      filters.Add($"asetrate={Seconds(PitchProcessingSampleRate * ratio)}");
      filters.Add($"aresample={PitchProcessingSampleRate.ToString(CultureInfo.InvariantCulture)}");
      filters.Add($"atempo={Seconds(1.0 / ratio)}");
    }

    if (normalizeGainDb is > 0)
    {
      filters.Add(FormattableString.Invariant(
        $"volume={normalizeGainDb.Value.ToString("+0.00;-0.00;0", CultureInfo.InvariantCulture)}dB"));
    }

    if (includeFades)
    {
      var duration = outputDuration.TotalSeconds;
      if (duration > 0)
      {
        var fadeIn = Math.Clamp(effects.FadeIn.TotalSeconds, 0, duration);
        var fadeOut = Math.Clamp(effects.FadeOut.TotalSeconds, 0, duration);

        if (fadeIn > 0)
        {
          filters.Add($"afade=t=in:st=0:d={Seconds(fadeIn)}");
        }

        if (fadeOut > 0)
        {
          filters.Add($"afade=t=out:st={Seconds(Math.Max(0, duration - fadeOut))}:d={Seconds(fadeOut)}");
        }
      }
    }

    return filters.Count == 0 ? null : string.Join(",", filters);
  }

  private static string Seconds(double seconds)
  {
    return seconds.ToString("0.######", CultureInfo.InvariantCulture);
  }
}
