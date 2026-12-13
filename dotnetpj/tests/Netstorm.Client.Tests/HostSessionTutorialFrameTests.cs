using System.Runtime.Versioning;
using System.Text;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Tests; // 실제 세션과 대본의 공통 튜토리얼 프레임을 검사한다.

/// <summary>현재 미션 안내와 단계 판정이 동일한 게이트를 쓰는지 확인한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 세션·대본에서 시간 안내 정지와 제작 단계 진행을 같은 프레임에 연결한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void TutorialFrameCombinesActualSessionScriptAndGate()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext(); PrepareDudeMotion(scene); var session = scene.Session;
        var config = new ConfigInterface(_ => Encoding.Latin1.GetBytes("missionType=Tutorial\n[A.]\nstart\n[@5]\ntime\n"));
        config.Configuration.Assign("missionSpec=mission\n"); using var script = new MissionScript(config, "test");
        uint token = 0; var runtime = GuideMissionRuntime.Create(script, 0, 0, ref token);
        runtime.Gate.TutorialNumber = 1; runtime.Gate.Started = 1; runtime.Gate.LockFrames = 0;
        MissionTimeSchedule.Initialize(script, runtime, new());
        session.MissionPlayer.BattleOwner = 1; session.PlayerRecords[180 + 0x50] = 0x22;
        var shown = new List<string>(); bool paused = false; int closes = 0;
        var frame = session.MakeTutorialFrame(runtime, script, new()
        {
            Frame = new()
            {
                GameSeconds = () => 10, Paused = () => paused, DialogsClear = () => true,
                KnowledgeOpen = () => false, GuideOpen = () => false, BlockingGumpOpen = () => false,
                EndDemo = () => { }, Pause = () => paused = true, Resume = () => paused = false
            },
            GuideTell = name => { shown.Add(name); return true; }, OutcomeTell = _ => false,
            OutcomeBlocked = () => 1, CloseTransient = () => closes++
        });
        Assert.Equal(1u, frame.Event(new InputEvent(0x020000d2, 0, 0)));
        Assert.Equal(new[] { "@5" }, shown); Assert.True(paused); Assert.Equal(1u, runtime.Gate.ScriptPaused);
        Assert.Equal(1u, runtime.State.TellAtIndex); Assert.Equal(0, runtime.Gate.TellAtSeconds); Assert.Equal(1, closes);
        scene.Surface.Storage.Types[100].Flags2 |= 4; session.TotalMade.LocalSecondaryCounts[100] = 1;
        paused = false; runtime.Gate.ScriptPaused = 0; frame.Frame(); Assert.Equal((int)'B', runtime.Gate.Stage);
        session.ReleasePlayerRecordViews(); Assert.Throws<ObjectDisposedException>(() => frame.Frame());
    }
}
