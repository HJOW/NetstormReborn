using System.Buffers.Binary;
using System.Reflection;
using Netstorm.Client.Host;
using Netstorm.Client.Input;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 커서 복귀가 원본의 Form과 일반 월드 가상 경로를 고르는지 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>커서 내용물 통지·분리·복귀의 실제 경로와 반납 관문을 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>Form 분리는 실제 공장의 현재 분리 장치로 가고 복귀는 Void 상태를 해제한다.</summary>
    [Fact]
    public void CursorRestoresFormAndNotifiesItsActualParent()
    {
        var (session, _) = CursorDeviceScene();
        session.Gameplay.Authority.Server = false;
        var forms = new RawSquidForms(session.Pool);
        int parent = forms.Create(1, SidAllocation.Client), form = forms.Create(2, SidAllocation.Client);
        BinaryPrimitives.WriteUInt16LittleEndian(session.Pool.AllocatedBytes(form)[16..], checked((ushort)parent));
        var factory = (RawSquidFactory)typeof(HostSession).GetField("_fortFactory", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session)!;
        var detached = new List<int>(); factory.BindFormDetach(detached.Add);
        var hooks = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        // 새 Form은 Void이므로 실제 복귀로 등록한 뒤 부모의 빈 가상 통지를 보낸다.
        Assert.NotEqual(0, session.Pool.Slot(form)[RawSidPool.StateOffset] & RawSidPool.VoidBit);
        hooks.Unpop!(form, 0);
        hooks.SourceNotice!(parent, form, 4);
        hooks.Detach!(form, 0); Assert.Equal(new[] { form }, detached);
        Assert.NotEqual(0, session.Pool.Slot(form)[RawSidPool.StateOffset] & RawSidPool.VoidBit);
        hooks.Unpop!(form, 0);
        Assert.Equal(0, session.Pool.Slot(form)[RawSidPool.StateOffset] & RawSidPool.VoidBit);
        session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => hooks.SourceNotice!(parent, form, 4));
        Assert.Throws<ObjectDisposedException>(() => hooks.Detach!(form, 0));
        Assert.Throws<ObjectDisposedException>(() => hooks.Unpop!(form, 0));
        session.ReleasePlayerRecordViews();
    }

    /// <summary>월드 객체는 현재 좌표를 유지하며 실제 Unpop 뒤 다시 Pop된다.</summary>
    [Fact]
    public void CursorRestoresWorldObjectAtItsCurrentPosition()
    {
        var (session, types) = Scene(); int priest = PlacePriest(session, types);
        session.BuildCursorDevices(types);
        var hooks = (CursorLifecycleHooks)typeof(RawCursorLifecycle).GetField("_hooks", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(session.CursorLifecycle)!;
        uint x = BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(priest)[14..]);
        uint y = BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(priest)[18..]);
        hooks.Detach!(priest, 0);
        Assert.NotEqual(0, session.Pool.Slot(priest)[RawSidPool.StateOffset] & RawSidPool.VoidBit);
        hooks.Unpop!(priest, 0);
        Assert.Equal(0, session.Pool.Slot(priest)[RawSidPool.StateOffset] & RawSidPool.VoidBit);
        Assert.Equal(x, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(priest)[14..]));
        Assert.Equal(y, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(priest)[18..]));
        session.ReleasePlayerProcesses(); session.ReleasePlayerRecordViews();
    }
}
