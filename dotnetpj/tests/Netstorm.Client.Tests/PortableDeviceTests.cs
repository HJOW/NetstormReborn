using System.Buffers.Binary;
using Netstorm.Assets;
using Netstorm.Client.Audio;
using Netstorm.Client.Host;

namespace Netstorm.Tests; // Windows 전용 장치를 대신하는 이식 부품의 시험이다.

/// <summary>WAVE 읽기, 소프트웨어 믹서, 대소문자 무시 경로를 실제 장치 없이 확인한다.</summary>
/// <remarks>2026-12-27 R10-02·03(2.489)에서 추가했다.</remarks>
public sealed class PortableDeviceTests
{
    /// <summary>PCM 형식 18바이트를 만든다.</summary>
    /// <param name="channels">채널 수다.</param><param name="rate">초당 표본 수다.</param><param name="bits">비트 수다.</param>
    private static byte[] Format(ushort channels, uint rate, ushort bits)
    {
        byte[] format = new byte[18]; ushort align = (ushort)(channels * bits / 8);
        BinaryPrimitives.WriteUInt16LittleEndian(format, 1); BinaryPrimitives.WriteUInt16LittleEndian(format.AsSpan(2), channels);
        BinaryPrimitives.WriteUInt32LittleEndian(format.AsSpan(4), rate); BinaryPrimitives.WriteUInt32LittleEndian(format.AsSpan(8), rate * align);
        BinaryPrimitives.WriteUInt16LittleEndian(format.AsSpan(12), align); BinaryPrimitives.WriteUInt16LittleEndian(format.AsSpan(14), bits); return format;
    }

    /// <summary>묶음 하나를 덧붙인다. 홀수 길이는 한 바이트를 채운다.</summary>
    /// <param name="stream">쓸 곳이다.</param><param name="name">네 글자 이름이다.</param><param name="body">내용이다.</param>
    private static void Chunk(Stream stream, string name, byte[] body)
    {
        stream.Write(System.Text.Encoding.ASCII.GetBytes(name)); stream.Write(BitConverter.GetBytes((uint)body.Length)); stream.Write(body); if (body.Length % 2 != 0) stream.WriteByte(0);
    }

    /// <summary>중간 묶음을 건너뛰고 형식과 표본 위치를 찾으며, 잘린 파일은 거부한다.</summary>
    [Fact]
    public void RiffHeaderSkipsUnknownChunksAndRejectsTruncatedData()
    {
        using var stream = new MemoryStream(); stream.Write("RIFF\0\0\0\0WAVE"u8);
        Chunk(stream, "LIST", [1, 2, 3]); Chunk(stream, "fmt ", Format(1, 22050, 16)[..16]); Chunk(stream, "fact", [0, 0, 0, 0]); Chunk(stream, "data", [1, 2, 3, 4]);
        RiffWaveHeader? wave = RiffWaveHeader.Read(stream);
        Assert.NotNull(wave); Assert.Equal(Format(1, 22050, 16), wave.Format); Assert.Equal(4u, wave.DataBytes); Assert.Equal((uint)stream.Length - 4, wave.DataOffset);
        stream.SetLength(stream.Length - 1); Assert.Null(RiffWaveHeader.Read(stream));
    }

    /// <summary>Windows에서 게임의 모든 WAVE를 Winmm 경로와 견줘 같은 형식·위치·길이를 확인한다.</summary>
    [Fact]
    public void RiffHeaderMatchesWinmmForEveryGameSound()
    {
        if (!OperatingSystem.IsWindows()) return;
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        string[] files = Directory.GetFiles(data, "*.wav", SearchOption.AllDirectories); Assert.NotEmpty(files);
        // 파일마다 두 경로의 결과를 비교한다.
        foreach (string file in files)
        {
            using FileStream stream = File.OpenRead(file); RiffWaveHeader? portable = RiffWaveHeader.Read(stream);
            SoundWave? native = WindowsSoundFiles.ReadWave(file, default, null);
            Assert.Equal(native is null, portable is null); if (native is null || portable is null) continue;
            Assert.Equal(native.Format, portable.Format); Assert.Equal(native.DataOffset, portable.DataOffset); Assert.Equal((uint)native.Samples.Length, portable.DataBytes);
        }
    }

