using Netstorm.Core.Original;

// 건설 확정의 실제 공장·mutable 방송·같은 통지를 연결한다.
namespace Netstorm.Client.Host;

/// <summary>선택된 빌드 재생 기록기의 실제 하위 경계다.</summary>
public sealed record ConstructionReplayEffects
{
    /// <summary>현재 재생 객체가 기록 대상인지 조회한다.</summary>
    public Func<bool>? Active { get; init; }
    /// <summary>첫 생성 SID를 같은 현재 재생 객체에 기록한다.</summary>
    public Action<int>? Record { get; init; }
}

/// <summary>같은 실제 Session의 서버 건설 확정과 통지 수명이다.</summary>
public sealed partial class HostSession
{
    /// <summary>실제 공장·통지와 현재 전역을 쓰는 확정 본체다.</summary>
    private RawConstructionConfirm? _worldConstructionConfirm;
    /// <summary>같은 Client의 장기 헤더와 재생 관문 owner다.</summary>
    private ClientConstructionGlobals? _worldConstructionConfirmOwner;
    /// <summary>준비된 확정 본체만 빌린다.</summary>
    public RawConstructionConfirm WorldConstructionConfirm { get { RequireConstructionConfirmWorld(); return _worldConstructionConfirm!; } }
    /// <summary>현재 실제 공장·기준점·통지를 조립하며 생성이나 방송은 실행하지 않는다.</summary>
    public void BuildConstructionConfirmWorldDevices(ClientConstructionGlobals owner, ConstructionReplayEffects replay)
    {
        ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(replay); RequireConstructionNoticeWorld();
        if (_worldConstructionConfirm is not null) throw new InvalidOperationException("실제 건설 확정 중복 설치");
        if (!ReferenceEquals(owner, _worldConstructionFailureOwner)) throw new ArgumentException("건설 확정의 같은 실제 Client owner 필요", nameof(owner));
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("건설 확정 실제 저장소 미연결"); var world = owner.FailureWorld();
        var state = new ConstructionConfirmState { SharedFullDeck = Gameplay.FullDeckBox, SharedRecorderEnabled = owner.BuildReplayPlayingBox, PatternTypesRead = () => { RequireConstructionConfirmWorld(); return owner.FailureWorld().PatternTypes; }, DecoderDiagnostics = world.Diagnostics };
        var hooks = new ConstructionConfirmHooks
        {
            FindBuilder = (player, type, x, y) => { RequireConstructionConfirmWorld(); uint sid = owner.LocateAnchor(player, type, x, y); if (sid >= Pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "건설 확정 기준점 SID 범위"); return (int)sid; },
            Create = (type, flags) => { RequireConstructionConfirmWorld(); return storage.CreateAsset(type, flags); },
            TransmitAndHandle = packet => { RequireConstructionConfirmWorld(); storage.BroadcastAssetPacket(packet); WorldConstructionNotice.ActualHandle(packet); },
            RecorderActive = () => { RequireConstructionConfirmWorld(); return (replay.Active ?? throw new InvalidOperationException("건설 확정 실제 재생 객체 조회 미연결"))(); },
            Record = sid => { RequireConstructionConfirmWorld(); (replay.Record ?? throw new InvalidOperationException("건설 확정 실제 재생 기록 미연결"))(sid); },
            Assertion = (expression, file, line) => { RequireConstructionConfirmWorld(); storage.AssertDisplay(expression, file, line); },
        };
        var body = new RawConstructionConfirm(Pool, storage.Types, world.Frames, state, hooks); _worldConstructionConfirmOwner = owner; _worldConstructionConfirm = body;
        // 붙잡힌 사제가 풀려날 때 자리를 고르는 배치 검사도 같은 건설 전역에서 잇는다. 2026-12-25 DN 2.468
        PriestWorld.BindPlacement(owner.PriestPlacement());
    }
    /// <summary>현재 헤더와 같은 호출별 버퍼로 방송 뒤 직접 통지를 처리한다.</summary>
    public bool ConfirmWorldConstruction(ConstructionConfirmRequest request)
    {
        RequireConstructionConfirmWorld(); return _worldConstructionConfirm!.ActualConfirm(request, _worldConstructionConfirmOwner!.ConstructionNoticeHeader);
    }
    /// <summary>준비 전과 세션 반납 뒤 실제 본체를 거부한다.</summary>
    private void RequireConstructionConfirmWorld() { RequireWorldEffectLifetime(); if (_worldConstructionConfirm is null) throw new InvalidOperationException("실제 건설 확정 미설치"); }
    /// <summary>Host 자식 반납 뒤 이번 Session의 대여만 해제한다.</summary>
    private void ReleaseConstructionConfirmWorld() { ReleaseLocalGeyserWorld(); _worldConstructionConfirm = null; _worldConstructionConfirmOwner = null; }
}
