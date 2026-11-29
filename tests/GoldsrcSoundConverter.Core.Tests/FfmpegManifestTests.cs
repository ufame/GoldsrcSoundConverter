using GoldsrcSoundConverter.Core.Ffmpeg;

namespace GoldsrcSoundConverter.Tests;

public sealed class FfmpegManifestTests
{
  [Fact]
  public void LoadsPinnedManifest()
  {
    var manifest = FfmpegManifestLoader.Load();
    var platform = manifest.GetPlatform(FfmpegBootstrapper.CurrentPlatformKey);

    Assert.False(string.IsNullOrWhiteSpace(manifest.Version));
    Assert.Contains(manifest.Version, platform.Url);
    Assert.Matches("^[0-9a-f]{64}$", platform.Sha256);
    Assert.True(platform.Archive is "zip" or "tar.xz");
    Assert.False(string.IsNullOrWhiteSpace(platform.Ffmpeg));
    Assert.False(string.IsNullOrWhiteSpace(platform.Ffprobe));
  }

  [Fact]
  public void BootstrapperExposesManifestValues()
  {
    var manifest = FfmpegManifestLoader.Load();
    var platform = manifest.GetPlatform(FfmpegBootstrapper.CurrentPlatformKey);

    Assert.Equal(manifest.Version, FfmpegBootstrapper.Version);
    Assert.Equal(platform.Url, FfmpegBootstrapper.DownloadUrl);
    Assert.Equal(platform.Sha256, FfmpegBootstrapper.ArchiveSha256);
    Assert.Equal(platform.Ffmpeg, FfmpegBootstrapper.FfmpegFileName);
    Assert.Equal(platform.Ffprobe, FfmpegBootstrapper.FfprobeFileName);
  }
}
