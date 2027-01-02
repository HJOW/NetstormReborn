using System.Buffers.Binary;

// 한 원격 구역의 마커 생성·기존 등록 해제·투영·이름표 분배를 수행한다.
namespace Netstorm.Client;

/// <summary>현재 원격 구역 한 개의 링·화면 상태다.</summary>
public sealed class NativeMetaSceneMarkerGlobals
{
    /// <summary>같은 메타 투영과 현재 CS다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>부모가 선택한 현재 표시 뷰다.</summary>
    public required MetaProjectionView View { get; init; }
    /// <summary>현재 구역 인덱스다.</summary>
    public required uint Index { get; init; }
    /// <summary>현재 링 슬롯과 정원이다.</summary>
    public required int Slot { get; init; }
    /// <summary>현재 링의 정원이다.</summary>
    public required int Capacity { get; init; }
    /// <summary>현재 링의 반경이다.</summary>
    public required double Radius { get; init; }
    /// <summary>현재 링의 가로 중심이다.</summary>
    public required float OriginX { get; init; }
    /// <summary>현재 링의 세로 중심이다.</summary>
    public required float OriginY { get; init; }
    /// <summary>현재 화면 플래그다.</summary>
    public required Func<uint> ScreenFlags { get; init; }
    /// <summary>현재 구역 표식 TYPE이다.</summary>
    public required Func<uint> GlyphType { get; init; }
}

/// <summary>선택된 실제 마커·프레임·이름표 장치다.</summary>
public sealed class NativeMetaSceneMarkerHooks
{
    /// <summary>현재 TYPE과 flags로 표식 객체를 생성한다.</summary>
    public Func<uint, uint, uint>? Create { get; init; }
    /// <summary>생성된 객체의 현재 프레임 개수다.</summary>
    public Func<uint, uint>? FrameCount { get; init; }
    /// <summary>원본 난수로 프레임 번호를 선택한다.</summary>
    public Func<uint, uint>? SelectFrame { get; init; }
    /// <summary>현재 SID의 실제 객체 물리다.</summary>
    public Func<uint, Memory<byte>>? Raw { get; init; }
    /// <summary>기존 마커의 등록을 해제한다.</summary>
    public Action<uint, uint>? Unpop { get; init; }
    /// <summary>현재 마커의 구역 인덱스를 기록한다.</summary>
    public Action<uint, uint>? SetKind { get; init; }
    /// <summary>현재 투영 위치에 마커를 놓는다.</summary>
    public Action<uint, float, float, uint>? Move { get; init; }
    /// <summary>화면에 보이는 마커의 통계·설명·번호 이름표를 처리한다.</summary>
    public Action<Memory<byte>, uint>? Labels { get; init; }
}

/// <summary>0047dd60의 선택된 원격 구역 한 개를 처리한다.</summary>
public static class NativeMetaSceneMarker
{
    /// <summary>도달한 실제 장치만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("메타 구역 마커의 실제 장치 미연결");
    /// <summary>현재 기록의 비정렬 DWORD를 읽는다.</summary>
    private static uint Read(Memory<byte> bytes, int at) => BinaryPrimitives.ReadUInt32LittleEndian(bytes.Span.Slice(at, 4));
    /// <summary>현재 기록에 비정렬 DWORD를 쓴다.</summary>
    private static void Put(Memory<byte> bytes, int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.Span.Slice(at, 4), value);

    /// <summary>선택된 구역의 마커를 생성 또는 재사용해 현재 링에 투영한다.</summary>
    public static void Apply(Memory<byte> record, NativeMetaSceneMarkerGlobals globals, NativeMetaSceneMarkerHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        uint old = Read(record, 0x4c), sid = old;
        if (old == 0)
        {
            sid = Need(hooks.Create)(globals.GlyphType(), 2);
            Put(record, 0x4c, sid); Put(record, 0x50, 0); Put(record, 0x54, 0); Put(record, 0x58, 0);
            uint count = Need(hooks.FrameCount)(sid);
            Memory<byte> created = Need(hooks.Raw)(sid);
            Put(created, 0x24, Need(hooks.SelectFrame)(count));
        }
        Memory<byte> raw = Need(hooks.Raw)(sid);
        if (old != 0) Need(hooks.Unpop)(sid, 0);
        Need(hooks.SetKind)(sid, globals.Index);
        uint flags = globals.ScreenFlags();
        var position = NativeMetaScenePosition.Compute(globals.Capacity, globals.Slot, globals.Radius, globals.OriginX, globals.OriginY);
        Put(record, 0x88, BitConverter.SingleToUInt32Bits(position.X));
        Put(record, 0x8c, BitConverter.SingleToUInt32Bits(position.Y));
        var projected = NativeMetaProjection.ProjectObject(raw, globals.Challenge.Projection, globals.View, flags, position.X, position.Y, (flags & 0x10) != 0 ? 4.0f : 0.0f, true);
        Need(hooks.Move)(sid, projected.X, projected.Y, 0);
        if (projected.Clipped == 0) Need(hooks.Labels)(record, sid);
    }
}
