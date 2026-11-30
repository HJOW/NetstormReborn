using System.Buffers.Binary;

// 일반 Dude 작업 번호와 같은 Host의 실제 Regular 예약을 연결한다.
namespace Netstorm.Core.Original;

/// <summary>같은 double 게임 시계와 원문 task 설정 모드를 보관한다.</summary>
public sealed class DudeTaskState
{
    /// <summary>실제 Regular와 공유하는 현재 시계다.</summary>
    public required SquidProcessState Clock { get; init; }
    /// <summary>WORD 쓰기 뒤 표면 통지를 받을 현재 다리 타입이다.</summary>
    public uint BridgeType { get; init; } = 82;
    /// <summary>PATCH 원문 진입이면 선행 free/finite 검사 대신 현재 진단과 WORD 장치를 사용한다.</summary>
    public bool Native { get; init; }
}

/// <summary>현재 task Regular 조회·생성·WORD 쓰기를 빌리는 실제 장치다.</summary>
public sealed record DudeTaskHooks
{
    /// <summary>mask fff0/value5100의 현재 Regular를 조회한다.</summary>
    public Func<int, RegularProcess?>? TaskRegular { get; init; }
    /// <summary>같은 Host에 event/payload5/flags50의 Regular를 만든다.</summary>
    public Func<int, uint, RegularProcess?>? AddTaskRegular { get; init; }
    /// <summary>독립 typed 경로의 다리 WORD 변경 뒤 실제 표면 통지다.</summary>
    public Action<int>? NotifySurface { get; init; }
    /// <summary>Native FALL 교체의 원문 진단이며 정상 복귀 뒤 본문을 계속한다.</summary>
    public Action? Assertion { get; init; }
    /// <summary>Native 4ac220의 실제 WORD 쓰기와 현재 Bridge 통지다.</summary>
    public Action<int, uint>? SetWord { get; init; }
}

/// <summary>cpppj/src/o/RawDudeTask.cpp의 00450670/CD004e8ba0을 같은 실제 Regular로 실행한다.</summary>
public sealed class RawDudeTask
{
    /// <summary>교체를 진단하거나 유지하는 원문 낙하 작업 번호다.</summary>
    private const uint FallTask = 0x5105;
    /// <summary>task WORD와 실제 Form이 공유하는 슬롯 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>원문 값 전달 모드와 같은 시계 참조다.</summary>
    private readonly DudeTaskState _state;
    /// <summary>호출 수명 동안 보존할 실제 함수 값 사본이다.</summary>
    private readonly DudeTaskHooks _hooks;

    /// <summary>시계와 현재 Host 장치만 빌리며 생성/예약/슬롯 쓰기는 실행하지 않는다.</summary>
    public RawDudeTask(RawSidPool pool, DudeTaskState state, DudeTaskHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(state.Clock); Pool = pool; _state = state; _hooks = hooks with { };
    }
    /// <summary>도달한 실제 장치만 요구해 앞선 부분 쓰기와 원문 자연 반환을 유지한다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("Dude task의 선택된 실제 하위 미연결");

    /// <summary>event/count0/현재 double 시각+float 지연을 기록한 뒤 원문 WORD 쓰기를 수행한다.</summary>
    public void Set(int sid, uint ev, float delay)
    {
        if (_state.Native)
        {
            if (Pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("Native Dude task 판본 오류");
            ushort previous = BinaryPrimitives.ReadUInt16LittleEndian(Pool.Slot(sid)[12..]);
            if (previous == FallTask && ev != FallTask) Need(_hooks.Assertion)();
            RegularProcess? regular = Need(_hooks.TaskRegular)(sid) ?? Need(_hooks.AddTaskRegular)(sid, ev);
            if (regular is null) throw new InvalidOperationException("Dude task 원문 NULL Regular 쓰기 경계");
            regular.ResetTask(ev, _state.Clock.Now + (double)delay); Need(_hooks.SetWord)(sid, ev); return;
        }
        bool patch = Pool.Edition == OriginalEdition.Patch1078;
        if (!patch && sid == 0) return;
        ReadOnlySpan<byte> raw = Pool.Slot(sid);
        if (!patch && (raw[11] & 3) != 0) return;
        _ = Pool.AllocatedBytes(sid);
        if (!float.IsFinite(delay) || !double.IsFinite(_state.Clock.Now)) throw new ArgumentException("Dude task 유한 시각 입력 오류");
        if (BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]) == FallTask && ev != FallTask)
        {
            if (patch) throw new InvalidOperationException("Dude task FALL 교체 원본 assert");
            ev = FallTask;
        }
        RegularProcess? current = Need(_hooks.TaskRegular)(sid) ?? Need(_hooks.AddTaskRegular)(sid, ev);
        if (current is null) throw new InvalidOperationException("Dude task 실제 Regular 생성 실패");
        current.ResetTask(ev, _state.Clock.Now + (double)delay);
        BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(sid)[12..], unchecked((ushort)ev));
        if (Pool.Slot(sid)[10] == _state.BridgeType) Need(_hooks.NotifySurface)(sid);
    }

    /// <summary>같은 실제 Host의 조회/생성만 결선하고 진단·WORD·표면 장치는 보존한다.</summary>
    public static DudeTaskHooks MakeHostHooks(RawSidPool pool, SquidProcessHost host, DudeTaskHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(host); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(pool, host.Pool())) throw new ArgumentException("Dude task/Host SID 풀 불일치");
        return hooks with
        {
            TaskRegular = sid => host.FindEventMasked(sid, 0xfff0, 0x5100),
            AddTaskRegular = (sid, ev) => host.AddRegular(sid, ev, 5.0f, 0x50),
        };
    }
}
