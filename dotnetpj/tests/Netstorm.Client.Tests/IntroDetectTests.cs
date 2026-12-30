using Netstorm.Assets;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 이 프로젝트를 시험하는 코드의 네임스페이스다. 이 파일에는 IntroDetectTests 형식이 있다.
namespace Netstorm.Client.Tests;

// 시작 detect intro의 현재 경로·파일 존재 판정을 대조한다.
// 2026-11-26 1.052에서 SL-2a intro 감지용으로 추가했다.
public sealed class IntroDetectTests
{
    /// <summary>실제 배포 자산과 장기 Intro 표시값을 묶는다.</summary>
    /// <returns>시작 장면과 표시값이다.</returns>
    private static (HostStartupScene Startup, UIntBox Available) Scene()
    {
        string? data = GameDataLocator.FindDataDirectory(); Assert.NotNull(data);
        return (new HostStartupScene(data), new UIntBox());
    }

    /// <summary>빈 경로는 파일 장치를 요구하지 않고 0을 둔다.</summary>
    [Fact]
    public void EmptyPathKeepsZeroWithoutProbe()
    {
        var (_, available) = Scene();
        bool probed = false;
        Assert.Equal(0u, RawIntroMenu.DetectIntroMovie(available, () => "", name => { probed = true; return 1u; }));
        Assert.Equal(0u, available.Value);
        Assert.False(probed);
    }

    /// <summary>없는 영상은 0을 둔다.</summary>
    [Fact]
    public void MissingMovieKeepsZero()
    {
        (HostStartupScene startup, UIntBox available) = Scene();
        Assert.Equal(0u, RawIntroMenu.DetectIntroMovie(available, () => "d/no-such-movie.avi",
            name => startup.Files.TryReadAllBytes(name) is not null ? 1u : 0u));
        Assert.Equal(0u, available.Value);
    }

    /// <summary>있는 파일은 NUL 뒤를 잘라도 1을 쓴다.</summary>
    [Fact]
    public void PresentMovieWritesOne()
    {
        (HostStartupScene startup, UIntBox available) = Scene();
        // 실제 배포 SHP가 존재하므로 영상처럼 감지된다.
        Assert.Equal(1u, RawIntroMenu.DetectIntroMovie(available, () => "d/_shapes.shp\0stale",
            name => startup.Files.TryReadAllBytes(name) is not null ? 1u : 0u));
        Assert.Equal(1u, available.Value);
    }

    /// <summary>영상이 없는 언어만 영어 영상으로 바꾸고, 영어·독일어·사용자 영상·다른 이름은 그대로 둔다. (2026-12-26 2.480, D14)</summary>
    [Fact]
    public void MissingLanguageUsesEnglishMovie()
    {
        // 언어별 인트로 영상 경로를 만드는 시험용 MOVIE 폴더 경로다.
        const string folder = "C:\\게임/MOVIE\\";
        List<string> files = [folder + "englishintro2x.smk", folder + "germanintro2x.smk"], calls = [];
        // 조회한 파일 이름을 기록하고 가상 파일 목록에 있는지 돌려준다.
        bool Exists(string name) { calls.Add(name); return files.Contains(name); }
        // 원본 영상이 없는 네 언어와 대문자 이름이다.
        foreach (string language in new[] { "korean", "japanese", "french", "spanish", "KOREAN" })
            Assert.Equal(folder + "englishintro2x.smk", RawIntroMenu.ResolveIntroMovie(folder + language + "intro2x.smk", Exists));
        calls.Clear();
        // 바꿀 대상이 아니면 파일도 조회하지 않는다.
        foreach (string name in new[] { "englishintro2x.smk", "germanintro2x.smk", "intro2x.smk", "other.smk", "" })
            Assert.Equal(folder + name, RawIntroMenu.ResolveIntroMovie(folder + name, Exists));
        Assert.Empty(calls);
        files.Add(folder + "koreanintro2x.smk");
        Assert.Equal(folder + "koreanintro2x.smk", RawIntroMenu.ResolveIntroMovie(folder + "koreanintro2x.smk", Exists));
        files.Clear();
        Assert.Equal(folder + "koreanintro2x.smk", RawIntroMenu.ResolveIntroMovie(folder + "koreanintro2x.smk", Exists));
    }

