using System.Buffers.Binary;
using Netstorm.Core.Original;

// 현재 Session의 건설 요청이 같은 장기 헤더를 읽는지 확인한다.
namespace Netstorm.Client.Tests;

/// <summary>로컬 건설 요청의 공유 헤더와 Session 수명이다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>헤더 변경은 다음 패킷에 반영하고 이미 만든 패킷 및 반납 후 상태는 보존한다.</summary>
    [Fact]
    public void LocalConstructionRequestReadsCurrentSharedHeader()
    {
        var (session, _) = Scene(); session.BuildPlayerWorldHooks();
        var header = session.GameAux.ConstructionRequest;
        var request = new ConstructionLocalMessage(100, 10.5f, 20.25f, 0x1234, 7, 3, 11, 12);
        byte[] first = session.WriteWorldConstructionRequest(request);
        Assert.Equal(new byte[] { 1, 0x3e, 25, 0 }, first[..4]); Assert.Equal(100, first[4]); Assert.Equal(10.5f, BinaryPrimitives.ReadSingleLittleEndian(first.AsSpan(5)));
        header.Message = 0x55; header.Protocol = 0x82; header.Length = 0x4321;
        byte[] second = session.WriteWorldConstructionRequest(request);
        Assert.Equal(new byte[] { 2, 0x55, 0x21, 0x43 }, second[..4]); Assert.Equal(new byte[] { 1, 0x3e, 25, 0 }, first[..4]);
        Assert.Same(header, session.GameAux.ConstructionRequest);
        session.ReleasePlayerProcesses(); Assert.Throws<ObjectDisposedException>(() => session.WriteWorldConstructionRequest(request));
        Assert.Equal((ushort)0x4321, header.Length); session.ReleasePlayerRecordViews();
    }
}
