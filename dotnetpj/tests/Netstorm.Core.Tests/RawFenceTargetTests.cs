using System.Buffers.Binary;
using Netstorm.Core.Original;

// PATCH 배리어 교차·포구 계산의 작은 실제 Pool/TYPE 계약을 검사한다.
namespace Netstorm.Core.Tests;

/// <summary>RawFenceTarget의 실제 교차점·포구·경계 계산을 확인한다.</summary>
/// <remarks>2026-12-18 2.271에서 R4-2b 제품 투사체 목적지 훅에 결선한 Core 이식을 검사하려고 추가했다.</remarks>
public sealed class RawFenceTargetTests
{
    /// <summary>원문 선분 교차 규칙을 다른 두 사선과 평행 사선에서 확인한다.</summary>
    [Fact]
    public void IntersectionMatchesOriginalInteriorAndParallelRules()
    {
        Assert.Equal(new[] { 2f, 3f }, RawFenceTarget.Intersection([1f, 1f], [3f, 5f], [1f, 5f], [3f, 1f]));
        Assert.Equal(new[] { -10000f, -10000f }, RawFenceTarget.Intersection([5f, 6f], [7f, 8f], [1f, 2f], [3f, 4f]));
    }

    /// <summary>현재 SHP 포구 WORD와 TYPE 핫스폿·픽셀 배율로 포구 좌표를 계산한다.</summary>
    [Fact]
    public void MuzzleUsesCurrentShapeOffsetHotspotAndScale()
    {
        var pool = new RawSidPool(24000); OriginalTypeRecord[] types = Enumerable.Range(0, 188).Select(_ => new OriginalTypeRecord()).ToArray();
        types[71].HotspotX = 3; types[71].HotspotY = 4; SquidDisplayShape[] shapes = types.Select(_ => new SquidDisplayShape()).ToArray();
        ProjectileGeometryType[] geometry = types.Select(_ => new ProjectileGeometryType()).ToArray();
        geometry[71].ShotOffsets = [(5, -2), (7, 1)]; var hash = new RawSquidHash();
        var targeting = new GunTargetState { ScaleX = 16, ScaleY = 11 };
        var target = new RawGunTarget(pool, hash, types, types.Select(_ => new GunTargetType()).ToArray(), shapes, targeting);
        var fence = new RawFenceTarget(pool, hash, types, geometry, target, targeting, new GunProcessState());
        int sid = pool.Allocate(Netstorm.Core.Simulation.SidAllocation.Server); Span<byte> raw = pool.AllocatedBytes(sid); raw.Clear();
        raw[10] = 71; BinaryPrimitives.WriteSingleLittleEndian(raw[14..], 50); BinaryPrimitives.WriteSingleLittleEndian(raw[18..], 60);
        BinaryPrimitives.WriteInt32LittleEndian(raw[36..], 1);
        float[] point = fence.Muzzle((ushort)sid);
        Assert.Equal((float)((double)7 / 16 + 50 - (double)3 / 16), point[0]);
        Assert.Equal((float)((double)1 / 11 + 60 - (double)4 / 11), point[1]);
    }
}
