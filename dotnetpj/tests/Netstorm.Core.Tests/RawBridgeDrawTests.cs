using System.Buffers.Binary;
using Netstorm.Core.Simulation;
using Netstorm.Core.Original;

// 다리 가상 그림의 정확한 표/현재 DWORD와 기본 추가 그림 관문을 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>다른 파생/판본을 일반 그림으로 통과시키지 않는 캡처 계약이다.</summary>
public sealed class RawBridgeDrawTests
{
    /// <summary>같은 슬롯의 현재 signed DWORD를 다시 읽고 다른 가상 표/판본은 거부한다.</summary>
    [Fact]
    public void MainFrameReadsCurrentSignedDwordAndRejectsOtherVtable()
    {
        var pool = new RawSidPool(30000); int sid = pool.Allocate(SidAllocation.Client);
        var draw = new RawBridgeDraw(pool, () => 0);
        BinaryPrimitives.WriteUInt32LittleEndian(pool.AllocatedBytes(sid), RawBridgeDraw.Vtable);
        BinaryPrimitives.WriteInt32LittleEndian(pool.AllocatedBytes(sid)[36..], -1); Assert.Equal(-1, draw.MainFrame(sid));
        BinaryPrimitives.WriteInt32LittleEndian(pool.AllocatedBytes(sid)[36..], 37); Assert.Equal(37, draw.MainFrame(sid));
        BinaryPrimitives.WriteUInt32LittleEndian(pool.AllocatedBytes(sid), 0x501ea0); Assert.Throws<InvalidOperationException>(() => draw.MainFrame(sid));
        Assert.Throws<ArgumentException>(() => new RawBridgeDraw(new(30000, edition: OriginalEdition.Cd1072), () => 0));
    }
    /// <summary>현재0 관문은 잘못된 SID/좌표도 읽지 않으며 개발용 비0은 빈 성공으로 바꾸지 않는다.</summary>
    [Fact]
    public void AdditionalReadsCurrentGateBeforeAnyObjectAccess()
    {
        uint life = 0; var draw = new RawBridgeDraw(new(30000), () => life);
        draw.Additional(int.MaxValue, int.MinValue, int.MaxValue); life = 1;
        Assert.Throws<InvalidOperationException>(() => draw.Additional(int.MaxValue, int.MinValue, int.MaxValue));
    }
}
