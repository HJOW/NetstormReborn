using System.Buffers.Binary;
using System.Text;
using Netstorm.Assets;
using Netstorm.Client.Display;
using IndexedImage = Netstorm.Client.Display.IndexedImage;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 현재 Unicode FILE·TAFF backing과 Decode 전후의 실제 치수/반납을 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>캐시 snapshot과 구별한 실제 GIF File 부모의 제품 장치를 확인한다.</summary>
public sealed class GifFileNativeReadTests
{
    /// <summary>원본 밖에 검사별 Unicode 작업 경로를 만든다.</summary>
    private static string Work() { string path = Path.Combine(Path.GetTempPath(), "Netstorm-Gif-" + Guid.NewGuid().ToString("N"), "그림😀"); Directory.CreateDirectory(path); return path; }
    /// <summary>같은 크기의 명시 GIF를 담는 한 엔트리 TAFF 입력이다. 원본 파일은 사용하지 않는다.</summary>
    private static byte[] Archive(byte[] payload, bool encrypted)
    {
        byte[] raw = new byte[0x100 + payload.Length]; "TAFF v0.2\x1a"u8.CopyTo(raw); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x14), 1); BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(0x18), encrypted ? 2u : 0u);
        BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x1c), 0x2c); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x20), 0x40); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x24), 32); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x28), 0x100);
        BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x2c), 0); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x40), 0); BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(0x44), payload.Length); "\\d\\live.gif\0"u8.CopyTo(raw.AsSpan(0x48));
        byte[] stored = payload.ToArray(); if (encrypted) XorCipher.Apply(stored); stored.CopyTo(raw, 0x100); return raw;
    }
    /// <summary>등록 메타데이터는 보존하지만 실제 File은 교체된 backing을 복호화해 읽는다.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CurrentArchiveReadKeepsCachedSnapshotAndClosesActualFile(bool encrypted)
    {
        string root = Work(), path = Path.Combine(root, "live.tarc"); byte[] first = GifFileReadTests.Input(color: 0), second = GifFileReadTests.Input(color: 3); File.WriteAllBytes(path, Archive(first, encrypted));
        var files = GameFileSystem.Open(root); byte[] legacy = files.ReadAllBytes("d/live.gif"); if (encrypted) Assert.Equal(first, legacy); File.WriteAllBytes(path, Archive(second, encrypted)); int width = -7, height = -9; WindowsBaseFileDevice? current = null;
        IndexedImage image = GifFileRead.ReadImage(files, "d/live.gif", ref width, ref height, () => current = new());
        Assert.Equal(3, width); Assert.Equal(2, height); Assert.All(image.Indices, value => Assert.Equal(3, value)); Assert.Equal(legacy, files.ReadAllBytes("d/live.gif")); Assert.Equal((nuint)0, current!.State.File); Assert.Equal((nuint)0, current.State.Key);
        using var exclusive = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None); Assert.True(exclusive.Length > 0);
    }
    /// <summary>실제 필수 열기 실패는 치수를 유지하고 Decode 실패는 이미 쓴 두 치수를 보존한다.</summary>
    [Fact]
    public void UnicodeDiskDecodeFailurePreservesPublishedDimensionsAndReleasesFile()
    {
        string root = Work(), path = Path.Combine(root, "한글😀.gif"); var files = new GameFileSystem(root, []); int width = -11, height = -13; WindowsBaseFileDevice? current = null;
        Assert.Throws<ColorCacheUnableToOpenException>(() => GifFileRead.ReadImage(files, path, ref width, ref height, () => current = new())); Assert.Equal(-11, width); Assert.Equal(-13, height); Assert.Equal((nuint)0, current!.State.File);
        File.WriteAllBytes(path, GifFileReadTests.Input(invalid: true)); Assert.Throws<InvalidDataException>(() => GifFileRead.ReadImage(files, path, ref width, ref height, () => current = new())); Assert.Equal(3, width); Assert.Equal(2, height); Assert.Equal((nuint)0, current!.State.File);
        File.WriteAllBytes(path, GifFileReadTests.Input(2, 1, 0)); IndexedImage image = GifFileRead.ReadImage(files, path, ref width, ref height, () => current = new()); Assert.Equal(2, width); Assert.Equal(1, height); Assert.Equal(new byte[] { 0, 0 }, image.Indices);
    }
    /// <summary>치수 관문은 descriptor의 marker/서명을 미리 검사하지 않고 정확한 WORD만 읽는다.</summary>
    [Fact]
    public void DimensionsUseOnlyCurrentDescriptorWords()
    {
        byte[] bytes = GifFileReadTests.Input(); bytes.AsSpan(0, 6).Fill(0xcc); bytes[13] = 0x3b; Assert.Equal((3u << 16) | 2u, GifFileRead.Dimensions(bytes));
        Assert.Throws<ArgumentOutOfRangeException>(() => GifFileRead.Dimensions(bytes[..21])); Assert.Equal((3u << 16) | 2u, GifFileRead.Dimensions(bytes[..22]));
    }
    /// <summary>구름도 등록 snapshot 대신 현재 실제 backing을 읽어 같은512 캐시와 한 할당을 보유한다.</summary>
    [Fact]
    public void NativeCloudUsesCurrentBackingAndExisting512Memory()
    {
        string root = Work(), path = Path.Combine(root, "cloud.tarc"); byte[] first = GifFileReadTests.Input(512, 512, 0), second = GifFileReadTests.Input(512, 512, 3); File.WriteAllBytes(path, Archive(first, true)); var files = GameFileSystem.Open(root); File.WriteAllBytes(path, Archive(second, true));
        var config = new ConfigInterface(_ => null); config.Set("CloudFileSpec", "d/live.gif"); var cloud = new ClientKencloudGlobals(); int opened = 0; WindowsBaseFileDevice? current = null;
        cloud.BindNativeGifFiles(() => { opened++; return current = new(); }); var random = new GameRandom(0x89abcdef); cloud.Build(files, config, random);
        uint cache = cloud.State()[KencloudGlobals.CacheIndex]; Assert.NotEqual(0u, cache); Assert.Equal(1, cloud.Allocations()); Assert.Equal(1, opened); Assert.All(cloud.Memory(cache).ToArray(), value => Assert.Equal(3, value)); Assert.Equal(first, files.ReadAllBytes("d/live.gif")); Assert.Equal((nuint)0, current!.State.File); cloud.Release(cloud.State()[KencloudGlobals.CacheIndex]); Assert.Equal(0, cloud.Allocations());
    }
    /// <summary>실제 작은 GIF는 원문512 판정에서 반납하고 원래 난수 기반 cache만 남긴다.</summary>
    [Fact]
    public void NativeCloudKeepsOriginalWrongSizeRejectionAndDuplicateBindingGuard()
    {
        string root = Work(), path = Path.Combine(root, "small.gif"); File.WriteAllBytes(path, GifFileReadTests.Input()); var files = new GameFileSystem(root, []); var config = new ConfigInterface(_ => null); config.Set("CloudFileSpec", path);
        var cloud = new ClientKencloudGlobals(); cloud.BindNativeGifFiles(() => new WindowsBaseFileDevice()); Assert.Throws<InvalidOperationException>(() => cloud.BindNativeGifFiles(() => new WindowsBaseFileDevice())); cloud.Build(files, config, new GameRandom(123));
        Assert.Equal(1, cloud.Allocations()); Assert.Equal(512 * 512, cloud.Memory(cloud.State()[KencloudGlobals.CacheIndex]).Length); cloud.Release(cloud.State()[KencloudGlobals.CacheIndex]); Assert.Equal(0, cloud.Allocations());
    }
    /// <summary>길이0의 NULL 입력도 assertion102를 실행하며 NULL/nonzero는 0fill 전 물리 계약에서 실패한다.</summary>
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void NullInputIsNotAZeroImageSuccess(int length, bool assertion)
    {
        var state = new RawBaseFileState(); var trace = new List<string>(); int width = -1, height = -2;
        Exception failure = Record.Exception(() => GifFileRead.Read(state, "x", ref width, ref height, new() { Close = _ => trace.Add("close") }, new()
        {
            Open = (s, _, _, _) => { s.File = 1; s.Flags = 1; s.Length = length; }, AllocateInput = _ => new(0, new byte[length]),
            Assertion = line => { Assert.Equal(0x102u, line); trace.Add("assert"); throw new IOException("NULL 입력"); },
        }))!;
        if (assertion) Assert.IsType<IOException>(failure); else Assert.IsType<ArgumentOutOfRangeException>(failure);
        Assert.Equal(assertion ? new[] { "assert", "close" } : new[] { "close" }, trace); Assert.Equal(-1, width); Assert.Equal(-2, height);
    }
}
