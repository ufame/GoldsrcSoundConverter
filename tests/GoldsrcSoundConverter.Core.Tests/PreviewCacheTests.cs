using GoldsrcSoundConverter.Core.Audio;
using GoldsrcSoundConverter.Core.Files;

namespace GoldsrcSoundConverter.Tests;

public sealed class PreviewCacheTests : IDisposable
{
  private readonly TempDirectory _temp = new();

  public void Dispose()
  {
    _temp.Dispose();
  }

  private string SourcePath => Path.Combine(_temp.Path, "source.ogg");

  private string CachePath => Path.Combine(_temp.Path, "cache.wav");

  private string FingerprintPath => CachePath + ".meta";

  [Fact]
  public void KeyFollowsFileSystemCaseRules()
  {
    var first = PreviewCache.ComputeKey(SourcePath);
    var second = PreviewCache.ComputeKey(SourcePath.ToUpperInvariant());

    if (PathSemantics.IsCaseSensitive)
    {
      Assert.NotEqual(first, second);
    }
    else
    {
      Assert.Equal(first, second);
    }
  }

  [Fact]
  public void KeyDiffersForDifferentPaths()
  {
    Assert.NotEqual(
      PreviewCache.ComputeKey(Path.Combine(_temp.Path, "a.wav")),
      PreviewCache.ComputeKey(Path.Combine(_temp.Path, "b.wav")));
  }

  [Fact]
  public void FingerprintChangesWhenSourceChanges()
  {
    File.WriteAllText(SourcePath, "one");
    var first = PreviewCache.ComputeFingerprint(SourcePath);

    File.WriteAllText(SourcePath, "much longer content");
    var second = PreviewCache.ComputeFingerprint(SourcePath);

    File.SetLastWriteTimeUtc(SourcePath, DateTime.UtcNow.AddHours(1));
    var third = PreviewCache.ComputeFingerprint(SourcePath);

    Assert.NotEqual(first, second);
    Assert.NotEqual(second, third);
  }

  [Fact]
  public void FingerprintForMissingSourceIsMarked()
  {
    Assert.EndsWith("|missing", PreviewCache.ComputeFingerprint(SourcePath));
  }

  [Fact]
  public void CacheIsInvalidWhenMissing()
  {
    File.WriteAllText(SourcePath, "data");

    Assert.False(PreviewCache.IsValid(SourcePath, CachePath, FingerprintPath));
  }

  [Fact]
  public void CacheIsInvalidWithoutFingerprintFile()
  {
    File.WriteAllText(SourcePath, "data");
    File.WriteAllText(CachePath, "wav-bytes");

    Assert.False(PreviewCache.IsValid(SourcePath, CachePath, FingerprintPath));
  }

  [Fact]
  public void CacheIsInvalidWhenEmpty()
  {
    File.WriteAllText(SourcePath, "data");
    File.WriteAllText(CachePath, string.Empty);
    File.WriteAllText(FingerprintPath, PreviewCache.ComputeFingerprint(SourcePath));

    Assert.False(PreviewCache.IsValid(SourcePath, CachePath, FingerprintPath));
  }

  [Fact]
  public void CacheIsValidForMatchingFingerprint()
  {
    File.WriteAllText(SourcePath, "data");
    File.WriteAllText(CachePath, "wav-bytes");
    File.WriteAllText(FingerprintPath, PreviewCache.ComputeFingerprint(SourcePath));

    Assert.True(PreviewCache.IsValid(SourcePath, CachePath, FingerprintPath));
  }

  [Fact]
  public void CacheIsInvalidAfterSourceChanged()
  {
    File.WriteAllText(SourcePath, "data");
    File.WriteAllText(CachePath, "wav-bytes");
    File.WriteAllText(FingerprintPath, PreviewCache.ComputeFingerprint(SourcePath));

    File.WriteAllText(SourcePath, "other data");

    Assert.False(PreviewCache.IsValid(SourcePath, CachePath, FingerprintPath));
  }
}