    /// <summary>한 번 재생은 끝에서 멈추고, 반복 재생은 이어지며, 좌우와 음량이 출력에 적용된다.</summary>
    [Fact]
    public void MixerPlaysLoopsAndAppliesVolumeAndPan()
    {
        var mixer = new SoftwareSoundMixer(100); byte[] data = new byte[8];
        // 16비트 PCM 표본 4개를 같은 값 16000으로 채운다.
        for (int i = 0; i < 4; i++) BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(i * 2), 16000);
        SoftwareSoundMixer.Voice voice = Assert.IsType<SoftwareSoundMixer.Voice>(mixer.Create(Format(1, 100, 16), data)); short[] output = new short[12];
        mixer.Mix(output); Assert.All(output, value => Assert.Equal(0, value)); Assert.Equal(0u, mixer.Status(voice));
        mixer.Play(voice, false); Assert.Equal(1u, mixer.Status(voice)); mixer.Mix(output);
        Assert.Equal([16000, 16000, 16000, 16000, 16000, 16000, 16000, 16000, 0, 0, 0, 0], output); Assert.Equal(0u, mixer.Status(voice));
        Assert.True(mixer.SetPan(voice, -10000)); Assert.True(mixer.SetVolume(voice, -2000)); Assert.False(mixer.SetVolume(voice, 1)); Assert.False(mixer.SetPan(voice, 10001));
        mixer.Play(voice, true); mixer.Mix(output); Assert.Equal(5u, mixer.Status(voice)); Assert.All(output.Where((_, i) => i % 2 == 0), value => Assert.InRange(value, 1599, 1601)); Assert.All(output.Where((_, i) => i % 2 == 1), value => Assert.Equal(0, value));
        mixer.Stop(voice); mixer.SetPosition(voice, 4); Assert.Equal((4u, 4u), mixer.Cursor(voice)); Assert.Null(mixer.Create(Format(1, 22050, 24), data));
    }

    /// <summary>복제본은 표본을 공유하되 재생 위치와 상태는 따로 가진다.</summary>
    [Fact]
    public void MixerDuplicateSharesSamplesOnly()
    {
        var mixer = new SoftwareSoundMixer(100); byte[] data = [255, 255, 255, 255]; SoftwareSoundMixer.Voice voice = mixer.Create(Format(1, 100, 8), data)!, copy = mixer.Duplicate(voice);
        Assert.Same(voice.Data, copy.Data); mixer.Play(copy, true); Assert.Equal(0u, mixer.Status(voice)); Assert.Equal(5u, mixer.Status(copy));
        mixer.Release(copy); short[] output = new short[4]; mixer.Mix(output); Assert.All(output, value => Assert.Equal(0, value));
    }

    /// <summary>대소문자를 구분하는 파일 시스템에서만 다른 철자를 실제 이름으로 바꾼다. Windows에서는 입력 그대로다.</summary>
    [Fact]
    public void PortablePathFindsNamesIgnoringCaseOutsideWindows()
    {
        string root = Directory.CreateTempSubdirectory("netstorm-path-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Movie")); string file = Path.Combine(root, "Movie", "Intro.SMK"); File.WriteAllBytes(file, [1]);
            string asked = root + "\\MOVIE\\intro.smk"; Assert.Equal(OperatingSystem.IsWindows() ? asked : file, PortablePath.Resolve(asked)); Assert.True(File.Exists(PortablePath.Resolve(asked)));
            Assert.Equal(["Intro.SMK"], PortablePath.Find(Path.Combine(root, "Movie") + "\\*.smk"));
            Assert.Equal(!OperatingSystem.IsWindows(), PortablePath.IsNativeAbsolute(System.Text.Encoding.UTF8.GetBytes(root.Replace(Path.DirectorySeparatorChar, '\\') + "\\new.dat")));
            Assert.False(PortablePath.IsNativeAbsolute("\\D\\gifcloud.COL"u8)); Assert.False(PortablePath.IsNativeAbsolute("d/file"u8));
        }
        finally { Directory.Delete(root, true); }
    }

    /// <summary>POSIX 로캘 이름을 지원 언어 번호로 바꾼다.</summary>
    /// <param name="locale">로캘 이름이다.</param><param name="language">기대하는 LANGID다.</param>
    [Theory]
    [InlineData("ko_KR.UTF-8", 0x412)] [InlineData("ja_JP.UTF-8", 0x411)] [InlineData("de_DE", 0x407)] [InlineData("en_GB.UTF-8", 0x809)] [InlineData("C", 0x409)] [InlineData("", 0x409)]
    public void LocaleSelectsLanguage(string locale, int language) => Assert.Equal(language, WindowsLanguageOptions.FromLocale(locale));
}
