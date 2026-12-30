using System.Reflection;
using System.Runtime.Versioning;
using Netstorm.Assets;
using Netstorm.Client.Audio;
using Netstorm.Client.Display;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 플레이에서 느껴진 차이(DN-EXP)를 고친 규칙을 창과 장치 없이 지킨다.
namespace Netstorm.Client.Tests;

/// <summary>플레이 경험 재대조에서 고친 시계·소리·화면 복사·설정 조회 규칙의 회귀 시험이다. 2026-12-27 DN 2.482에서 추가했다.</summary>
[SupportedOSPlatform("windows")]
public sealed class ExperienceRegressionTests
{
    /// <summary>제품 음향 소유자의 비공개 필드를 읽는다.</summary>
    /// <typeparam name="T">필드 형식이다.</typeparam>
    /// <param name="audio">읽을 소유자다.</param>
    /// <param name="name">필드 이름이다.</param>
    private static T Field<T>(HostMissionAudio audio, string name) => (T)typeof(HostMissionAudio).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(audio)!;

    /// <summary>검사 자료로 시작 문맥을 만든다.</summary>
    private static HostStartupScene Startup() => new(GameDataLocator.FindDataDirectory() ?? throw new InvalidOperationException("게임 자료 없음"));

    /// <summary>일반 실행의 시계가 OS 틱의 15.6ms 눈금이 아니라 1ms 눈금으로 전진하는지 확인한다(DN-EXP-F-01).</summary>
    [Fact]
    public void WallClockAdvancesByMilliseconds()
    {
        var clock = new HostTimeSource(); int steps = 0; uint largest = 0;
        // OS 틱이면 60ms에 4번쯤만 바뀌어 몇 번을 재도 넘지 못한다. 전체 시험 중에는 PC가 수십 ms 멈추기도 하므로 스무 구간 가운데 한 번만 넘으면 된다. 2026-12-29 DN 2.505
        for (int attempt = 0; attempt < 20 && steps < 12; attempt++)
        {
            uint first = clock.Milliseconds, last = first; steps = 0; largest = 0;
            // 60ms 동안 시계가 바뀐 횟수와 가장 큰 한 번의 전진을 센다.
            while (last - first < 60)
            {
                uint now = clock.Milliseconds;
                if (now == last) continue;
                steps++; largest = Math.Max(largest, now - last); last = now;
            }
        }
        Assert.True(steps >= 12, $"60ms 동안 {steps}번만 전진했다(최대 {largest}ms)");
        // OS 틱은 15.6ms 눈금으로 버리므로 두 값의 차이는 음수일 수도 있다. 읽는 사이에 PC가 멈추는 것까지 넉넉히 둔다. 2026-12-29 DN 2.505
        Assert.InRange(unchecked((int)((uint)Environment.TickCount - clock.Milliseconds)), -200, 200);
    }

    /// <summary>같은 본문을 여러 번 조회해도 값이 같고, 값을 바꾸면 옛 값이 남지 않는지 확인한다.</summary>
    [Fact]
    public void ConfigLookupCacheFollowsText()
    {
        Config config = new ConfigInterface(null).Configuration;
        config.Set("sound", "1");
        Assert.Equal("1", config.GetRaw("sound")); Assert.Equal("1", config.GetRaw("SOUND")); Assert.Null(config.GetRaw("music"));
        config.Set("sound", "0"); config.Set("music", "1");
        Assert.Equal("0", config.GetRaw("sound")); Assert.Equal("0", config.GetRaw("SOUND")); Assert.Equal("1", config.GetRaw("music"));
    }

    /// <summary>겹치지 않는 원본은 행째로, 화면 배열 자신은 단어 단위로 복사해 옛 순서의 결과를 지키는지 확인한다.</summary>
    /// <param name="overlap">화면 배열 자신을 원본으로 쓰면 참이다.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BlitBufferKeepsWordOrderResult(bool overlap)
    {
        var screen = new Screen(32, 8); screen.SetMode(ScreenMode.BackBufferDib); screen.SetClip(0, 0, 32, 8); screen.Lock();
        var filled = new byte[screen.Pixels.Length];
        // 위치마다 다른 값으로 채운다.
        for (int i = 0; i < filled.Length; i++) filled[i] = (byte)(i * 7 + 3);
        screen.BlitBuffer(0, 0, filled, screen.Pitch, new ScreenRect(0, 0, 32, 8));
        byte[] expected = screen.Pixels.ToArray();
        byte[] source = overlap ? expected : filled;
        // 원본의 왼쪽 위에서 13×5를 세 칸 오른쪽·한 행 아래로 4바이트씩 옮긴 기준을 만든다.
        for (int row = 0; row < 5; row++)
            // 한 행의 13바이트를 4바이트 단위, 남으면 1바이트 단위로 옮겨 기대 결과를 만든다.
            for (int column = 0; column < 13;)
            {
                int bytes = 13 - column >= 4 ? 4 : 1;
                byte[] word = source.AsSpan(row * screen.Pitch + column, bytes).ToArray();
                word.CopyTo(expected, (row + 1) * screen.Pitch + 3 + column);
                column += bytes;
            }
        if (overlap) screen.BlitBuffer(3, 1, screen.Pixels, screen.Pitch, new ScreenRect(0, 0, 13, 5));
        else screen.BlitBuffer(3, 1, filled, screen.Pitch, new ScreenRect(0, 0, 13, 5));
        Assert.Equal(expected, screen.Pixels.ToArray()); screen.Unlock();
    }

    /// <summary>끝난 소리를 매 프레임 다시 세면 재생 수가 줄고, 옵션으로 닫은 장치는 다시 켤 수 있다고 알리는지 확인한다(DN-EXP-S-01·S-03).</summary>
    [Fact]
    public void AudioRecountsAndStaysReopenableAfterSoundOff()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var audio = new HostMissionAudio(Startup(), () => 0);
        SoundState state = Field<SoundState>(audio, "_state");
        state.Playing = 8; audio.CountPlaying(); Assert.Equal(0, state.Playing);
        Assert.False(audio.OptionsAvailable);
        state.Initialized = true; Assert.True(audio.OptionsAvailable);
        // 원문 정책은 Sound가 꺼지면 열린 장치를 닫는다. 창 번호는 열 때만 쓰므로 0이어도 된다.
        audio.Interpret(0, new ClientAudioOptions { Sound = false, Music = false, SoundVolumeStep = 1, MusicVolumeStep = 1 });
        Assert.False(audio.DeviceReady); Assert.True(audio.OptionsAvailable);
    }

    /// <summary>비행 유닛의 발사음을 실제 자료 키로 읽는지 확인한다(DN-EXP-S-04).</summary>
    [Fact]
    public void FlyerFireSoundsUseRealTypeKey()
    {
        IReadOnlyList<RiftTypeDefinition> definitions = MissionFortLoad.LoadTypeDefinitions(Startup().Files);
        Assert.All(definitions, definition => Assert.Null(definition.String("firingSound")));
        Assert.Contains(definitions, definition => !string.IsNullOrEmpty(definition.String("fireSound")));
        string named = string.Join(";", definitions.Where(definition => !string.IsNullOrEmpty(definition.String("fireSound"))).Select(definition => definition.Name + "=" + definition.String("fireSound")));
        Assert.True(named.Contains("whirligig", StringComparison.OrdinalIgnoreCase), named);
    }
}
