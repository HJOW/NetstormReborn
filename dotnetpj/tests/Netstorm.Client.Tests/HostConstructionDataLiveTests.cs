using System.Runtime.Versioning;
using Netstorm.Client.Host;
using Netstorm.Core.Original;

// 실제 건설 진행과 동일 Host/Form의 고정 37h 수신·반납을 검사한다.
namespace Netstorm.Client.Tests;

/// <summary>건설 상태 수신이 같은 실제 진행 부모를 사용하는지 검증한다.</summary>
public sealed partial class HostPriestWorldLiveTests
{
    /// <summary>새 Form을 실제 Host에 붙이고 기존 Form의 현재 필드만 갱신한 뒤 함께 반납한다.</summary>
    [Fact, SupportedOSPlatform("windows")]
    public void NativeConstructionDataUsesActualProgressHostAndLifetime()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var scene = new BurningContext(); HostSession session = scene.Session; int parent = ProgressFactory(scene);
        uint form = (uint)session.Pool.FirstFree(false); Assert.NotEqual(0u, form);
        var source = new ConstructionProcessFields { Start = 2.5, End = 12.75, Additional = 7 }; byte[] packet = new byte[RawConstructionData.MaximumSize];
        ushort length = RawConstructionData.Write(source, packet, form, (uint)parent, true);
        session.ReceiveFixedConstructionPacket(0x004427b0, 0, packet.AsMemory(0, length));
        var process = Assert.IsType<ConstructionProcess>(session.PlayerProcesses.FromForm((int)form));
        Assert.True(process.BelongsTo(session.WorldConstructionProgress)); Assert.Equal(parent, process.Parent()); Assert.Equal(2.5, process.Fields.Start);
        Assert.Equal(12.75, process.Fields.End); Assert.Equal(7, process.Fields.Additional); Assert.Equal(session.WorldConstructionProgressState.Type(), (uint)session.Pool.Slot((int)form)[10]);
        source.End = 15.5; source.Dirty = 4; length = RawConstructionData.Write(source, packet, form, 0, false);
        session.ReceiveFixedConstructionPacket(0x004427b0, 8, packet.AsMemory(0, length));
        Assert.Same(process, session.PlayerProcesses.FromForm((int)form)); Assert.Equal(2.5, process.Fields.Start); Assert.Equal(15.5, process.Fields.End);
        session.ReleaseConstructionWorld(); Assert.Null(session.PlayerProcesses.FromForm((int)form)); Assert.Throws<InvalidOperationException>(() => session.WorldConstructionData);
    }
}
