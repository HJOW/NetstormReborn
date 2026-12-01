using Netstorm.Core.Original;

// 같은 장기 Client의 현재 역할과 물리를 건설 취소 수신에 빌린다.
namespace Netstorm.Client;

/// <summary>World/Player를 만들지 않는 장기 건설 실패 수신의 물리 뷰다.</summary>
public sealed partial class ClientConstructionGlobals
{
    /// <summary>PrepareConstruction이 갱신할 같은 여덟 Canon 역할 저장소다.</summary>
    private readonly uint[] _constructionFailurePatterns = new uint[8];
    /// <summary>첫 선택 뒤 실제 장기 물리를 계속 빌리는 취소 뷰다.</summary>
    private ConstructionFailureWorld? _constructionFailureWorld;
    /// <summary>현재 역할을 준비하되 풀/지도/Player/SP/난수와 같은 실제 뷰는 초기화하지 않는다.</summary>
    public ConstructionFailureWorld FailureWorld()
    {
        if (_boundsGameplay is null) throw new InvalidOperationException("건설 취소의 실제 Client backing 미결합");
        RawGameAuxState aux = _storage.GameAux();
        _constructionFailurePatterns[0] = aux.PuzzlePieceType; _constructionFailurePatterns[1] = _storage.Links.BridgeType; _constructionFailurePatterns[2] = _storage.Links.IslandType; _constructionFailurePatterns[3] = _storage.Links.NoIslandType;
        _constructionFailurePatterns[4] = aux.ThunderCannonTypeBox.Value; _constructionFailurePatterns[5] = aux.RainCannonTypeBox.Value; _constructionFailurePatterns[6] = aux.WindArcherTypeBox.Value; _constructionFailurePatterns[7] = aux.WindBlockerTypeBox.Value;
        if (_constructionFailureWorld is not null) return _constructionFailureWorld;
        var metadata = _storage.PlacementAssets();
        return _constructionFailureWorld = new(_storage.Pool, _storage.Hash, _storage.Types, metadata.Frames, _constructionFailurePatterns, () => _storage.Links.NoIslandType, metadata.Geometry.DecoderDiagnostics);
    }
}
