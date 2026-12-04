using System.Buffers.Binary;
using Netstorm.Core.Original;

// State7 전투 진입 앞부분의 실제 상태와 효과 순서를 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>구역·재접속 캡처와 부분 실패를 검사한다.</summary>
public sealed class ClientNativeBattleStartingTests
{
    /// <summary>같은 실제 상태와 관찰 가능한 상자를 준비한다.</summary>
    private sealed class Scene
    {
        /// <summary>현재와 다음 상태를 포함한 실제 저장소다.</summary>
        public LocalMissionStateStorage State { get; } = new() { Current = new byte[144], Next = new byte[144] };
        /// <summary>현재 구역 예약 수다.</summary>
        public UIntBox Pending { get; } = new();
        /// <summary>현재 틱 상자다.</summary>
        public UIntBox Ticks { get; } = new();
        /// <summary>현재 출처 상자다.</summary>
        public UIntBox Source { get; } = new();
        /// <summary>현재 CD 결과다.</summary>
        public UIntBox Cd { get; } = new();
        /// <summary>같은 HTML 배경이다.</summary>
        public byte[] Background { get; } = [17, 18];
        /// <summary>현재 진입의 지역값이다.</summary>
        public ClientNativeBattleStartingRequest Request { get; } = new();
        /// <summary>같은 상태와 상자를 실제 준비 입력으로 빌린다.</summary>
        public ClientNativeBattleStartingGlobals Globals() => new() { State = State, ZonePending = Pending, GameTicks = Ticks, SourceType = Source, CdPresent = Cd, Background = Background };
        /// <summary>현재 상태의 지정 DWORD를 변경한다.</summary>
        public void Set(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(State.Current.Span[offset..], value);
    }

    /// <summary>정리 전 구역과 재접속 값을 캡처하고 실제 효과를 원문 순서로 부른다.</summary>
    [Fact]
    public void CapturesZoneBeforeCleanupAndRestoresCurrentReconnect()
    {
        var scene = new Scene(); scene.Set(0, 7); scene.Set(0x80, 123); scene.Set(0x84, 1);
        scene.Pending.Value = 2; scene.Ticks.Value = 44; scene.Source.Value = 55; var calls = new List<string>();
        var hooks = new ClientNativeBattleStartingHooks
        {
            BeginLoading = () => calls.Add("loading"), SelectDenominator = () => calls.Add("denominator"),
            Cleanup = reason =>
            {
                calls.Add("cleanup:" + reason); Assert.True(scene.Request.StoredZone); Assert.Equal(123u, scene.Request.ZoneToken);
                Assert.Equal(2u, scene.Request.Starting!.Value.ZonePending); Assert.Equal(0, scene.Background[0]);
                scene.Pending.Value = 0; scene.Ticks.Value = 9; scene.Source.Value = 10;
            },
            CheckCd = () => { calls.Add("cd"); return 3; }, RefreshCommands = () => calls.Add("commands"),
            SetBattle = () => { calls.Add("battle"); Assert.Equal(44u, scene.Ticks.Value); Assert.Equal(55u, scene.Source.Value); },
            StartBattleScene = () => calls.Add("music"),
        };
        ClientNativeBattleStarting.Prepare(scene.Globals(), scene.Request, hooks);
        Assert.Equal(new[] { "loading", "denominator", "cleanup:1", "cd", "commands", "battle", "music" }, calls);
        Assert.Equal(3u, scene.Cd.Value); Assert.Equal(18, scene.Background[1]);
        Assert.Equal(0u, scene.Pending.Value); Assert.Equal(123u, scene.Request.ZoneToken);
    }

    /// <summary>구역이 없으면 토큰을 보관하지 않고 정리 뒤 현재 재접속 여부를 다시 읽는다.</summary>
    [Fact]
    public void NoZoneAndChangedReconnectUseCurrentState()
    {
        var scene = new Scene(); scene.Set(0, 7); scene.Set(0x80, 0x1234); scene.Set(0x84, 1);
        scene.Ticks.Value = 44; scene.Source.Value = 55;
        ClientNativeBattleStarting.Prepare(scene.Globals(), scene.Request, new()
        {
            BeginLoading = () => { }, SelectDenominator = () => { },
            Cleanup = _ => { scene.Set(0x84, 0); scene.Ticks.Value = 7; scene.Source.Value = 8; },
            CheckCd = () => 0, SetBattle = () => { },
        });
        Assert.False(scene.Request.StoredZone); Assert.Equal(0u, scene.Request.ZoneToken);
        Assert.Equal(7u, scene.Ticks.Value); Assert.Equal(8u, scene.Source.Value);
    }

    /// <summary>정리 실패는 캡처한 실제 앞부분을 유지하며 후속 CD·모드는 실행하지 않는다.</summary>
    [Fact]
    public void CleanupFailurePreservesCapturedPrefix()
    {
        var scene = new Scene(); scene.Set(0, 7); scene.Set(0x80, 77); scene.Pending.Value = 1;
        var failure = new IOException("정리 실패"); bool later = false;
        var hooks = new ClientNativeBattleStartingHooks
        {
            BeginLoading = () => { }, SelectDenominator = () => { }, Cleanup = _ => throw failure,
            CheckCd = () => { later = true; return 1; }, SetBattle = () => later = true,
        };
        Assert.Same(failure, Assert.Throws<IOException>(() => ClientNativeBattleStarting.Prepare(scene.Globals(), scene.Request, hooks)));
        Assert.False(later); Assert.True(scene.Request.StoredZone); Assert.Equal(77u, scene.Request.ZoneToken); Assert.Equal(0, scene.Background[0]);
        Assert.Throws<InvalidOperationException>(() => ClientNativeBattleStarting.Prepare(scene.Globals(), scene.Request, hooks));
    }
}
