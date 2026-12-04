using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 실제 Gun 후처리의 프레임 경계와 현재 Form 사슬 검사 계약을 확인한다.
namespace Netstorm.Core.Tests;

/// <summary>정상 프레임과 진단 복귀·free/void/dead 구분을 독립 입력으로 검증한다.</summary>
public sealed class GunPostPopPrerequisiteTests
{
    /// <summary>음수 절삭/상한과 진단 중 checking 변경 뒤에도 최초 인덱스를 유지한다.</summary>
    [Fact]
    public void GraphUsesFrameIndexAndPreservesNegativeDiagnosticPath()
    {
        var checking = new RawCheckingFlag(0x100u); int diagnostics = 0;
        // 정상 입력은 원문 진단을 선택하지 않는다.
        void Diagnose(string expression, string file, uint line)
        {
            Assert.Equal("0 <= index && index < 20", expression); Assert.EndsWith("Gunanim.cpp", file); Assert.Equal(0x387u, line);
            diagnostics++; checking.Bind(() => 0u);
        }
        Assert.Equal(0u, RawGunAngle.PatchGunGraphFromFrame(-4, checking, Diagnose));
        Assert.Equal(1u, RawGunAngle.PatchGunGraphFromFrame(15, checking, Diagnose));
        Assert.Equal(2u, RawGunAngle.PatchGunGraphFromFrame(45, checking, Diagnose));
        Assert.Equal(3u, RawGunAngle.PatchGunGraphFromFrame(70, checking, Diagnose));
        Assert.Equal(0u, RawGunAngle.PatchGunGraphFromFrame(int.MaxValue, checking, Diagnose));
        Assert.Throws<ArgumentOutOfRangeException>(() => RawGunAngle.PatchGunGraphFromFrame(-5, checking, Diagnose));
        Assert.Equal(1, diagnostics);
    }

    /// <summary>같은 실제 Pool의 부모·Form 현재 바이트를 읽으며 dead는 허용하고 free/void·자산 child·물리 오류는 구별한다.</summary>
    [Fact]
    public void FormsReadCurrentChainAndRejectPhysicalCorruption()
    {
        var pool = new RawSidPool(30000); int parent = pool.Allocate(SidAllocation.Client), child = pool.Allocate(SidAllocation.Client);
        pool.AllocatedBytes(parent)[10] = 70; pool.AllocatedBytes(parent)[11] = 0; pool.AllocatedBytes(child)[10] = 34;
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(parent)[6..], checked((ushort)child));
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(child)[4..], 0);
        pool.AllocatedBytes(child)[11] = 2; Assert.True(RawCheckingDiagnostics.CheckRawObjectForms(pool, parent));
        pool.AllocatedBytes(child)[11] = 4; Assert.False(RawCheckingDiagnostics.CheckRawObjectForms(pool, parent));
        pool.AllocatedBytes(child)[11] = 0; pool.AllocatedBytes(child)[10] = 70;
        Assert.False(RawCheckingDiagnostics.CheckRawObjectForms(pool, parent));
        BinaryPrimitives.WriteUInt16LittleEndian(pool.AllocatedBytes(parent)[6..], ushort.MaxValue);
        Assert.Throws<InvalidOperationException>(() => RawCheckingDiagnostics.CheckRawObjectForms(pool, parent));
    }
}
