using Netstorm.Core.Original;

// RawCampaignSession의 장기 GemReward/BuriedPostPop 대여를 실제 Session 부모에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>보상 상태를 복사하지 않고 현재 Client의 실제 본체와 등록을 빌린다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 Client 소유자를 빌리며 Session 전용 목록/Deck을 만들지 않는다.</summary>
    private ClientConstructionGlobals? _worldGemOwner;
    /// <summary>같은 실제 장기 오벨리스크 후처리이며 새 공통 부모에도 재사용한다.</summary>
    private RawBuriedPostPop? _worldBuriedPostPop;
    /// <summary>현재 World가 빌리는 동일 보상 본체다.</summary>
    public RawGemReward WorldGemReward { get { RequireGemRewardWorld(); return _worldGemOwner!.GemReward(); } }
    /// <summary>같은 풀/보상/Host를 기존 모든 공통 부모에 등록하고 새 부모의 연결도 준비한다.</summary>
    public void BuildGemRewardWorldDevices(ClientConstructionGlobals owner)
    {
        ArgumentNullException.ThrowIfNull(owner); RequireWorldEffectLifetime();
        var storage = _surfaceStorage ?? throw new InvalidOperationException("보상의 실제 Native Surface 미연결");
        if (_worldGemOwner is not null) throw new InvalidOperationException("보상 World 중복 연결");
        if (!ReferenceEquals(owner.GemReward().Pool, Pool) || !owner.MatchesRandom(Game)) throw new ArgumentException("보상의 같은 실제 풀/난수 소유자 필요", nameof(owner));
        RawBuriedPostPop buried = storage.BuriedPostPop(); _worldGemOwner = owner; _worldBuriedPostPop = buried;
        // 이번 Session이 이미 만든 부모에만 같은 장기 본체를 등록한다.
        foreach (WeakReference<RawPostPop> reference in _runtimePostPops) if (reference.TryGetTarget(out RawPostPop? body)) body.SetBuriedPostPop(_worldBuriedPostPop);
    }
    /// <summary>World/Host 반납 뒤 선택된 큰 보상을 실행하지 못하도록 확인한다.</summary>
    private void RequireGemRewardWorld() { RequireWorldEffectLifetime(); if (_worldGemOwner is null) throw new InvalidOperationException("실제 보상 World 미설치"); }
    /// <summary>Host 자식 정리 뒤 이번 Session의 등록만 반납하고 장기 목록/상태/본체는 보존한다.</summary>
    private void ReleaseGemRewardWorld()
    {
        if (_worldGemOwner is null) return;
        // 다른 Session의 부모와 Client 장기 원본 장치는 바꾸지 않는다.
        foreach (WeakReference<RawPostPop> reference in _runtimePostPops) if (reference.TryGetTarget(out RawPostPop? body)) body.SetBuriedPostPop(null);
        _worldGemOwner = null; _worldBuriedPostPop = null;
    }
}
