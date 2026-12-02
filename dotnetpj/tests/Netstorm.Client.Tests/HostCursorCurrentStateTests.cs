using Netstorm.Client.Input;
using Netstorm.Client.Host;

// 커서 진입마다 같은 Session의 현재 owner·전투·미션 관문을 반영한다.
namespace Netstorm.Client.Tests;

/// <summary>원문 Prepare의 현재 상태와 효과 순서다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 조회 전에 현재 값을 복사하며 콜백 중 변경은 다음 진입에서 반영한다.</summary>
    [Fact]
    public void CursorEntryPreparesCurrentWorldStateBeforeQuery()
    {
        HostSession? current = null; var observed = new List<(uint Owner, uint Battle, uint Blocked)>();
        var dropping = new CursorDropHooks { QueryCursor = () => { var state = current!.Gameplay.Cursor; observed.Add((state.LocalPlayer, state.Battle, state.Blocked)); current.MissionPlayer.BattleOwner = 7; } };
        (current, _) = CursorDeviceScene(dropEffects: dropping); var cursor = current.Gameplay.Cursor;
        current.MissionPlayer.BattleOwner = 3; current.OwnerMode.Battle = true; current.WorldGlobals.MissionPost = false;
        cursor.LocalPlayer = 99; cursor.Battle = 99; cursor.Blocked = 99; cursor.LockDepth = 0; cursor.Legal = 0;
        current.DropCursor(); Assert.Equal((3u, 1u, 0u), Assert.Single(observed)); Assert.Equal(3u, cursor.LocalPlayer);
        current.OwnerMode.Battle = false; current.WorldGlobals.MissionPost = true; current.DropCursor();
        Assert.Equal((7u, 0u, 1u), observed[1]); Assert.Equal(7u, cursor.LocalPlayer);
        current.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(current.DropCursor); current.ReleasePlayerRecordViews();
    }
    /// <summary>현재 전투와 미션 상태가 비용 차감 뒤 저장 요청 여부를 결정한다.</summary>
    [Fact]
    public void CursorCurrentStateControlsBattleRefreshAfterCharge()
    {
        HostSession? current = null; int saves = 0; int charges = 0;
        var dropping = new CursorDropHooks
        {
            QueryCursor = () => current!.Gameplay.Cursor.Legal = 1, PrepareCursor = () => { }, Highlight = _ => { }, PlayDrop = () => { },
            PreviewSource = _ => 6, Pop = (_, _, _, _) => { }, Destroy = (_, _) => { },
            AddLocalSp = _ => charges++, ShowSp = (_, _, _, _) => { }, BattleRefresh = () => saves++,
            ActivatePreview = _ => { }, SelectCursor = _ => { }, Refresh = (_, _, _) => { },
        };
        (current, _) = CursorDeviceScene(dropEffects: dropping); var cursor = current.Gameplay.Cursor;
        int preview = current.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        cursor.Type = 100; cursor.InputFlags = 0x80; cursor.CostFlags = 0x40; cursor.CursorGump = 0;
        current.OwnerMode.Battle = true; current.WorldGlobals.MissionPost = false;
        cursor.Preview = (uint)preview; cursor.LockDepth = 0; current.DropCursor(); Assert.Equal(1, saves);
        current.WorldGlobals.MissionPost = true;
        cursor.Preview = (uint)preview; cursor.LockDepth = 0; current.DropCursor(); Assert.Equal(1, saves);
        current.WorldGlobals.MissionPost = false; current.OwnerMode.Battle = false;
        cursor.Preview = (uint)preview; cursor.LockDepth = 0; current.DropCursor(); Assert.Equal(1, saves);
        Assert.Equal(3, charges); current.ReleasePlayerProcesses(); current.ReleasePlayerRecordViews();
    }

    /// <summary>상태 정리 전용 취소는 준비 값을 덮지 않고 일반 취소는 현재 값을 준비한다.</summary>
    [Fact]
    public void StateCancellationDoesNotPrepareCursorWorld()
    {
        var (session, _) = CursorDeviceScene(new CursorLifecycleHooks { PrepareCursor = () => { } }); var cursor = session.Gameplay.Cursor;
        cursor.LockDepth = 1; cursor.LocalPlayer = 99; session.MissionPlayer.BattleOwner = 4;
        session.CancelCursorForState(); Assert.Equal(99u, cursor.LocalPlayer);
        session.CancelCursor(); Assert.Equal(4u, cursor.LocalPlayer);
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }

    /// <summary>세션이 없거나 커서 장치가 아직 없으면 상태 정리의 장기 커서를 사용한다.</summary>
    [Fact]
    public void StateCursorSelectionFallsBackWithoutSessionOrCursor()
    {
        int calls = 0;
        var empty = new ClientGameplayGlobals();
        ClientStateWorldCleanup.CancelClientStateCursor(empty, () => calls++);
        var (session, _) = Scene();
        using var lease = session.Gameplay.AcquirePrepared();
        lease.Publish(session);
        ClientStateWorldCleanup.CancelClientStateCursor(session.Gameplay, () => calls++);
        Assert.Equal(2, calls);
        lease.Withdraw(session);
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }

    /// <summary>잡은 객체의 정리는 현재 세션의 수명 장치를 쓰고 준비 전 상태를 보존한다.</summary>
    [Fact]
    public void StateCursorSelectionCancelsHeldObjectThroughSession()
    {
        var events = new List<string>();
        var effects = new CursorLifecycleHooks
        {
            Highlight = value => events.Add("H" + value),
            SelectCursor = value => events.Add("S" + value),
            PrepareCursor = () => events.Add("P"),
            Destroy = (sid, flags) => events.Add($"D{sid},{flags}"),
        };
        var (session, _) = CursorDeviceScene(effects);
        using var lease = session.Gameplay.AcquirePrepared();
        lease.Publish(session);
        int preview = session.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        session.Pool.AllocatedBytes(preview).Fill(0);
        var cursor = session.Gameplay.Cursor;
        cursor.Preview = (uint)preview; cursor.LockDepth = 0; cursor.CostFlags = 0x100; cursor.InputFlags = 0;
        cursor.LocalPlayer = 99; session.MissionPlayer.BattleOwner = 4;
        ClientStateWorldCleanup.CancelClientStateCursor(session.Gameplay, () => throw new InvalidOperationException("세션 커서를 무시함"));
        Assert.Equal(0u, cursor.Preview); Assert.Equal(99u, cursor.LocalPlayer);
        Assert.Equal(new[] { "H0", "P", "S1", $"D{preview},0", "P" }, events);
        lease.Withdraw(session);
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }
}
