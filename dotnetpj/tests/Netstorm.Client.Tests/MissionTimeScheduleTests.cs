using System.Text;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 실제 대본과 같은 미션 상태의 시간 예약을 검사한다.

/// <summary>설정 섹션 목록과 첫 기한의 실제 공유를 확인한다.</summary>
public sealed class MissionTimeScheduleTests
{
    /// <summary>현재 대본을 실제 Config 객체로 읽는다.</summary>
    private static MissionScript Script(string text)
    {
        var config = new ConfigInterface(_ => Encoding.Latin1.GetBytes(text));
        config.Configuration.Assign("missionSpec=mission\n");
        return new MissionScript(config, "test");
    }

    /// <summary>실제 섹션 순서와 현재 인덱스로 첫 기한을 정하고 후속 갱신도 같은 대본을 읽는다.</summary>
    [Fact]
    public void ActualScriptAndRuntimeShareSchedule()
    {
        using var script = Script("missionType=Tutorial\n[@10]\nfirst\n[@25]\nsecond\n");
        uint token = 0; var runtime = GuideMissionRuntime.Create(script, 0, 0, ref token);
        runtime.State.TellAtIndex = 1;
        MissionTimeSchedule.Initialize(script, runtime, new());
        Assert.Equal("@10;@25;", script.Get("tellAtList")); Assert.Equal(25, runtime.Gate.TellAtSeconds);
        Assert.NotNull(runtime.StartBody);
        _ = script.Set("tellAtList", "@7;@42;"); runtime.StartBody.RefreshTellAt();
        Assert.Equal(42, runtime.Gate.TellAtSeconds);
        Assert.Throws<InvalidOperationException>(() => MissionTimeSchedule.Initialize(script, runtime, new()));
    }

    /// <summary>시간 안내 섹션이 없는 실제 대본은 예약을 0으로 둔다.</summary>
    [Fact]
    public void EmptyScheduleClearsDeadline()
    {
        using var script = Script("missionType=Tutorial\n[Briefing]\ntext\n");
        uint token = 0; var runtime = GuideMissionRuntime.Create(script, 0, 0, ref token);
        runtime.Gate.TellAtSeconds = 99;
        MissionTimeSchedule.Initialize(script, runtime, new());
        Assert.Equal("", script.Get("tellAtList")); Assert.Equal(0, runtime.Gate.TellAtSeconds);
    }
}
