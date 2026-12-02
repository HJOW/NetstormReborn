using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 현재 Session의 반환 조각·옵션·타이머 연결을 같은 실제 풀에서 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>커서 반환의 현재 Session 장치와 수명 검사다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>같은 부모에 조각을 만들고 현재 전투 옵션으로 실제 Regular를 부착한다.</summary>
    [Fact]
    public void CursorReturnUsesSessionContentAndRegular()
    {
        uint keep = 0; var effects = new CursorReturnPieceHooks { ProductTimers = () => keep };
        var (session, _) = CursorDeviceScene(returnEffects: effects); var forms = new RawSquidForms(session.Pool);
        int parent = forms.Create(1, SidAllocation.Client); session.Gameplay.Cursor.Type = 100; session.BattleOptions[2] = 2; session.OwnerMode.Fort = false;
        session.PlayerProcessClock.Now = 12.5; session.ReturnCursorPiece(8, (uint)parent, 3);
        int form = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException()).Find(parent, 6); Assert.True(form > 0);
        ReadOnlySpan<byte> raw = session.Pool.Slot(form); Assert.Equal(100, BinaryPrimitives.ReadUInt16LittleEndian(raw[18..])); Assert.Equal(0x108, BinaryPrimitives.ReadUInt16LittleEndian(raw[20..])); Assert.Equal(2, raw[30]);
        var regular = session.PlayerProcesses.FindEvent(form, 0); Assert.NotNull(regular); Assert.Equal(1f, regular.Payload()); Assert.Equal(12.5, regular.Time());
        keep = 1; session.Gameplay.Cursor.Type = 101; session.ReturnCursorPiece(8, (uint)parent, 1);
        int second = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException()).Find(parent, 6); Assert.True(second > 0);
        Assert.Equal(101, BinaryPrimitives.ReadUInt16LittleEndian(session.Pool.Slot(second)[18..])); Assert.Null(session.PlayerProcesses.FindEvent(second, 0));
        // 같은 본체가 다음 호출에서 바뀐 Fort 및 전투 속도 옵션을 읽는다.
        keep = 0; session.OwnerMode.Fort = true; session.Gameplay.Cursor.Type = 102; session.ReturnCursorPiece(8, (uint)parent, 1);
        int fortForm = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException()).Find(parent, 6);
        Assert.Equal(0x38d1b717u, BitConverter.SingleToUInt32Bits(Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(fortForm, 0)).Payload()));
        session.OwnerMode.Fort = false; session.BattleOptions[2] = 1; session.Gameplay.Cursor.Type = 103; session.ReturnCursorPiece(8, (uint)parent, 1);
        int mediumForm = new RawContainedLookup(session.Pool, (_, _) => throw new InvalidOperationException()).Find(parent, 6);
        Assert.Equal(5f, Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(mediumForm, 0)).Payload());
        session.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(() => session.ReturnCursorPiece(8, (uint)parent, 1)); session.ReleasePlayerRecordViews();
    }
    /// <summary>정기 예약과 부착 중 하나만 제공하면 커서 설치 전에 거부한다.</summary>
    [Fact]
    public void CursorReturnRequiresPairedTimerHooksBeforeInstallation()
    {
        var (session, types) = Scene(); session.BuildPlayerWorldHooks();
        var partial = new CursorReturnPieceHooks { AllocateTimer = _ => true };
        Assert.Throws<ArgumentException>(() => session.BuildCursorDevices(types, returnEffects: partial));
        session.BuildCursorDevices(types); Assert.NotNull(session.CursorLifecycle);
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }
}
