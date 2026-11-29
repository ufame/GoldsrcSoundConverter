using GoldsrcSoundConverter.Core.Ffmpeg;

namespace GoldsrcSoundConverter.Tests;

public sealed class FfmpegBootstrapperTests : IDisposable
{
  private readonly TempDirectory _temp = new();

  public void Dispose()
  {
    _temp.Dispose();
  }

  [Fact]
  public void ResolvesCustomDirectoryWithBothBinaries()
  {
    CreateBinary(FfmpegBootstrapper.FfmpegFileName);
    CreateBinary(FfmpegBootstrapper.FfprobeFileName);

    var result = FfmpegBootstrapper.TryResolveCustom(
      _temp.Path,
      out var ffmpeg,
      out var ffprobe,
      out var error);

    Assert.True(result);
    Assert.Null(error);
    Assert.Equal(Path.Combine(_temp.Path, FfmpegBootstrapper.FfmpegFileName), ffmpeg);
    Assert.Equal(Path.Combine(_temp.Path, FfmpegBootstrapper.FfprobeFileName), ffprobe);
  }

  [Fact]
  public void ResolvesBinSubfolder()
  {
    var bin = Path.Combine(_temp.Path, "bin");
    Directory.CreateDirectory(bin);
    File.WriteAllText(Path.Combine(bin, FfmpegBootstrapper.FfmpegFileName), string.Empty);
    File.WriteAllText(Path.Combine(bin, FfmpegBootstrapper.FfprobeFileName), string.Empty);

    var result = FfmpegBootstrapper.TryResolveCustom(_temp.Path, out var ffmpeg, out _, out var error);

    Assert.True(result);
    Assert.Null(error);
    Assert.Equal(Path.Combine(bin, FfmpegBootstrapper.FfmpegFileName), ffmpeg);
  }

  [Fact]
  public void MissingFfprobeIsExplicitFailure()
  {
    CreateBinary(FfmpegBootstrapper.FfmpegFileName);

    var result = FfmpegBootstrapper.TryResolveCustom(
      _temp.Path,
      out var ffmpeg,
      out var ffprobe,
      out var error);

    Assert.False(result);
    Assert.Equal(string.Empty, ffmpeg);
    Assert.Equal(string.Empty, ffprobe);
    Assert.NotNull(error);
    Assert.Contains("ffprobe", error, StringComparison.OrdinalIgnoreCase);
  }

  [Fact]
  public void MissingFfmpegIsExplicitFailure()
  {
    CreateBinary(FfmpegBootstrapper.FfprobeFileName);

    var result = FfmpegBootstrapper.TryResolveCustom(_temp.Path, out _, out _, out var error);

    Assert.False(result);
    Assert.NotNull(error);
    Assert.Contains("ffmpeg", error, StringComparison.OrdinalIgnoreCase);
  }

  [Fact]
  public void UnknownPathIsExplicitFailure()
  {
    var missing = Path.Combine(_temp.Path, "nope");

    var result = FfmpegBootstrapper.TryResolveCustom(missing, out _, out _, out var error);

    Assert.False(result);
    Assert.NotNull(error);
  }

  [Fact]
  public void EmptyCustomPathHasNoError()
  {
    var result = FfmpegBootstrapper.TryResolveCustom(null, out _, out _, out var error);

    Assert.False(result);
    Assert.Null(error);
  }

  [Fact]
  public void InstalledDirectoryRequiresBothBinaries()
  {
    var bootstrapper = new FfmpegBootstrapper(_temp.Path);
    CreateBinary(FfmpegBootstrapper.FfmpegFileName);

    Assert.False(bootstrapper.TryResolve(out _, out _));

    CreateBinary(FfmpegBootstrapper.FfprobeFileName);

    Assert.True(bootstrapper.TryResolve(out var ffmpeg, out var ffprobe));
    Assert.Equal(Path.Combine(_temp.Path, FfmpegBootstrapper.FfmpegFileName), ffmpeg);
    Assert.Equal(Path.Combine(_temp.Path, FfmpegBootstrapper.FfprobeFileName), ffprobe);
  }

  private void CreateBinary(string name)
  {
    File.WriteAllText(Path.Combine(_temp.Path, name), string.Empty);
  }
}
