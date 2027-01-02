using Netstorm.Core.Original;

// 실제 Client의 현재 간헐천 전역과 동일한 장기 건설 상태를 결합한다.
namespace Netstorm.Client;

/// <summary>현재 생성 역할/권한/요새·수량을 값 복사하지 않는 건설 owner다.</summary>
public sealed partial class ClientConstructionGlobals
{
    /// <summary>실제 저장소에 연결된 하나의 장기 상태다. World 반납으로 값을 초기화하지 않는다.</summary>
    private readonly LocalGeyserState _localGeyserState = new();
    /// <summary>같은 실제 owner 주소만 연결하고 Player·시계·난수·현재 전역을 조회하지 않는다.</summary>
    public LocalGeyserState LocalGeyserState()
    {
        ClientGameplayGlobals gameplay = _boundsGameplay ?? throw new InvalidOperationException("로컬 간헐천의 실제 Client backing 미결합");
        RawGameAuxState aux = _storage.GameAux();
        _localGeyserState.SharedBoss = () => gameplay.Authority.Boss; _localGeyserState.SharedFort = () => _storage.OwnerMode.Fort;
        _localGeyserState.SharedFirstQuantity = () => aux.FirstLocalGeyserQuantityBox.Value; _localGeyserState.SharedLastQuantity = () => aux.LastLocalGeyserQuantityBox.Value;
        _localGeyserState.SharedEmptyGeyserType = () => aux.EmptyGeyserTypeBox.Value; _localGeyserState.SharedGeyserType = () => aux.GeyserType;
        _localGeyserState.SharedNoIslandType = () => _storage.Links.NoIslandType; _localGeyserState.SharedIsleType = () => aux.TerrainType;
        return _localGeyserState;
    }
}
