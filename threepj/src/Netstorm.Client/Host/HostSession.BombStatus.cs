using Netstorm.Core.Original;

// 같은 실제 상태 비트/공간/플레어·펜스와 Kernel57의 현재 목록/수신을 조립한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignDevastation.inc의 상태 적용과 타이머 외부 장치를 같은 Native Session에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 역할/동맹을 읽는 같은 상태 주문 전역이다.</summary>
    private BombStatusState? _worldBombStatusState;
    /// <summary>현재 raw에 은신/마비를 적용하는 기존 실제 본체다.</summary>
    private RawBombStatus? _worldBombStatus;
    /// <summary>원문의 Session 소유 최초57 타이머 역할이며 장기 writer 헤더와 구별한다.</summary>
    private readonly UIntBox _worldBombTimerType = new() { Value = 57 };
    /// <summary>수신 생성→읽기→부착 사이에만 보관하는 같은 실제 객체다.</summary>
    private BombEffectTimerProcess? _pendingWorldBombTimer;
    /// <summary>복귀 가능한 현재 Client 진단 장치를 값 복사로 빌린다.</summary>
    private Action<string, string, uint>? _bombFenceAssertion;
    /// <summary>같은 실제 현재 상태 전역을 조회하고 반납 뒤 대여를 거부한다.</summary>
    public BombStatusState WorldBombStatusState
    {
        get { RequireBombStatusWorld(); return _worldBombStatusState!; }
    }
    /// <summary>현재 Session의 실제57 역할을 빌린다. 조회로 타이머를 생성하지 않는다.</summary>
    public UIntBox WorldBombTimerType
    {
        get { RequireBombStatusWorld(); return _worldBombTimerType; }
    }
    /// <summary>실제 장기 Native 펜스/표시·같은 플레어를 설치하며 게임값·난수·시계를 쓰지 않는다.</summary>
    public void BuildBombStatusWorldDevices(Action<string, string, uint> assertion)
    {
        ArgumentNullException.ThrowIfNull(assertion); RequireWorldEffectLifetime();
        if (_worldBombStatus is not null) throw new InvalidOperationException("실제 상태 주문 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("상태 주문의 실제 Native Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices()) throw new InvalidOperationException("상태 주문의 실제 Native 장치 미연결");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("상태 주문 실제 TYPE 미연결");
        _ = WorldFlare;
        var state = new BombStatusState { Alliances = Alliances };
        var status = new RawBombStatus(Pool, types, state, new()
        {
            Refresh = RefreshBombTarget, Unpop = UnpopBombTarget, Repop = RepopBombTarget,
            Fence = sid => DispatchBombFence(sid, FenceTypeOperation.Refresh),
            Flare = (sid, count, ev, type, direction) => { RequireBombStatusWorld(); WorldFlare.SpawnDirection(sid, count, ev, type, direction); },
        });
        _bombFenceAssertion = assertion; _worldBombStatusState = state; _worldBombStatus = status;
    }
    /// <summary>실제 World가 반납되거나 아직 설치되지 않은 상태를 선택 위치에서 거부한다.</summary>
    private void RequireBombStatusWorld()
    {
        RequireWorldEffectLifetime(); if (_worldBombStatus is null) throw new InvalidOperationException("실제 상태 주문/타이머 미설치");
    }
    /// <summary>같은 실제 현재 표시의 가상88을 호출한다.</summary>
    private void RefreshBombTarget(int sid) { RequireBombStatusWorld(); _terrainDisplay!.Update(Pool.Slot(sid), 0); }
    /// <summary>타이머/상태 효과가 원문 flags로 같은 실제 공간을 해제한다.</summary>
    private void UnpopBombTarget(int sid, uint flags) { RequireBombStatusWorld(); UnpopWorldObject(sid, flags); }
    /// <summary>상태 변경 뒤 같은 실제 공간을 원문 flags로 다시 등록한다.</summary>
    private void RepopBombTarget(int sid, uint flags) { RequireBombStatusWorld(); RepopWorldObject(sid, flags); }
    /// <summary>현재 checking/TYPE 부모 뒤 같은 장기 펜스 수명 또는 재생성을 실행한다.</summary>
    public void DispatchBombFence(int sid, FenceTypeOperation operation)
    {
        RequireBombStatusWorld();
        RawFenceTypeParent.Run(Pool.Slot(sid), sid, () => GameAux.SunFenceTypeBox.Value, new(() => AiChecking.Read()), operation, new()
        {
            Assertion = _bombFenceAssertion,
            Body = target =>
            {
                RequireBombStatusWorld();
                if (operation == FenceTypeOperation.Rebuild) _surfaceStorage!.FenceRebuild().Rebuild(target);
                else _surfaceStorage!.FenceLifetime().Refresh(target);
            },
        });
    }
    /// <summary>원문 실제 두 상태 주문의 자격만 조회하고 Wind의 별도 자격과 섞지 않는다.</summary>
    public bool MayTargetWorldBombStatus(int parent, int target) { RequireBombStatusWorld(); return _worldBombStatus!.MayTarget(parent, target); }
    /// <summary>현재 상태 본체의 첫 raw 쓰기 전에 같은 실제 Session 수명을 검사한다.</summary>
    public void ApplyWorldBombStatus(int parent, int target) { RequireBombStatusWorld(); _worldBombStatus!.Apply(parent, target); }
    /// <summary>모든 생성/수신 타이머가 같은 현재 공간/표시·펜스 장치를 빌리게 한다.</summary>
    private BombEffectTimerHooks MakeWorldBombTimerHooks() => new()
    {
        Unpop = UnpopBombTarget, Repop = RepopBombTarget, Refresh = RefreshBombTarget,
        Fence = sid => DispatchBombFence(sid, FenceTypeOperation.Rebuild),
    };
    /// <summary>원문 cdecl 기본 생성처럼 현재 시각을 읽거나 Init/부착하지 않는 같은 실제 객체를 만든다.</summary>
    public BombEffectTimerProcess MakeUnstartedBombTimer()
    {
        RequireBombStatusWorld(); return new(Pool, _terrainPopTypes!, ReadBombTimerTime, MakeWorldBombTimerHooks());
    }
    /// <summary>같은 현재 시계로 Init하고 부착은 원문 호출자의 순서에 남긴다.</summary>
    public BombEffectTimerProcess ConstructWorldBombTimer(int delay, ReadOnlySpan<uint> members, uint flags)
    {
        RequireBombStatusWorld(); return new(Pool, _terrainPopTypes!, ReadBombTimerTime, delay, members, flags, MakeWorldBombTimerHooks());
    }
    /// <summary>매 소비 위치에서 같은 실제 게임 시각을 읽으며 반납 뒤 실행을 거부한다.</summary>
    private double ReadBombTimerTime() { RequireBombStatusWorld(); return ProcessTime.Value; }
    /// <summary>실제 고정7d 수신의 첫 free Form→신규 Init/읽기→현재 지정SID 부착을 수행한다.</summary>
    public void ReceiveWorldBombTimer(ReadOnlyMemory<byte> packet)
    {
        RequireBombStatusWorld(); uint boss = Gameplay.Authority.Boss ? 1u : 0u;
        RawBombTimerPacket.Receive(Pool, () => boss, () => _worldBombTimerType.Value, packet, new()
        {
            Assertion = line => throw new InvalidOperationException($"원본 상태 타이머 수신 진단 {line}"),
            Create = (type, x, y) =>
            {
                if (type != 57 || x != 0 || y != 0 || _pendingWorldBombTimer is not null) throw new InvalidOperationException("상태 타이머 수신 factory 계약 오류");
                _pendingWorldBombTimer = ConstructWorldBombTimer(0, [], 0); return 1;
            },
            Read = (token, bytes) =>
            {
                if (token != 1 || _pendingWorldBombTimer is null) throw new InvalidOperationException("상태 타이머 수신 객체 누락");
                _pendingWorldBombTimer.ReadPacket(bytes.Span);
            },
            Attach = (token, type, parent, form, flags) =>
            {
                RequireBombStatusWorld();
                if (token != 1 || _pendingWorldBombTimer is null) throw new InvalidOperationException("상태 타이머 수신 부착 객체 누락");
                BombEffectTimerProcess current = _pendingWorldBombTimer; _pendingWorldBombTimer = null;
                PlayerProcesses.Attach(current, type, parent, flags, form);
            },
        });
    }
    /// <summary>같은 Host의 타이머를 반납한 뒤 Session 소유 참조만 지운다.</summary>
    private void ReleaseBombStatusWorld() { _pendingWorldBombTimer = null; _worldBombStatus = null; _worldBombStatusState = null; _bombFenceAssertion = null; }
}
