using System.Buffers.Binary;

// 메타 장면의 마커 배치에 앞서는 원본 전역 갱신을 순서대로 수행한다.
namespace Netstorm.Client;

/// <summary>메타 장면 선행 단계가 현재 위치에서 읽는 공유 전역이다.</summary>
public sealed class NativeMetaScenePreparationGlobals
{
    /// <summary>같은 장기 CS와 투영 소유자다.</summary>
    public required ClientChallengeGlobals Challenge { get; init; }
    /// <summary>현재 51개 구역의 실제 기록이다.</summary>
    public required Memory<byte> Zones { get; init; }
    /// <summary>현재 PlayerKnown 값이다.</summary>
    public required Func<uint> PlayerKnown { get; init; }
    /// <summary>현재 표식 TYPE이다.</summary>
    public required Func<uint> GlyphType { get; init; }
    /// <summary>현재 검은색 팔레트 값이다.</summary>
    public required Func<uint> Black { get; init; }
    /// <summary>현재 흰색 팔레트 값이다.</summary>
    public required Func<uint> White { get; init; }
    /// <summary>현재 녹색 팔레트 값이다.</summary>
    public required Func<uint> Green { get; init; }
}

/// <summary>메타 장면 선행 단계가 도달한 위치에서만 요구하는 장치다.</summary>
public sealed class NativeMetaScenePreparationHooks
{
    /// <summary>현재 카메라의 배경 분모를 적용한다.</summary>
    public Action<int>? Denominator { get; init; }
    /// <summary>기존 구역 마커를 실제로 삭제한다.</summary>
    public Action<uint, uint>? Destroy { get; init; }
    /// <summary>현재 참가자 표시를 지정 마스크로 갱신한다.</summary>
    public Action<uint, byte>? Participant { get; init; }
    /// <summary>현재 전투 표시를 갱신한다.</summary>
    public Action<uint>? Battle { get; init; }
    /// <summary>현재 TYPE의 표식 간격을 실제 SHP에서 얻는다.</summary>
    public Func<uint, int>? GlyphExtent { get; init; }
}

/// <summary>마커 생성 직전에 선택한 구역 수·색·표식 간격이다.</summary>
/// <param name="RemoteCount">양수 구역 수에서 자기 구역 한 개를 뺀 값이다.</param>
/// <param name="White">통계와 설명에 쓸 흰색이다.</param>
/// <param name="Green">구역 번호에 쓸 녹색이다.</param>
/// <param name="Black">글자 배경에 쓸 검은색이다.</param>
/// <param name="GlyphExtent">표식의 현재 픽셀 간격이다.</param>
public readonly record struct MetaScenePreparation(int RemoteCount, uint White, uint Green, uint Black, int GlyphExtent);

/// <summary>0047dd60의 참가자·전투·구역 배치 선행 부분이다.</summary>
public static class NativeMetaScenePreparation
{
    /// <summary>실제로 도달한 장치만 요구한다.</summary>
    private static T Need<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("메타 장면 선행의 실제 장치 미연결");

    /// <summary>현재 구역의 상태 DWORD를 부호 있는 값으로 읽는다.</summary>
    private static int ZoneState(Memory<byte> records, int index) => BinaryPrimitives.ReadInt32LittleEndian(records.Span.Slice(index * 144, 4));

    /// <summary>기존 마커 제거와 현재 표시 갱신 뒤 구역 배치 입력을 선택한다.</summary>
    public static MetaScenePreparation? Prepare(NativeMetaScenePreparationGlobals globals, NativeMetaScenePreparationHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        if (globals.PlayerKnown() == 0) return null;
        Need(hooks.Denominator)(NativeMetaProjection.Denominator(globals.Challenge.Projection.Camera));
        NativeMetaDisplayCleanup.ClearZones(globals.Zones, hooks.Destroy);
        // 원본은 참가자 1부터 39까지 전체 갱신을 각각 호출한다.
        for (uint participant = 1; participant < 40; participant++) Need(hooks.Participant)(participant, 0xff);
        // 원본은 전투 1부터 9까지 단일 갱신을 각각 호출한다.
        for (uint battle = 1; battle < 10; battle++) Need(hooks.Battle)(battle);
        int count = 0;
        // 모든 표시 효과 뒤 현재 구역 1부터 50의 양수 상태를 다시 읽는다.
        for (int index = 1; index < 51; index++)
            if (ZoneState(globals.Zones, index) > 0) count++;
        uint white = globals.White(), green = globals.Green(), black = globals.Black();
        int extent = Need(hooks.GlyphExtent)(globals.GlyphType());
        return new(count - 1, white, green, black, extent);
    }
}
