using Netstorm.Core.Original;

// 장기 Client의 현재 Player/모드/설정과 같은 실제 청크·Canon을 범위 본체에 연결한다.
namespace Netstorm.Client;

/// <summary>World나 Session을 보관하지 않고 실제 backing owner와 현재 조회기를 보유한다.</summary>
public sealed partial class ClientConstructionGlobals
{
    /// <summary>현재 Player/옵션을 매 진입 조회할 같은 장기 Client다.</summary>
    private ClientGameplayGlobals? _boundsGameplay;
    /// <summary>첫 실제 선택 뒤 World 교체에서도 유지하는 같은 Bounds 본체다.</summary>
    private RawPlayerGeyserBounds? _playerBounds;
    /// <summary>동일 owner만 결합하며 Player base/TYPE/자산·시각·난수를 조회하지 않는다.</summary>
    public void BindPlayerBounds(ClientGameplayGlobals gameplay)
    {
        ArgumentNullException.ThrowIfNull(gameplay);
        if (!ReferenceEquals(_storage.Authority(), gameplay.Authority) || !ReferenceEquals(_storage.GameAux(), gameplay.GameAux)
            || _boundsGameplay is not null && !ReferenceEquals(_boundsGameplay, gameplay)) throw new ArgumentException("Player 범위의 같은 실제 Client owner 필요", nameof(gameplay));
        _boundsGameplay = gameplay;
    }
    /// <summary>현재 Player getter를 보관하고 각 Bounds 진입 전에는 실제 base를 조회하지 않는다.</summary>
    public RawPlayerGeyserBounds PlayerBounds()
    {
        ClientGameplayGlobals gameplay = _boundsGameplay ?? throw new InvalidOperationException("Player 범위의 실제 Client backing 미결합");
        if (_playerBounds is not null) return _playerBounds;
        var metadata = _storage.PlacementAssets();
        return _playerBounds = new(() => gameplay.PlayerRecords.Records.Span, _storage.Pool, _storage.Chunks, _storage.Types, _storage.Frames, new()
        {
            Battle = () => _storage.OwnerMode.Battle, Mission = () => _storage.Links.Mission, Metamap = () => _storage.OwnerMode.Challenge,
            MapSize = () => gameplay.BattleOptions[6], PuzzlePieceType = () => _storage.GameAux().PuzzlePieceType,
            PlayerDirections = () => _storage.GeyserPlayerDirections, DecoderDiagnostics = metadata.Geometry.DecoderDiagnostics,
        }, assertion =>
        {
            // CPP clog의 정상복귀 진단을 같은 실제 Client 로그 장치로 보낸다.
            string[] descriptions = ["참여하지 않은 Player", "metamap PlayerId", "전투 밖 배치", "Player1..8 범위", "Canon 프레임 부재"];
            _storage.TraceGraph(0x1d, "Player 간헐천 범위 원본 진단: " + descriptions[(int)assertion] + "\n");
        });
    }
}