    /// <summary>실제 설정과 배포 영상으로 여섯 언어의 경로가 모두 있는 파일로 풀린다. (2026-12-26 2.480, D14)</summary>
    /// <param name="language">현재 언어다.</param>
    /// <param name="movie">재생할 영상 이름이다.</param>
    [Theory]
    [InlineData("english", "englishintro2x.smk")]
    [InlineData("german", "germanintro2x.smk")]
    [InlineData("korean", "englishintro2x.smk")]
    [InlineData("japanese", "englishintro2x.smk")]
    [InlineData("french", "englishintro2x.smk")]
    [InlineData("spanish", "englishintro2x.smk")]
    public void EveryLanguageResolvesToAnExistingMovie(string language, string movie)
    {
        (HostStartupScene startup, _) = Scene();
        startup.Configuration.Set("currentLanguage", language);
        string path = RawIntroMenu.ResolveIntroMovie(startup.Configuration.PathSpec("introMovie"),
            name => name.EndsWith("englishintro2x.smk", StringComparison.OrdinalIgnoreCase) || name.EndsWith("germanintro2x.smk", StringComparison.OrdinalIgnoreCase));
        Assert.EndsWith("MOVIE\\" + movie, path, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>장치 누락은 명시 실패다.</summary>
    [Fact]
    public void MissingDevicesFailExplicitly()
    {
        var (_, available) = Scene();
        Assert.Throws<ArgumentNullException>(() => RawIntroMenu.DetectIntroMovie(null!, () => "", _ => 0u));
        Assert.Throws<ArgumentNullException>(() => RawIntroMenu.DetectIntroMovie(available, null!, _ => 0u));
        Assert.Throws<ArgumentNullException>(() => RawIntroMenu.DetectIntroMovie(available, () => "d/x.avi", null!));
    }

    /// <summary>PlayIntro가 아니면 소비하지 않는다.</summary>
    [Fact]
    public void ForeignCommandIsNotConsumed()
    {
        var state = new LocalMissionStateStorage { Next = new byte[0x90] };
        Assert.False(RawIntroMenu.DispatchPlayIntroInput(new(0x020000d9u, 0, 0), state));
        Assert.False(RawIntroMenu.DispatchPlayIntroInput(new(0x1b0000u, 0, 0), state));
        Assert.All(state.Next.ToArray(), value => Assert.Equal(0, value));
    }

    /// <summary>뗌은 소비만 하고 다음 블록을 건드리지 않는다.</summary>
    [Fact]
    public void ReleaseConsumesWithoutWritingNext()
    {
        var state = new LocalMissionStateStorage { Next = new byte[0x90] };
        Assert.True(RawIntroMenu.DispatchPlayIntroInput(new(RawIntroMenu.PlayIntroCommand | InputCode.Release, 0, 0), state));
        Assert.All(state.Next.ToArray(), value => Assert.Equal(0, value));
    }

    /// <summary>누름은 다음 블록에 39·35번 DWORD를 쓴다.</summary>
    [Fact]
    public void PressWritesIntroNextState()
    {
        var state = new LocalMissionStateStorage { Next = new byte[0x90] };
        Assert.True(RawIntroMenu.DispatchPlayIntroInput(new(RawIntroMenu.PlayIntroCommand, 0, 0), state));
        Assert.Equal(39u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span));
        Assert.Equal(1u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span.Slice(35 * 4)));
        Assert.Throws<ArgumentOutOfRangeException>(() => RawIntroMenu.DispatchPlayIntroInput(new(RawIntroMenu.PlayIntroCommand, 0, 0),
            new LocalMissionStateStorage { Next = new byte[8] }));
    }
}
