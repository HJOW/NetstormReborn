using Netstorm.Core.Original;

// 실제 World가 덮어쓴 정기 사슬에도 같은 Native 장기 주문 본체를 분배한다.
namespace Netstorm.Client.Host;

/// <summary>공통16VT의 현재 시전·검색·수신을 실제 World 정기에 합성한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Session 정기에 같은 장기 주문을 연결했는지다.</summary>
    private bool _worldBombRegularBound;
    /// <summary>원문 Devastation의 첫 관문에서 이미 설치된 주문 정기를 거부한다.</summary>
    public void EnsureDevastationNotConnected()
    {
        RequireWorldEffectLifetime();
        if (_worldBombRegularBound) throw new InvalidOperationException("Devastation Session 중복 설치");
    }
    /// <summary>Devastation 설치 실패 때 같은 세션의 주문 장치만 반납한다. 성공 설치의 재시도도 전체 재준비가 필요하다.</summary>
    /// <remarks>사용법은 설치 진입의 실패 접두에서 호출한다. 부분 설치와 이전 설치를 함께 되돌리며 원본 오류는 호출자가 그대로 전달한다. 2026-12-07 H-1f3a4a에서 추가됐다.</remarks>
    public void ReleaseNativeDevastationWorld()
    {
        RequireWorldEffectLifetime();
        ReleaseBombStatusWorld();
        ReleaseBombSummonsWorld();
        ReleaseBombTreasonWorld();
        ReleaseBombHealingWorld();
        ReleaseBombStrikeWorld();
        ReleaseBombTargetsWorld();
        ReleaseBombActivationWorld();
        ReleaseBombRegularWorld();
        ReleaseBombEffectWorld();
        ReleaseMeltdownWorld();
    }
    /// <summary>현재 준비/반납을 확인한 뒤 같은 장기 본체를 반환한다.</summary>
    public RawBombRegular WorldBombRegular { get { RequireBombRegularWorld(); return _surfaceStorage!.BombRegular(); } }
    /// <summary>현재 권한/로컬owner와 같은 장기 패킷 헤더다.</summary>
    public BombRegularState WorldBombRegularState { get { RequireBombRegularWorld(); return _surfaceStorage!.BombState(); } }
    /// <summary>현재 실제400BYTE 예약 수를 조회하며 새 배열을 만들지 않는다.</summary>
    public int WorldBombSearchReservations { get { RequireBombRegularWorld(); return _surfaceStorage!.BombSearchReservations(); } }
    /// <summary>같은 Native 몸체/현재 VT만 기존 World 정기 앞에 한 번 연결한다.</summary>
    public void BuildBombRegularWorldDevices()
    {
        RequireBombActivationWorld(); if (_worldBombRegularBound) throw new InvalidOperationException("실제 주문 정기 World 중복 연결");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("주문 정기 실제 Native Surface 미연결"); RawBombRegular body = storage.BombRegular();
        RegularHandler previous = WorldRegularForComposition() ?? throw new InvalidOperationException("주문 외 실제 World 정기 미연결");
        SetWorldRegularForComposition((sid, ev, count, payload) => { RequireBombRegularWorld(); return storage.HasBombRegular(sid) ? body.Handle(sid, ev, count, payload) : previous(sid, ev, count, payload); }); _worldBombRegularBound = true;
    }
    /// <summary>준비 전/실제 World 반납 뒤 장기 몸체의 Session 경유 호출을 거부한다.</summary>
    private void RequireBombRegularWorld() { RequireWorldEffectLifetime(); if (!_worldBombRegularBound) throw new InvalidOperationException("실제 주문 정기 World 미설치"); }
    /// <summary>현재 Host 자식 정리 뒤 Session의 연결 표지만 반납하며 장기 몸체/전역은 보존한다.</summary>
    private void ReleaseBombRegularWorld() { _worldBombRegularBound = false; }
}
