// 실제 현재 Runtime의 실행 대여와 전체 월드 반납 관문을 세션에 연결한다.
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 HostSession 형식이 있다.
namespace Netstorm.Client.Host;

/// <summary>장기 Gameplay의 현재 owner를 선택하는 세션 부분이다.</summary>
public sealed partial class HostSession
{
    /// <summary>일반/Editor/Meta의 실제 전체 owner가 공개한 같은 현재 배송 대여다.</summary>
    private Func<IDisposable>? _runtimePin;
    /// <summary>직접생성한후처리부모의약한장부다. 이전그래프/최소AI부모의수명을늘리지않는다.</summary>
    private readonly List<WeakReference<RawPostPop>> _runtimePostPops = [];
    /// <summary>현재Session이직접빌린실제공장의약한장부다. 장기공장장치를복제하지않는다.</summary>
    private readonly List<WeakReference<RawSquidFactory>> _runtimeFactories = [];
    /// <summary>같은Pool공장의기존장치를유지한채직접호출수명만현재외곽owner에연결한다.</summary>
    private RawSquidFactory TrackFactoryRuntime(RawSquidFactory factory)
    {
        if (!ReferenceEquals(factory.Pool, Pool)) throw new ArgumentException("공장 대여의 실제 Pool 불일치", nameof(factory));
        _runtimeFactories.Add(new(factory)); Func<IDisposable>? pin = _runtimePin;
        factory.BindDirectRuntimePin(pin is null ? null : () => pin()); return factory;
    }
    /// <summary>실제새부모에현재함수사본을전달하고이후공개/반납갱신대상으로기록한다.</summary>
    private RawPostPop TrackPostPopRuntime(RawPostPop body)
    {
        ArgumentNullException.ThrowIfNull(body); _runtimePostPops.Add(new(body));
        // 지형·공통 부모 모두 같은 Native 장기 자원 분배를 빌려 풍선 등의 최초 적재를 처리한다.
        if (_surfaceStorage is { } storage && storage.UsesNativeTransmissionDevices()) storage.BindNativeDefaultResourcePostPop(body);
        if (_worldFlyerPostPop is not null) body.SetFlyerPostPop(_worldFlyerPostPop);
        if (_worldBuriedPostPop is not null) body.SetBuriedPostPop(_worldBuriedPostPop);
        if (_worldStreak is not null) body.SetTeleportPrefix(TeleportPostPopPrefix);
        // 미리 골라 둔 미완성 유닛이 완성돼 다시 놓일 때 이동 선택으로 바뀌게 한다. 2027-01-03 DN-CURSOR-1(2.532)에서 연결했다.
        if (Pool.Edition == OriginalEdition.Patch1078) body.BindPatchSelectionRecheck(RecheckSelectionAfterPop);
        Func<IDisposable>? pin = _runtimePin; body.BindRuntimePin(pin is null ? null : () => pin()); return body;
    }
    /// <summary>실제 outer owner 공개 뒤 현재 pin 장치만 연결하며 조회/초기화는 하지 않는다.</summary>
    internal void BindRuntimePin(Func<IDisposable>? pin)
    {
        _runtimePin = pin;
        Func<object?>? current = pin is null ? null : () => pin();
        if (_playerProcessRuntime is { } processes) processes.Pin = current;
        // 동일공장을여러부모가빌리더라도같은함수값만전달하고기존공간/분리장치는유지한다.
        for (int index = _runtimeFactories.Count - 1; index >= 0; index--)
        {
            if (_runtimeFactories[index].TryGetTarget(out RawSquidFactory? factory)) factory.BindDirectRuntimePin(current);
            else _runtimeFactories.RemoveAt(index);
        }
        // 현재살아있는실제부모만갱신하며이전호출이이미보유한대여는건드리지않는다.
        for (int index = _runtimePostPops.Count - 1; index >= 0; index--)
        {
            if (_runtimePostPops[index].TryGetTarget(out RawPostPop? body)) body.BindRuntimePin(current);
            else _runtimePostPops.RemoveAt(index);
        }
    }
    /// <summary>현재 실제 전체 owner를 선택된 하위 호출 끝까지 보유한다.</summary>
    public IDisposable PinRuntime() => (_runtimePin ?? throw new InvalidOperationException("세션의 실제 Runtime 대여 미공개"))();

    /// <summary>월드 적재 중에는 내용물 통지의 Runtime pin을 생략하고 null 대여로 진행한다.</summary>
    /// <remarks>
    /// 사용법은 미션 월드 적재 본체(`worldLoad.Load()`) 전후에만 참으로 둔다. 적재 중에는 반납 경로가 없고
    /// 원문에 pin 개념이 없으므로 대여 없이 통지한다. 적재가 끝나면 반드시 거짓으로 되돌린다.
    /// 2026-12-07 H-3a2에서 메뉴 경로 미션 설치의 기술/사제 준비가 적재 중 통지를 내보낼 때 사용한다.
    /// </remarks>
    public bool WorldLoadBypassesContentPin { get; set; }
    /// <summary>미션 프레임의 월드·건설 효과를 현재 Runtime pin 안에서 실행한다. 미션 Runtime 미공개면 그대로 실행한다.</summary>
    /// <param name="frame">월드·건설 효과를 실행하는 호출이다. 예외가 나도 pin은 반납된다.</param>
    /// <remarks>1.040에서 WP-4d World/건설 효과 pin 전달용으로 추가했다. 근거: 원문 프레임 처리의 월드 pin 보유다. 적재 중(Runtime 미공개)에는 pin 없이 실행해 L2 덤프에 닿지 않는다.</remarks>
    public void RunPinnedWorldFrame(Action frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (_runtimePin is null || !Gameplay.Borrowed())
        {
            frame();
            return;
        }

        using (PinRuntime()) frame();
    }
    /// <summary>전체 State 자식을 실행하기 전에 같은 실제 배송·프로세스·공장 호출 관문을 확인한다.</summary>
    public void EnsureStateRuntimeIdle() => EnsureRuntimeCanRelease();
    /// <summary>배송 중 실제 Pool/Player/장치를 명시 반납하는 전체 정리를 거부한다.</summary>
    private void EnsureRuntimeCanRelease()
    {
        if (Gameplay.RuntimeCallActive(this) || _playerProcessRuntime is { ActiveCalls: not 0 })
            throw new InvalidOperationException("실제 Runtime 배송 종료 전 월드 반납");
        // 외곽owner공개전에도실제기존공장효과가진행중이면자식장치를먼저반납하지않는다.
        foreach (WeakReference<RawSquidFactory> reference in _runtimeFactories)
            if (reference.TryGetTarget(out RawSquidFactory? factory) && factory.ActiveRuntimeCalls != 0)
                throw new InvalidOperationException("실제 공장 효과 종료 전 월드 반납");
    }
}
