using Netstorm.Core.Original;

// 첫 자원 장치 뒤 같은 장기 건설/보상 소유자를 오벨리스크 후처리에 연결한다.
namespace Netstorm.Client;

/// <summary>첫 Client의 실제 보상 상태를 세션 교체 뒤에도 유지한다.</summary>
public sealed partial class ClientSurfaceGlobals
{
    /// <summary>현재 제외 목록과 보상 본체를 함께 소유하는 장기 객체다.</summary>
    private ClientConstructionGlobals? _nativeConstruction;
    /// <summary>첫 설치 전에는 임시 상태를 만들지 않고 실제 소유자만 빌린다.</summary>
    public ClientConstructionGlobals Construction => _nativeConstruction ?? throw new InvalidOperationException("실제 장기 건설/보상 소유자 미결합");
    /// <summary>같은 난수/현재 Deck 장치를 첫 buried 본체 전에 연결하며 게임값은 변경하지 않는다.</summary>
    public void BindNativeGemRewardDevices(GameRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        if (_nativeConstruction is not null)
        {
            if (!_nativeConstruction.MatchesRandom(random)) throw new ArgumentException("보상의 다른 게임 난수 재결합 금지", nameof(random));
            return;
        }
        var owner = new ClientConstructionGlobals(Storage, random, WallSeconds, IslandModes);
        Storage.BindBuriedResource(random, limit => owner.GemReward().Choose(limit)); _nativeConstruction = owner;
    }
}
