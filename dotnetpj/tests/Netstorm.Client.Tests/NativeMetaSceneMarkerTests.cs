using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Display;

// 메타 구역 마커의 생성·재사용과 부분 효과를 검증한다.
namespace Netstorm.Client.Tests;

/// <summary>원격 구역 한 개의 마커 표시 검사다.</summary>
public sealed class NativeMetaSceneMarkerTests
{
    /// <summary>표식 TYPE·프레임·현재 플래그와 투영 후 이름표 호출 순서를 검증한다.</summary>
    [Fact]
    public void CreatesAndProjectsCurrentMarker()
    {
        var challenge = new ClientChallengeGlobals();
        challenge.Projection.Camera.Sine = 0;
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        var view = new MetaProjectionView(renderer, new(0, 0, 640, 480), 1024, 768);
        byte[] record = new byte[144], raw = new byte[50];
        record[0x50] = record[0x54] = record[0x58] = 0xff;
        uint flags = 0; var events = new List<string>();
        var globals = new NativeMetaSceneMarkerGlobals
        {
            Challenge = challenge, View = view, Index = 6, Slot = 1, Capacity = 2, Radius = 22, OriginX = 0, OriginY = 0,
            GlyphType = () => { events.Add("type"); return 161; }, ScreenFlags = () => { events.Add("flags"); return flags; },
        };
        var hooks = new NativeMetaSceneMarkerHooks
        {
            Create = (type, value) => { events.Add($"create:{type}:{value}"); return 42; },
            FrameCount = sid => { events.Add($"count:{sid}"); return 3; },
            Raw = sid => { events.Add($"raw:{sid}"); return raw; },
            SelectFrame = count => { events.Add($"frame:{count}"); return 2; },
            SetKind = (sid, index) => { events.Add($"kind:{sid}:{index}"); flags = 16; },
            Move = (sid, _, _, value) => events.Add($"move:{sid}:{value}"),
            Labels = (_, sid) => events.Add($"labels:{sid}"),
        };
        NativeMetaSceneMarker.Apply(record, globals, hooks);
        Assert.Equal(42u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x4c, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x50, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x54, 4)));
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x58, 4)));
        Assert.Equal(2u, BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(0x24, 4)));
        var point = NativeMetaScenePosition.Compute(2, 1, 22, 0, 0);
        Assert.Equal(BitConverter.SingleToUInt32Bits(point.X), BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x88, 4)));
        Assert.Equal(BitConverter.SingleToUInt32Bits(point.Y), BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x8c, 4)));
        Assert.Equal(new[] { "type", "create:161:2", "count:42", "raw:42", "frame:3", "raw:42", "kind:42:6", "flags", "move:42:0", "labels:42" }, events);
    }

    /// <summary>기존 마커의 등록 해제 실패 시 뒤의 구역 좌표와 장치를 건드리지 않는다.</summary>
    [Fact]
    public void ExistingMarkerKeepsFailurePrefix()
    {
        byte[] record = new byte[144], raw = new byte[50];
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x4c, 4), 15);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x88, 4), 0x12345678);
        var globals = new NativeMetaSceneMarkerGlobals
        {
            Challenge = new ClientChallengeGlobals(), View = default, Index = 2, Slot = 0, Capacity = 1,
            Radius = 22, OriginX = 0, OriginY = 0, GlyphType = () => throw new InvalidOperationException(), ScreenFlags = () => throw new InvalidOperationException(),
        };
        var hooks = new NativeMetaSceneMarkerHooks { Raw = _ => raw, Unpop = (_, _) => throw new InvalidOperationException("해제 실패") };
        Assert.Throws<InvalidOperationException>(() => NativeMetaSceneMarker.Apply(record, globals, hooks));
        Assert.Equal(15u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x4c, 4)));
        Assert.Equal(0x12345678u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x88, 4)));
    }

    /// <summary>기존 마커를 다시 놓고 투영이 잘리면 이름표를 호출하지 않는다.</summary>
    [Fact]
    public void ReusesMarkerAndSkipsClippedLabels()
    {
        var challenge = new ClientChallengeGlobals(); challenge.Projection.Camera.Sine = 1;
        var renderer = new RawCameraViewState(); RawCameraView.Initialize(renderer);
        byte[] record = new byte[144], raw = new byte[50];
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x4c, 4), 15);
        BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(0x50, 4), 99);
        var globals = new NativeMetaSceneMarkerGlobals
        {
            Challenge = challenge, View = new(renderer, new(0, 0, 640, 480), 1024, 768), Index = 2,
            Slot = 0, Capacity = 1, Radius = 22, OriginX = 0, OriginY = 0,
            GlyphType = () => throw new InvalidOperationException("TYPE 조회 금지"), ScreenFlags = () => 16,
        };
        var events = new List<string>();
        var hooks = new NativeMetaSceneMarkerHooks
        {
            Raw = sid => { events.Add($"raw:{sid}"); return raw; },
            Unpop = (sid, _) => events.Add($"unpop:{sid}"), SetKind = (sid, index) => events.Add($"kind:{sid}:{index}"),
            Move = (sid, _, _, _) => events.Add($"move:{sid}"), Labels = (_, _) => throw new InvalidOperationException("잘린 이름표 금지"),
        };
        NativeMetaSceneMarker.Apply(record, globals, hooks);
        Assert.Equal(99u, BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(0x50, 4)));
        Assert.Equal(new[] { "raw:15", "unpop:15", "kind:15:2", "move:15" }, events);
    }
}
