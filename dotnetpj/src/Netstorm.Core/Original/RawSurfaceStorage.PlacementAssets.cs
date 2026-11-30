// 원문 PriestPlacementAssets와 RawSurfaceStorage::PlacementAssets의 같은 장기 Canon 자산을 연결한다.
namespace Netstorm.Core.Original;

/// <summary>실제 최초 자산의 배치 프레임/기준점과 모든 배치 소비자가 공유하는 현재 진단이다.</summary>
public sealed class SurfacePlacementAssets
{
    /// <summary>원래188TYPE 번호로 조회하는 실제 프레임과 기본 프레임이다.</summary>
    public IReadOnlyList<PriestPlainCanonType> Frames { get; }
    /// <summary>현재 수정 사본과 구별하는 최초 TYPE의 픽셀 기준점이다.</summary>
    public IReadOnlyList<PriestTypeHotspot> Hotspots { get; }
    /// <summary>장기 Canon 소비자가 같은 패턴표와 현재 checking/단언을 빌린다.</summary>
    public PriestPlacementGeometryState Geometry { get; } = new();
    /// <summary>실제 자산만 변환하고 Player/World/난수·게임값은 조회하거나 초기화하지 않는다.</summary>
    internal SurfacePlacementAssets(IRawSurfaceSpellAssetSource source, RawSurfaceStorage storage)
    {
        var frames = new PriestPlainCanonType[source.LoadedTypes.Count]; var hotspots = new PriestTypeHotspot[frames.Length];
        // 내장 TYPE도 원래 번호를 유지하며 실제 최초 기준점만 복사한다.
        for (int index = 0; index < frames.Length; index++)
        {
            frames[index] = new(); var type = source.LoadedTypes[index]; hotspots[index] = new(type.HotspotX, type.HotspotY);
        }
        // 자산 TYPE70 이후의 같은 실제 코드와 특수 기본 프레임을 연결한다.
        for (int index = 0; index < source.Definitions.Count; index++)
        {
            var definition = source.Definitions[index]; frames[70 + index] = new() { Frames = definition.FrameTable(), DefaultFrame = definition.SpecialFrames.DefaultFrame };
        }
        string[] patterns = ["puzzlePiece", "bridge", "island", "noIsland", "thunderCannon", "rainCannon", "windArcher", "windBlocker"];
        IReadOnlyList<string> order = RiftTypeLoadOrder.Get(storage.Pool.Edition);
        // 표시 이름 대신 원문 파일 적재 순서에서 여덟 패턴 번호를 찾는다.
        for (int index = 0; index < patterns.Length; index++)
        {
            int found = -1;
            // 같은 이름의 첫 실제 자산을 선택하며 누락은 실패로 전파한다.
            for (int slot = 0; slot < order.Count; slot++) if (RiftTypeDefinition.AsciiEqual(order[slot], patterns[index])) { found = slot; break; }
            if (found < 0) throw new InvalidOperationException("장기 Canon 실제 패턴 자산 누락: " + patterns[index]);
            Geometry.PatternTypes[index] = checked((uint)(70 + found));
        }
        Geometry.DecoderDiagnostics.Checking = new(() => storage.Checking().Read()); Geometry.DecoderDiagnostics.Assertion = storage.AssertDisplay;
        Frames = frames; Hotspots = hotspots;
    }
}

/// <summary>실제 Native 자산의 Canon 자료를 World 교체 뒤에도 한 번만 보유한다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>최초 실제 자산 변환에 성공한 뒤에만 공개하는 같은 장기 자료다.</summary>
    private SurfacePlacementAssets? _placementAssets;
    /// <summary>원문 선택 위치까지 실제 Source 조회/변환을 지연하며 대체 표를 만들지 않는다.</summary>
    public SurfacePlacementAssets PlacementAssets()
    {
        if (!UsesNativeTransmissionDevices() || Source() is not IRawSurfaceSpellAssetSource source || source.LoadedTypes.Count != 188 || source.Definitions.Count + 70 > 188)
            throw new InvalidOperationException("장기 Canon의 실제 Native 자산 owner 미연결");
        return _placementAssets ??= new(source, this);
    }
}
