using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 같은 장기 보호막 정기가 실제 Native Frame/typed finder·가상 삭제를 실행하는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 본체 정체성·현재 역할/진단·Kernel 분배와 반납 뒤 수명을 검사한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>실제 공장/소유권/Pop을 거쳐 원문 두 정기를 등록한 보호막을 만든다.</summary>
    private static int NativeRegularForcefield(BombStrikeContext scene)
    {
        uint type = scene.Session.GameAux.PriestForcefieldType; int sid = scene.Session.BuildPlayerWorldHooks().Create!(type, 2);
        scene.Session.SetFortObjectOwner(sid, 1); scene.Session.PopWorldObject(sid, 50, 60, 1); return sid;
    }
    /// <summary>실제 사제와 World 없는 분배가 같은 본체를 빌리고 준비는 현재 게임값을 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeForcefieldRegularSharesLongBodyWithoutInitialization()
    {
        using var scene = new BombStrikeContext(); var storage = scene.Surface.Storage; var session = scene.Session; uint random = session.Game.State(), free = session.Pool.FreeCount; byte[] players = session.PlayerRecords.ToArray(); int processes = session.Kernel.Size();
        RawForcefieldRegular body = storage.ForcefieldRegular(); Assert.Same(body, session.PriestWorld.ForcefieldRegularBody); Assert.Same(body, storage.ForcefieldRegular()); Assert.Same(session.Pool, body.Pool);
        Assert.Equal(random, session.Game.State()); Assert.Equal(free, session.Pool.FreeCount); Assert.Equal(players, session.PlayerRecords); Assert.Equal(processes, session.Kernel.Size());
        session.ReleasePlayerRecordViews(); Assert.Same(body, storage.ForcefieldRegular()); Assert.Equal(0f, body.Handle(int.MaxValue, 99, uint.MaxValue, float.NaN)); Assert.False(session.Gameplay.Borrowed());
    }
    /// <summary>실제 Native 정기의 프레임 진행과 현재 사제/지면 TYPE별 단계0/1 조회를 확인한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeForcefieldRegularUsesActualFrameAndCurrentTypedFinder()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); _ = PlacePriest(session, scene.Types, 0, 9); int sid = NativeRegularForcefield(scene);
        var storage = scene.Surface.Storage; RawForcefieldRegular body = storage.ForcefieldRegular(); Assert.Equal(0x507770u, BinaryPrimitives.ReadUInt32LittleEndian(session.Pool.Slot(sid))); Assert.Equal(.01f, storage.HandleDefaultRegular(sid, 2, 0, 7));
        uint type = session.Pool.Slot(sid)[10]; var run = session.WorldFrames[(int)type].Run((byte)'A'); int before = BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(sid)[36..]); Assert.True(run.Count > 1);
        RegularProcess frame = Assert.IsType<RegularProcess>(session.PlayerProcesses.FindEvent(sid, 1)); session.PlayerProcessClock.Now = frame.Time(); frame.RunFrame(); Assert.Equal(1u, frame.Count()); Assert.Equal(before + 1, BinaryPrimitives.ReadInt32LittleEndian(session.Pool.Slot(sid)[36..])); Assert.Equal(.08f, frame.Payload());
        session.GameAux.PriestTypeBox.Value = 97; Assert.Equal(.01f, body.Handle(sid, 2, 0, 0)); session.GameAux.PriestTypeBox.Value = 0x1000009e;
        Assert.Throws<ArgumentOutOfRangeException>(() => body.Handle(sid, 2, 0, 0)); session.GameAux.PriestTypeBox.Value = 158;
        BinaryPrimitives.WriteSingleLittleEndian(session.Pool.AllocatedBytes(sid)[14..], float.PositiveInfinity); Assert.Throws<ArgumentOutOfRangeException>(() => body.Handle(sid, 2, 0, 0)); BinaryPrimitives.WriteSingleLittleEndian(session.Pool.AllocatedBytes(sid)[14..], 50);
    }
    /// <summary>현재 유효한 다른 역할에 대상이 없으면 실제 가상 삭제로 부모/두 정기를 제거한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeForcefieldRegularDeletesActualObjectAndBothKernelProcesses()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; using var runtime = HostMissionRuntime.Create(session, scene.Surface.Storage); _ = PlacePriest(session, scene.Types, 0, 9); int sid = NativeRegularForcefield(scene);
        Assert.Empty(SummonLiveType(session, 70)); session.GameAux.PriestTypeBox.Value = 70;
        Assert.Equal(-1f, scene.Surface.Storage.HandleDefaultRegular(sid, 2, 0, 4)); Assert.NotEqual(0, session.Pool.Slot(sid)[11] & 1); Assert.Null(session.PlayerProcesses.FindEvent(sid, 1)); Assert.Null(session.PlayerProcesses.FindEvent(sid, 2)); session.GameAux.PriestTypeBox.Value = 158;
    }
    /// <summary>미지원 사건은 현재 checking 때만 진단하며 반납 뒤에도 실제 Client 진단의 원 예외를 보존한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeForcefieldRegularUsesCurrentCheckingAndLongDiagnosticAfterRelease()
    {
        using var scene = new BombStrikeContext(); var storage = scene.Surface.Storage; RawForcefieldRegular body = storage.ForcefieldRegular(); var failure = new IOException("실제 장기 보호막 진단"); int calls = 0;
        storage.BindDisplayDiagnostics(new(), (expression, file, line) => { Assert.Equal("0", expression); Assert.Equal(@".\Dais.cpp", file); Assert.Equal(0x479u, line); calls++; throw failure; });
        scene.Session.Gameplay.AiDebug.Checking.Value = 0; Assert.Equal(0f, body.Handle(int.MaxValue, 99, 0, 0)); scene.Session.ReleasePlayerRecordViews(); scene.Session.Gameplay.AiDebug.Checking.Value = 1;
        Assert.Same(failure, Assert.Throws<IOException>(() => storage.ForcefieldRegular().Handle(int.MaxValue, 99, 0, 0))); Assert.Equal(1, calls); scene.Session.Gameplay.AiDebug.Checking.Value = 0;
    }
}
