using System.Security.Cryptography;
using Netstorm.Client.Host;
using Netstorm.Tests;

// 실제 읽기 전용 CD 영상과 별도64비트 DLL의 메타데이터/현재 버퍼/반납을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>압축 해제만 수행하며 창·게임·음향 장치를 열지 않는 실제 미디어 검사다.</summary>
public sealed class WindowsSmackerDecoderTests
{
    /// <summary>현재 저장소의 보호 CD 영상 경로다. 없는 자료를 다른 영상으로 대체하지 않는다.</summary>
    private static string Media()
    {
        // 검사 출력의 조상에서 현재 실제 저장소만 찾는다.
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            string media = Path.Combine(directory.FullName, "cpppj", "assets", "MOVIE", "englishintro2x.smk"); if (File.Exists(media)) return media;
        }
        throw new FileNotFoundException("실제 CD englishintro2x.smk가 필요하다");
    }
    /// <summary>원래 규격과 미해제 버퍼 거부·첫/다음 프레임·없는 트랙을 확인한다.</summary>
    [Fact]
    public void ActualDiscMetadataAndBorrowedFrames()
    {
        using var decoder = WindowsSmackerDecoder.OpenFile(Media()); Assert.NotNull(decoder);
        Assert.Equal(640u, decoder.Info.Width); Assert.Equal(320u, decoder.Info.Height); Assert.Equal(1890u, decoder.Info.FrameCount); Assert.Equal(66660, decoder.Info.MicrosecondsPerFrame); Assert.Equal((byte)0, decoder.Info.YScaleMode);
        Assert.Equal(new SmackerAudioInfo(true, 2, 16, 22050), decoder.Info.Audio[0]); Assert.Throws<InvalidOperationException>(() => { _ = decoder.Pixels.Length; });
        Assert.Equal(SmackerFrameStatus.More, decoder.Next()); Assert.Equal(0u, decoder.FrameIndex); Assert.Equal(640 * 320, decoder.Pixels.Length); Assert.Equal(768, decoder.Palette.Length); Assert.NotEqual(0, decoder.Audio(0).Length); Assert.Equal(0, decoder.Audio(1).Length);
        Assert.Equal(SmackerFrameStatus.More, decoder.Next()); Assert.Equal(1u, decoder.FrameIndex); Assert.Throws<ArgumentOutOfRangeException>(() => { _ = decoder.Audio(7).Length; });
    }
    /// <summary>모든1,890프레임의 실제 번호/Last/반복Done과 마지막 버퍼 유효성을 확인한다.</summary>
    [Fact]
    public void ActualDiscRunsOnceAndKeepsLastFrameValid()
    {
        var expected = X86Fixture.ReadFile("smacker-disc-ffmpeg.tsv").ToDictionary(row => row[0], row => row[1]);
        Assert.Equal(expected["source_sha256"], Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Media()))).ToLowerInvariant());
        using var decoder = WindowsSmackerDecoder.OpenFile(Media()); Assert.NotNull(decoder);
        using var rgbHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); using var pcmHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); byte[] rgb = new byte[640 * 320 * 3]; long rgbBytes = 0, pcmBytes = 0;
        // 원본 파일의 한 순회를 빠짐없이 해제하고 링을 다시 시작하지 않는다.
        for (uint index = 0; index < decoder.Info.FrameCount; index++)
        {
            Assert.Equal(index + 1 == decoder.Info.FrameCount ? SmackerFrameStatus.Last : SmackerFrameStatus.More, decoder.Next()); Assert.Equal(index, decoder.FrameIndex); Assert.Equal(640 * 320, decoder.Pixels.Length);
            var pixels = decoder.Pixels; var palette = decoder.Palette;
            // 현재 원본 색 번호를 같은 프레임의 RGB 세 성분으로 확장해 독립 해시와 대조한다.
            for (int pixel = 0; pixel < pixels.Length; pixel++) { int color = pixels[pixel] * 3; rgb[pixel * 3] = palette[color]; rgb[pixel * 3 + 1] = palette[color + 1]; rgb[pixel * 3 + 2] = palette[color + 2]; }
            rgbHash.AppendData(rgb); rgbBytes += rgb.Length; pcmHash.AppendData(decoder.Audio(0)); pcmBytes += decoder.Audio(0).Length;
        }
        Assert.Equal(expected["rgb_sha256"], Convert.ToHexString(rgbHash.GetHashAndReset()).ToLowerInvariant()); Assert.Equal(expected["pcm_sha256"], Convert.ToHexString(pcmHash.GetHashAndReset()).ToLowerInvariant()); Assert.Equal(expected["rgb_bytes"], rgbBytes.ToString()); Assert.Equal(expected["pcm_bytes"], pcmBytes.ToString());
        byte[] last = SHA256.HashData(decoder.Pixels); Assert.Equal(SmackerFrameStatus.Done, decoder.Next()); Assert.Equal(SmackerFrameStatus.Done, decoder.Next()); Assert.Equal(last, SHA256.HashData(decoder.Pixels));
    }
    /// <summary>Unicode 사본과 독립 스트림은 같은 영상/팔레트/PCM이며 한 반납이 다른 DLL 소비자를 무효화하지 않는다.</summary>
    [Fact]
    public void UnicodeStreamsHaveIndependentLifetime()
    {
        string directory = Path.Combine(Path.GetTempPath(), "Netstorm-Smacker-한글😀-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(directory); string copy = Path.Combine(directory, "인트로.smk");
        try
        {
            File.Copy(Media(), copy); using var first = WindowsSmackerDecoder.OpenFile(Media()); using var second = WindowsSmackerDecoder.OpenFile(copy); Assert.NotNull(first); Assert.NotNull(second);
            Assert.Equal(first.Next(), second.Next()); Assert.True(first.Pixels.SequenceEqual(second.Pixels)); Assert.True(first.Palette.SequenceEqual(second.Palette)); Assert.True(first.Audio(0).SequenceEqual(second.Audio(0)));
            first.Dispose(); first.Dispose(); Assert.Throws<ObjectDisposedException>(() => first.Next()); Assert.Equal(SmackerFrameStatus.More, second.Next()); Assert.Equal(1u, second.FrameIndex);
        }
        finally { File.Delete(copy); Directory.Delete(directory); }
    }
    /// <summary>누락 파일/DLL·잘못된 헤더·다른 export 집합은 실제 Open 실패다.</summary>
    [Fact]
    public void MissingAndInvalidInputsDoNotExposeAFrame()
    {
        Assert.Null(WindowsSmackerDecoder.Open([])); Assert.Null(WindowsSmackerDecoder.Open("BAD!"u8)); Assert.Null(WindowsSmackerDecoder.Open("SMK2"u8, Path.Combine(AppContext.BaseDirectory, "NetstormSmacker-missing-1247.dll")));
        Assert.Null(WindowsSmackerDecoder.OpenFile(Path.Combine(AppContext.BaseDirectory, "missing-1247.smk"))); Assert.Null(WindowsSmackerDecoder.Open("SMK2"u8, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "kernel32.dll")));
    }
}
