using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Core.Original;

// 메타 장면 생성의 선행 효과와 현재 구역 재조회를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>메타 장면 생성 선행 단계 검사다.</summary>
public sealed class NativeMetaScenePreparationTests
{
    /// <summary>한 구역의 상태와 기존 마커만 변경한다.</summary>
    private static void SetZone(byte[] zones, int index, int state, uint sid)
    {
        Span<byte> record = zones.AsSpan(index * RawMetaZoneCleanup.Stride, RawMetaZoneCleanup.Stride);
        BinaryPrimitives.WriteInt32LittleEndian(record, state);
        BinaryPrimitives.WriteUInt32LittleEndian(record[0x4c..], sid);
    }

    /// <summary>분모·마커 제거·참가자·전투·색·크기 순서와 현재 구역 수를 확인한다.</summary>
    [Fact]
    public void PreparationReadsCurrentEffectsInNativeOrder()
    {
        byte[] zones = new byte[RawMetaZoneCleanup.Bytes];
        SetZone(zones, 0, 1, 17);
        SetZone(zones, 1, 1, 0);
        SetZone(zones, 2, -1, 0);
        SetZone(zones, 50, 1, 19);
        var challenge = new ClientChallengeGlobals();
        var events = new List<string>();
        var globals = new NativeMetaScenePreparationGlobals
        {
            Challenge = challenge, Zones = zones, PlayerKnown = () => 1,
            GlyphType = () => { events.Add("type"); return 161; },
            White = () => { events.Add("white"); return 7; },
            Green = () => { events.Add("green"); return 2; },
            Black = () => { events.Add("black"); return 0; },
        };
        var hooks = new NativeMetaScenePreparationHooks
        {
            Denominator = value => events.Add($"denominator:{value}"),
            Destroy = (sid, flags) => { Assert.Equal(0u, flags); events.Add($"destroy:{sid}"); },
            Participant = (index, mask) =>
            {
                Assert.Equal(0xff, mask);
                events.Add($"participant:{index}");
                if (index == 39) SetZone(zones, 2, 4, 0);
            },
            Battle = index => { events.Add($"battle:{index}"); if (index == 9) SetZone(zones, 3, 2, 0); },
            GlyphExtent = type => { Assert.Equal(161u, type); events.Add("extent"); return 5; },
        };
        MetaScenePreparation? result = NativeMetaScenePreparation.Prepare(globals, hooks);
        Assert.Equal(new MetaScenePreparation(3, 7, 2, 0, 5), result);
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(zones.AsSpan(0x4c, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(zones.AsSpan(50 * 144 + 0x4c, 4)));
        Assert.StartsWith("denominator:", events[0]);
        Assert.Equal(new[] { "destroy:17", "destroy:19" }, events.Skip(1).Take(2));
        Assert.Equal(Enumerable.Range(1, 39).Select(i => $"participant:{i}"), events.Skip(3).Take(39));
        Assert.Equal(Enumerable.Range(1, 9).Select(i => $"battle:{i}"), events.Skip(42).Take(9));
        Assert.Equal(new[] { "white", "green", "black", "type", "extent" }, events.Skip(51));
    }

    /// <summary>진입 관문과 삭제 실패에서 나중 장치나 구역을 건드리지 않는다.</summary>
    [Fact]
    public void PreservesEarlyReturnAndFailedDestroyPrefix()
    {
        byte[] zones = new byte[RawMetaZoneCleanup.Bytes];
        SetZone(zones, 0, 1, 17);
        SetZone(zones, 1, 1, 19);
        uint known = 0;
        var globals = new NativeMetaScenePreparationGlobals
        {
            Challenge = new ClientChallengeGlobals(), Zones = zones, PlayerKnown = () => known,
            GlyphType = () => throw new InvalidOperationException(), White = () => throw new InvalidOperationException(),
            Green = () => throw new InvalidOperationException(), Black = () => throw new InvalidOperationException(),
        };
        Assert.Null(NativeMetaScenePreparation.Prepare(globals, new()));
        known = 1;
        var hooks = new NativeMetaScenePreparationHooks
        {
            Denominator = _ => { },
            Destroy = (sid, _) => { if (sid == 19) throw new InvalidOperationException("선택 삭제 실패"); },
        };
        Assert.Throws<InvalidOperationException>(() => NativeMetaScenePreparation.Prepare(globals, hooks));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(zones.AsSpan(0x4c, 4)));
        Assert.Equal(19u, BinaryPrimitives.ReadUInt32LittleEndian(zones.AsSpan(144 + 0x4c, 4)));
    }
}
