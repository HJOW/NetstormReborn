using System.Buffers.Binary;
using System.Runtime.Versioning;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Session의 로컬 건설과 원문 요청 송신 경계를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>같은 현재 지형·공장·배치기·연결을 빌린다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>현재 장치가 준비되지 않으면 실제 커서 미리보기를 변경하지 않는다.</summary>
    [Fact]
    public void LocalCursorConstructionRequiresCurrentWorld()
    {
        var (session, _) = CursorDeviceScene(); int preview = session.Pool.Allocate(SidAllocation.Client); byte[] before = session.Pool.Slot(preview).ToArray();
        Assert.Throws<InvalidOperationException>(() => session.PlaceCursorLocal(new(preview, 50, 60, 0, 0)));
        Assert.Equal(before, session.Pool.Slot(preview).ToArray()); session.ReleasePlayerProcesses();
        Assert.Throws<ObjectDisposedException>(() => session.PlaceCursorLocal(new(preview, 50, 60, 0, 0))); session.ReleasePlayerRecordViews();
    }
    /// <summary>같은 실제 풀에서 미리보기를 예측 배치하고 공유 헤더를 가진 서버 요청을 보낸다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void LocalCursorConstructionUsesActualWorldAndRequest()
    {
        using var scene = new BombStrikeContext(); var session = scene.Session; var owner = PrepareCarrierDropPoint(scene);
        session.BuildConstructionFailureWorldDevices(owner);
        session.BuildConstructionPlaceWorldDevices(owner, new() { SendMoney = (_, _) => throw new InvalidOperationException(), Format = (_, _) => throw new InvalidOperationException(), TellOthers = (_, _) => throw new InvalidOperationException(), TellPlayer = (_, _) => throw new InvalidOperationException(), Tell = _ => throw new InvalidOperationException(), SendReject = (_, _) => throw new InvalidOperationException() });
        var sent = new List<(uint Destination, byte[] Packet)>();
        session.BuildCursorDevices(scene.Types, constructionSend: (destination, packet) => sent.Add((destination, packet)));
        int parent = new RawSquidForms(session.Pool).Create(1, SidAllocation.Client); int preview = session.WorldContentCreate.Create(parent, 100, 0, 0x20, 0x10, 2);
        session.Gameplay.Cursor.LocalPlayer = 1; session.GameAux.ConstructionRequest.Message = 0x4d; session.GameAux.ConstructionRequest.Protocol = 0x82;
        session.PlaceCursorLocal(new(preview, 50, 60, 0, 0));
        var sentPacket = Assert.Single(sent); Assert.Equal(9u, sentPacket.Destination); Assert.Equal(25, sentPacket.Packet.Length);
        Assert.Equal(new byte[] { 2, 0x4d, 25, 0 }, sentPacket.Packet[..4]); Assert.Equal(100, sentPacket.Packet[4]);
        Assert.Equal(50f, BinaryPrimitives.ReadSingleLittleEndian(sentPacket.Packet.AsSpan(5))); Assert.Equal(60f, BinaryPrimitives.ReadSingleLittleEndian(sentPacket.Packet.AsSpan(9)));
        Assert.NotEqual(0, session.Pool.Slot(preview)[11] & RawSidPool.FreeBit);
    }
}
