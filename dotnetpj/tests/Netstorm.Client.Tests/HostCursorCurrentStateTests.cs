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
}
