using System.Buffers.Binary;
using Netstorm.Core.Original;

// 메타 장면의 선행 갱신과 현재 구역 두 링 및 후행 카메라 예약을 조립한다.
namespace Netstorm.Client;

/// <summary>메타 장면이 현재 위치에서 읽는 실제 CS·화면·구역 전역이다.</summary>
public sealed class NativeMetaSceneGlobals
{
    /// <summary>같은 장기 CS·배치·투영이다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>현재 51개 구역 기록이다.</summary>
    public required Memory<byte> Zones { get; init; }
    /// <summary>부모가 선택한 현재 화면 뷰다.</summary>
    public required MetaProjectionView View { get; init; }
    /// <summary>현재 배치 모드다.</summary>
    public required Func<uint> GeometryMode { get; init; }
    /// <summary>현재 화면 플래그다.</summary>
    public required Func<uint> ScreenFlags { get; init; }
    /// <summary>현재 표식 TYPE이다.</summary>
    public required Func<uint> GlyphType { get; init; }
    /// <summary>현재 자기 구역 번호다.</summary>
    public required Func<uint> Zone { get; init; }
    /// <summary>고정 링의 현재 카메라 목표 제한이다.</summary>
    public required Func<(int X, int Y)> Target { get; init; }
    /// <summary>후행 카메라 초기화의 같은 예약 슬롯이다.</summary>
    public required UIntBox Pending { get; init; }
}

/// <summary>전체 장면이 순서대로 선택하는 실제 선행·마커·이름표 장치다.</summary>
public sealed class NativeMetaSceneHooks
{
    /// <summary>현재 Client의 선행 갱신을 실행한다.</summary>
    public Func<MetaScenePreparation?>? Prepare { get; init; }
    /// <summary>선택된 구역 마커의 실제 하위 장치다.</summary>
    public required NativeMetaSceneMarkerHooks Marker { get; init; }
    /// <summary>보이는 마커의 세 이름표를 현재 색으로 작성한다.</summary>
    public Action<Memory<byte>, uint, MetaScenePreparation>? Labels { get; init; }
    /// <summary>원본 링 범위 진단이다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
    /// <summary>남은 카메라 초기화 예약을 실행한다.</summary>
    public Action? ResetCamera { get; init; }
}

/// <summary>0047dd60의 선행·두 링·구역·카메라 예약을 원본 순서로 실행한다.</summary>
public static class NativeMetaScene
{
    /// <summary>도달한 실제 하위 장치만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("메타 장면의 실제 장치 미연결");
    /// <summary>현재 구역의 비정렬 상태 DWORD를 읽는다.</summary>
    private static uint State(Memory<byte> record) => BinaryPrimitives.ReadUInt32LittleEndian(record.Span[..4]);

    /// <summary>선행 갱신 뒤 현재 양수 원격 구역을 두 링에 배치하고 마지막 예약을 소비한다.</summary>
    public static void Build(NativeMetaSceneGlobals globals, NativeMetaSceneHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        MetaScenePreparation? prepared = Need(hooks.Prepare)();
        if (prepared is not { } context) return;
        uint mode = globals.GeometryMode();
        (int x, int y) = mode == 0 ? globals.Target() : (0, 0);
        MetaSceneRings rings = NativeMetaSceneLayout.Compute(globals.Challenge.Geometry, mode, globals.ScreenFlags(), x, y,
            globals.View.Width, globals.View.Height, context.GlyphExtent, context.RemoteCount);
        int ring = 0, slot = 0;
        // 원본은 현재 기록 1부터 50까지 각 상태와 자기 구역을 다시 읽는다.
        for (int index = 1; index < 51; index++)
        {
            Memory<byte> record = globals.Zones.Slice(index * 144, 144);
            uint zone = State(record);
            if (unchecked((int)zone) <= 0 || zone == globals.Zone()) continue;
            if (ring >= 2)
            {
                Need(hooks.Assertion)("rIndex < CL_NUM_ZONE_RINGS", ".\\Metadisplay.cpp", 0x681);
                throw new ArgumentOutOfRangeException(nameof(globals), "메타 구역 두 링의 실제 범위");
            }
            int capacity = ring == 0 ? rings.FirstCount : rings.SecondCount;
            double radius = ring == 0 ? rings.FirstRadius : rings.SecondRadius;
            var marker = new NativeMetaSceneMarkerGlobals
            {
                Challenge = globals.Challenge, View = globals.View, Index = (uint)index,
                Slot = slot, Capacity = capacity, Radius = radius, OriginX = rings.OriginX, OriginY = rings.OriginY,
                ScreenFlags = globals.ScreenFlags, GlyphType = globals.GlyphType,
            };
            var source = hooks.Marker;
            var selected = new NativeMetaSceneMarkerHooks
            {
                Create = source.Create, FrameCount = source.FrameCount, SelectFrame = source.SelectFrame, Raw = source.Raw,
                Unpop = source.Unpop, SetKind = source.SetKind, Move = source.Move,
                Labels = (current, sid) => Need(hooks.Labels)(current, sid, context),
            };
            NativeMetaSceneMarker.Apply(record, marker, selected);
            slot++;
            if (slot >= capacity) { ring++; slot = 0; }
        }
        if (globals.Pending.Value != 0)
        {
            Need(hooks.ResetCamera)();
            globals.Pending.Value = 0;
        }
    }
}
