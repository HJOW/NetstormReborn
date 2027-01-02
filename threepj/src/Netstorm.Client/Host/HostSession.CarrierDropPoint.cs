using Netstorm.Core.Original;

// RawCampaignCarrierDrop.inc의 실제 Drop 좌표 계산을 같은 현재 지도 한계·전체 배치/중심에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Native 운반물의 위치 선택이 기존 게임 계산과 장기 배치 owner를 사용하도록 한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 풀/현재 TYPE와 실제 전체 배치·중심을 사용하는 좌표 본체다.</summary>
    private RawCarrierDropPoint? _worldCarrierDropPoint;
    /// <summary>원문 호출 접두에서 현재 지도 한계를 갱신하는 세션 상태다.</summary>
    private CarrierDropPointState? _worldCarrierDropPointState;
    /// <summary>준비한 실제 좌표 본체만 반환하고 게임 상태를 초기화하지 않는다.</summary>
    public RawCarrierDropPoint WorldCarrierDropPoint { get { RequireCarrierDropPointWorld(); return _worldCarrierDropPoint!; } }
    /// <summary>현재 실패점과 마지막 호출 접두의 지도 한계를 보유한 같은 상태다.</summary>
    public CarrierDropPointState WorldCarrierDropPointState { get { RequireCarrierDropPointWorld(); return _worldCarrierDropPointState!; } }
    /// <summary>같은 Native/건설 owner와 총 중심만 결합하며 위치 조회·배치/생성을 실행하지 않는다.</summary>
    public void BuildCarrierDropPointWorldDevices(ClientConstructionGlobals owner)
    {
        ArgumentNullException.ThrowIfNull(owner); RequireWorldEffectLifetime(); if (_worldCarrierDropPoint is not null) throw new InvalidOperationException("실제 Drop 좌표 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("Drop 좌표의 실제 Native Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(owner, _worldGemOwner) || !owner.MatchesRandom(Game) || !ReferenceEquals(owner.PlacementPipeline().Pool, Pool)) throw new ArgumentException("Drop 좌표의 같은 Native/건설 owner 필요", nameof(owner));
        _ = WorldGunTarget; var state = new CarrierDropPointState { MapLimit = Gameplay.WorldCells.Value };
        var body = new RawCarrierDropPoint(Pool, storage.Types, state, new()
        {
            MayPlace = query => { RequireCarrierDropPointWorld(); return owner.MayPlace(query); },
            Center = sid => { RequireCarrierDropPointWorld(); return WorldGunTarget.Center(sid); },
        });
        _worldCarrierDropPointState = state; _worldCarrierDropPoint = body;
    }
    /// <summary>원문 PrepareCarrierDrop처럼 실제 장기 signed 지도 한계를 각 진입에서 읽는다.</summary>
    private void PrepareCarrierDropPointWorld()
    {
        RequireCarrierDropPointWorld(); _worldCarrierDropPointState!.MapLimit = Gameplay.WorldCells.Value;
    }
    /// <summary>현재 지도 한계와 실제 중심/배치로 같은 부모·종류의 내려놓기 위치를 계산한다.</summary>
    public (float X, float Y) FindWorldCarrierDropPoint(int parent, uint type)
    {
        PrepareCarrierDropPointWorld(); return _worldCarrierDropPoint!.Find(parent, type);
    }
    /// <summary>같은 현재 지도 상태에서 원문 x바깥/y안쪽 발자국 배치 탐색을 실행한다.</summary>
    public (float X, float Y) FindWorldCarrierDropFootprint(uint type, uint argument, float x, float y, uint flags, uint owner)
    {
        PrepareCarrierDropPointWorld(); return _worldCarrierDropPoint!.FindFootprint(type, argument, x, y, flags, owner);
    }
    /// <summary>준비 전이나 반납 뒤 보관된 본체가 장기 배치 owner에 다시 진입하지 못하게 한다.</summary>
    private void RequireCarrierDropPointWorld()
    {
        RequireWorldEffectLifetime(); if (_worldCarrierDropPoint is null) throw new InvalidOperationException("실제 Drop 좌표 미설치");
    }
    /// <summary>Host 자식 정리 뒤 이번 세션의 좌표 본체/상태만 반납한다.</summary>
    private void ReleaseCarrierDropPointWorld() { _worldCarrierDropPoint = null; _worldCarrierDropPointState = null; }
}
