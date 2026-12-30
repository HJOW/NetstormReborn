using System.IO;
using System.Runtime.Versioning;
using Netstorm.Client;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 재생 객체 조회/기록과 원본 ConstructionBindings 전체 상태를 대조한다.
namespace Netstorm.Client.Tests;

// H-1f1b21d 재생 객체·ConstructionBindings 전체 상태를 검사한다. 2026-12-02 H-1f1b21d에서 추가됐다.
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>재생 관문이 켜졌을 때 실제 재생 객체 조회/기록이 미연결 없이 돈다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionConfirmUsesRealReplayLookupAndRecord()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        var owner = PrepareConstructionFailure(scene);
        scene.Surface.Storage.BindFactoryPostPopLevel(new Audio.SceneMusicVirtualCount(scene.Surface).Count);
        session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") });
        // 좌표가 0과 256 사이의 맵 안쪽인지 돌려준다.
        static bool Inside(float x, float y) => 0f < x && x < 256f && 0f < y && y < 256f;
        var labels = new List<(string Label, uint Sid)>();
        int refreshes = 0;
        session.BuildConstructionNoticeWorldDevices(owner, () => refreshes++);
        session.BuildConstructionConfirmWorldDevices(owner, owner.ReplayEffects(Inside, (label, sid) => labels.Add((label, sid))));
        using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage);
        NuggetGround(scene);
        session.Gameplay.Player.BattleOwner = 1;
        session.Gameplay.Authority.Server = true;
        session.Gameplay.Authority.Boss = true;
        // 관문이 꺼져 있으면 재생 장치를 호출하지 않고 조용히 성공한다.
        Assert.True(session.ConfirmWorldConstruction(new(85, 100, 100, 1, 0, 0, 1, 0, 0, 0)));
        Assert.Empty(labels);
        // 관문이 켜졌으나 살아 있는 재생 객체가 없으면 호스트 수명으로 명시 거부한다.
        owner.BuildReplayPlayingBox.Value = 1;
        var missing = Assert.Throws<InvalidOperationException>(() => session.ConfirmWorldConstruction(new(85, 100, 100, 1, 0, 0, 1, 0, 0, 0)));
        Assert.Contains("호스트 수명", missing.Message);
        Assert.DoesNotContain("미연결", missing.Message);
        Assert.Empty(labels);
        // 살아 있는 라벨 재생 객체가 있으면 첫 SID를 통지한다.
        owner.HasLiveReplayObject = true;
        owner.ReplayState.Current = 5;
        byte[] name = [(byte)'R', (byte)'L', (byte)'T', (byte)'E', (byte)'S', (byte)'T', 0];
        Array.Copy(name, owner.ReplayState.Events[5].Name, name.Length);
        owner.ReplayState.Events[5].X = 300;
        owner.ReplayState.Events[5].Y = 300;
        Assert.True(session.ConfirmWorldConstruction(new(85, 100, 100, 1, 0, 0, 1, 0, 0, 0)));
        var recorded = Assert.Single(labels);
        Assert.Equal("TEST", recorded.Label);
        Assert.NotEqual(0u, recorded.Sid);
        // 보드 안 재생 위치는 기록 대상이 아니다.
        labels.Clear();
        owner.ReplayState.Events[5].X = 50;
        owner.ReplayState.Events[5].Y = 60;
        Assert.True(session.ConfirmWorldConstruction(new(85, 100, 100, 1, 0, 0, 1, 0, 0, 0)));
        Assert.Empty(labels);
        owner.BuildReplayPlayingBox.Value = 0;
        owner.HasLiveReplayObject = false;
    }

    /// <summary>바인딩 전체 상태가 같은 장기 owner의 실제 값을 공유한다. 2026-12-02 H-1f1b21d에서 추가됐다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionBindingsShareFullLiveState()
    {
        if (!OperatingSystem.IsWindows()) return;
        // 네 상태의 기본 여덟 역할은 원문 PATCH1078 상수와 같다.
        uint[] original = [107, 82, 94, 157, 131, 129, 140, 142];
        Assert.Equal(original, new ConstructionConfirmState().PatternTypes);
        Assert.Equal(original, new ConstructionRequestState().PatternTypes);
        Assert.Equal(original, new ConstructionClearState().PatternTypes);
        Assert.Equal(original, new ConstructionPlaceState().PatternTypes);
        using var scene = new BombStrikeContext();
        HostSession session = scene.Session;
        var owner = PrepareConstructionFailure(scene);
        session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new IOException("미선택 환불"), Format = (_, _) => throw new IOException("미선택 서식"), TellOthers = (_, _) => throw new IOException("미선택 안내"), TellPlayer = (_, _) => throw new IOException("미선택 안내"), Tell = _ => throw new IOException("미선택 안내"), SendReject = (_, _) => throw new IOException("미선택 취소") });
        session.BuildConstructionNoticeWorldDevices(owner, () => { });
        // 같은 장기 owner가 아니면 확정 결합을 거부한다. 실제 확정 설치 전에 확인한다.
        var foreign = new ClientConstructionGlobals(scene.Surface.Storage, new GameRandom(9), () => 0);
        // 좌표가 0과 256 사이의 맵 안쪽인지 돌려준다.
        static bool Inside(float x, float y) => 0f < x && x < 256f && 0f < y && y < 256f;
        Assert.Throws<ArgumentException>(() => session.BuildConstructionConfirmWorldDevices(foreign, foreign.ReplayEffects(Inside, null)));
        session.BuildConstructionConfirmWorldDevices(owner, owner.ReplayEffects((x, y) => true, null));
        session.BuildConstructionRequestWorldDevices(owner);
        // 같은 실패 월드를 공유하며 매번 다시 만들지 않는다.
        Assert.Same(owner.FailureWorld(), owner.FailureWorld());
        // 여덟 역할이 모두 현재 실제 값을 읽는다.
        uint[] live =
        [
            scene.Surface.Storage.GameAux().PuzzlePieceType,
            scene.Surface.Storage.Links.BridgeType,
            scene.Surface.Storage.Links.IslandType,
            scene.Surface.Storage.Links.NoIslandType,
            scene.Surface.Storage.GameAux().ThunderCannonTypeBox.Value,
            scene.Surface.Storage.GameAux().RainCannonTypeBox.Value,
            scene.Surface.Storage.GameAux().WindArcherTypeBox.Value,
            scene.Surface.Storage.GameAux().WindBlockerTypeBox.Value,
        ];
        Assert.Equal(live, owner.FailureWorld().PatternTypes.ToArray());
        Assert.Equal(scene.Surface.Storage.Links.NoIslandType, owner.FailureWorld().NoIslandType());
        Assert.Equal(session.WorldConstructionRequestState.CurrentNoIslandType(), owner.FailureWorld().NoIslandType());
        // 살아 있는 값이 바뀌면 공유 읽기에도 같은 값이 보인다.
        uint saved = scene.Surface.Storage.GameAux().WindBlockerTypeBox.Value;
        scene.Surface.Storage.GameAux().WindBlockerTypeBox.Value = 9999u;
        try
        {
            uint[] changed = (uint[])live.Clone();
            changed[7] = 9999u;
            Assert.Equal(changed, owner.FailureWorld().PatternTypes.ToArray());
        }
        finally { scene.Surface.Storage.GameAux().WindBlockerTypeBox.Value = saved; }
    }
}
