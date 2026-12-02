using Netstorm.Client.Input;
using Netstorm.Client.Host;

// 실제 Session 내려놓기의 설치·선택된 효과·반납 관문을 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 현재 커서 상태를 사용하는 Session 내려놓기다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>잠금·불법 위치의 조기 반환과 실제 판정 호출을 같은 Session에서 보존한다.</summary>
    [Fact]
    public void CursorDropUsesCurrentSessionAndRejectsRetirement()
    {
        int queries = 0; var dropping = new CursorDropHooks { QueryCursor = () => queries++ };
        var (session, _) = CursorDeviceScene(dropEffects: dropping); var drop = session.Gameplay.Cursor;
        drop.LockDepth = 1; session.DropCursor(); Assert.Equal(0, queries);
        drop.LockDepth = 0; drop.Legal = 0; session.DropCursor(); Assert.Equal(1, queries); Assert.Equal(0u, drop.LockDepth);
        session.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(session.DropCursor); session.ReleasePlayerRecordViews();
    }
    /// <summary>실제 Session의 활성 이동 커서가 같은 Drop 본체와 주입한 월드 경계를 순서대로 사용한다.</summary>
    [Fact]
    public void CursorDropMovesCurrentPreviewThroughSession()
    {
        var events = new List<string>(); HostSession? current = null;
        var dropping = new CursorDropHooks
        {
            QueryCursor = () => { events.Add("query"); current!.Gameplay.Cursor.Legal = 1; },
            PrepareCursor = () => events.Add("prepare"), Highlight = _ => events.Add("highlight"), PlayDrop = () => events.Add("sound"),
            PreviewSource = _ => 6, Pop = (sid, _, _, _) => events.Add("pop" + sid), Destroy = (sid, _) => events.Add("destroy" + sid),
            ActivatePreview = n => events.Add("activate" + n), SelectCursor = n => events.Add("cursor" + n), Refresh = (_, _, _) => events.Add("refresh"),
        };
        (current, _) = CursorDeviceScene(dropEffects: dropping); var drop = current.Gameplay.Cursor;
        int preview = current.Pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Client);
        drop.Preview = (uint)preview; drop.InputFlags = 0x80; drop.LockDepth = 0; drop.CostFlags = 0; drop.CursorGump = 0;
        current.DropCursor();
        Assert.Equal(0u, drop.Preview); Assert.Equal(1u, drop.LockDepth);
        Assert.Equal(new[] { "query", "prepare", "prepare", "highlight", "sound", "pop6", "destroy" + preview, "activate0", "cursor1", "refresh", "activate1" }, events);
        current.ReleasePlayerProcesses(); current.ReleasePlayerRecordViews();
    }
}
