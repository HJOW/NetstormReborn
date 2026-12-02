using System.Reflection;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 실제 세션의 커널 번호와 Form SID를 구별하는 검사다.
namespace Netstorm.Client.Tests;

/// <summary>커서 프로세스 통지와 제거가 같은 실제 Kernel 토큰을 쓰는지 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>원문 사건 전달 인자를 보관하는 실제 Host 부착 프로세스다.</summary>
    private sealed class CursorTokenTestProcess : SquidProcess
    {
        /// <summary>현재 프로세스가 받은 사건들이다.</summary>
        public List<(uint Event, uint Info, uint Value)> Events { get; } = [];
        /// <summary>실제 세 인자를 기록한다.</summary>
        public override void Notify(uint ev, uint info, uint value) => Events.Add((ev, info, value));
    }

    /// <summary>연관 지역 판정은 같은 표면 해시의 현재 값을 읽고 사본이나 빈 지도를 사용하지 않는다.</summary>
    [Fact]
    public void CursorRegionReadsCurrentTerrainHashWithoutCopy()
    {
        var hooks = new CursorPlacementHooks
        {
            Source = _ => 23,
            Region = sid => sid is 23 or 24 ? 7 : 8,
            Walk = (query, visit) => { _ = query; _ = visit(new CursorCanonCell(0, 12, 34)); },
        };
        var (session, _) = CursorDeviceScene(placement: hooks);
        var hash = (RawSquidHash)typeof(HostSession).GetField("_terrainHash", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session)!;
        session.Gameplay.Cursor.Preview = 5; session.Gameplay.Cursor.CostFlags = 0x20;
        hash.MutableEntries(0)[34 * 256 + 12] = 24;
        Assert.Equal(1u, session.CursorPlacement.SourceAllowed());
        hash.MutableEntries(0)[34 * 256 + 12] = 0;
        Assert.Equal(0u, session.CursorPlacement.SourceAllowed());
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }

    /// <summary>커널 토큰의 두 통지와 실제 취소 제거가 Form SID와 무관하며 반납 뒤 거부된다.</summary>
    [Fact]
    public void CursorProcessUsesKernelTokenAcrossNotifyAndCancel()
    {
        var (session, types) = Scene(); int parent = PlacePriest(session, types);
        session.BuildCursorDevices(types, new CursorLifecycleHooks { PrepareCursor = () => { } });
        var process = new CursorTokenTestProcess();
        Assert.Same(process, session.PlayerProcesses.Attach(process, 50, parent, 0x10));
        uint token = session.Kernel.Find(process);
        Assert.NotEqual(0u, token); Assert.NotEqual(token, (uint)process.Form());
        var life = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        var placement = (CursorPlacementHooks)typeof(RawCursorPlacement).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorPlacement)!;
        life.ProcessEvent!(token, 1, 2, 3); placement.ProcessEvent!(token, 4, 5, 6);
        Assert.Equal(new[] { (1u, 2u, 3u), (4u, 5u, 6u) }, process.Events);
        session.Gameplay.Cursor.CursorGump = token;
        session.CancelCursor();
        Assert.Null(session.Kernel.Get(token)); Assert.Equal(0u, session.Gameplay.Cursor.CursorGump);
        session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => life.ProcessEvent!(token, 1, 2, 3));
        session.ReleasePlayerRecordViews();
    }
}
