using System.Buffers.Binary;
using Netstorm.Assets;

// RawDudeBehavior.cpp의 PATCH 정지·공간·낙하·도착·population 삭제를 직역한다.
namespace Netstorm.Core.Original;

/// <summary>현재 진단 DWORD와 최초 Pop/생성/삭제가 공유하는 목록이다.</summary>
public sealed class DudeBehaviorState
{
    /// <summary>도착의 진단 분기에서만 읽는 같은 현재 검사 상태다.</summary>
    public RawCheckingFlag Checking { get; init; } = new();
    /// <summary>stale 꼬리까지 보존하는 같은 장기30칸 population이다.</summary>
    public required RawPostPopList Population { get; init; }
    /// <summary>실제 VT 분배 뒤에는 독립 구성의 TYPE70 선검사를 반복하지 않는다.</summary>
    public bool Native { get; init; }
}

/// <summary>현재 task·이동 종류·종속 삭제와 공통 후처리를 공급한다.</summary>
public sealed record DudeBehaviorHooks
{
    /// <summary>실제450670의 event/float 지연 설정이다.</summary>
    public Action<int, uint, float>? Task { get; init; }
    /// <summary>task 효과 뒤 다시 읽은 TYPE의 현재 이동 프로세스 종류다.</summary>
    public Func<uint, uint>? MovementType { get; init; }
    /// <summary>현재 이동을 index0/remove1로 조회/삭제하는 실제4b1a90이다.</summary>
    public Func<int, uint, uint, bool, int>? Find { get; init; }
    /// <summary>도착에서 부모 가상10을 flags0으로 호출한다.</summary>
    public Action<int, uint>? Destroy { get; init; }
    /// <summary>목록 압축 뒤 같은 공통4b0840을 호출한다.</summary>
    public Action<int, uint>? BasePostDestroy { get; init; }
    /// <summary>반환할 수 있는 원문 진단 행 번호 소비자다.</summary>
    public Action<uint>? Assertion { get; init; }
}

/// <summary>10.78의450e60/450e80/450f50/450960/450920 본체다.</summary>
public sealed class RawDudeBehavior
{
    /// <summary>현재 좌표에 double 정밀도로 더한 뒤 절삭하는500edc float다.</summary>
    private const float CellBias = .9999f;
    /// <summary>원문 idle/walk/return/drop/fall/blocked/notice task WORD다.</summary>
    private const uint Idle = 0x5101, Walk = 0x5102, Return = 0x5103, Drop = 0x5104, Falling = 0x5105, Blocked = 0x5106, Notice = 0x5107;
    /// <summary>동일 부모/종속 체인의 실제 저장소다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 생성/최초 Pop/삭제가 공유하는 population이다.</summary>
    public RawPostPopList Population => _state.Population;
    /// <summary>같은 월드의256×256 점유/표면 지도다.</summary>
    private readonly ReadOnlyMemory<byte> _spots;
    /// <summary>진단/목록의 현재 참조와 Native 분배 계약이다.</summary>
    private readonly DudeBehaviorState _state;
    /// <summary>실제로 선택한 효과만 요구하는 함수 값 사본이다.</summary>
    private readonly DudeBehaviorHooks _hooks;
    /// <summary>같은 PATCH 저장소와 현재 지도를 빌리며 효과나 값 초기화를 실행하지 않는다.</summary>
    public RawDudeBehavior(RawSidPool pool, ReadOnlyMemory<byte> spots, DudeBehaviorState state, DudeBehaviorHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(state.Checking); ArgumentNullException.ThrowIfNull(state.Population); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || spots.Length != 65536) throw new ArgumentException("Dude 부모 판본/지도 연결 오류");
        Pool = pool; _spots = spots; _state = state; _hooks = hooks with { };
    }
    /// <summary>이름이 같은 다른 파생 자산을 제외하고 실제70/508cc8만 선택한다.</summary>
    public bool Handles(int sid) { ReadOnlySpan<byte> raw = Pool.Slot(sid); return raw[10] == 70 && BinaryPrimitives.ReadUInt32LittleEndian(raw) == 0x508cc8; }
    /// <summary>원문 도착은 free/dead에서도 반환하므로 생존 선검사를 추가하지 않는다.</summary>
    private ReadOnlySpan<byte> Raw(int sid)
    {
        if (!_state.Native && !Handles(sid)) throw new ArgumentException("Dude 부모 타입/가상 표 오류", nameof(sid)); return Pool.Slot(sid);
    }
    /// <summary>같은 float 좌표의 거의 올림과 원문 지도의 정상 물리 범위를 확인한다.</summary>
    private static int Cell(float coordinate)
    {
        double value = (double)coordinate + CellBias; if (!(value >= 0 && value < 256)) throw new ArgumentOutOfRangeException(nameof(coordinate), "Dude 지면 판정 지도 범위 오류"); return (int)value;
    }
    /// <summary>task 효과 뒤 현재 TYPE를 다시 읽고 같은 이동 조회/삭제를 실행한다.</summary>
    private void StopMovement(int sid)
    {
        uint type = (_hooks.MovementType ?? throw new InvalidOperationException("Dude 현재 이동 종류 미연결"))(Raw(sid)[10]);
        _ = (_hooks.Find ?? throw new InvalidOperationException("Dude 현재 이동 삭제 미연결"))(sid, type, 0, true);
    }
    /// <summary>450f50의 task5105/이동 삭제이며 실제 이동 유무와 무관하게1을 반환한다.</summary>
    public bool Fall(int sid)
    {
        _ = Raw(sid); (_hooks.Task ?? throw new InvalidOperationException("Dude 실제 task 미연결"))(sid, Falling, 0); StopMovement(sid); return true;
    }
    /// <summary>거의 올림 칸의 bit6/8을 읽고 FALL/5106과 기존 이동 삭제를 수행한다.</summary>
    public bool CheckSpace(int sid)
    {
        ReadOnlySpan<byte> raw = Raw(sid); if ((raw[11] & 2) != 0) return false; if (BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]) == Falling) return true;
        int x = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[14..])), y = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); byte spot = _spots.Span[y * 256 + x];
        if ((spot & 6) == 0 && Fall(sid)) return true;
        if ((spot & 8) != 0) { (_hooks.Task ?? throw new InvalidOperationException("Dude 실제 task 미연결"))(sid, Blocked, 0); StopMovement(sid); return true; }
        return false;
    }
    /// <summary>dead 또는 공간 전환이면12, 계속 보행이면10을 반환한다.</summary>
    public uint Halt(int sid) => (Raw(sid)[11] & 2) != 0 || CheckSpace(sid) ? 12u : 10u;
    /// <summary>task별 진단 후 fallthrough와 실제 삭제 뒤1000/1001 반환을 보존한다.</summary>
    public uint Arrival(int sid)
    {
        ReadOnlySpan<byte> raw = Raw(sid); if ((raw[11] & 3) != 0) return 1001;
        switch ((uint)BinaryPrimitives.ReadUInt16LittleEndian(raw[12..]))
        {
            case Idle: if (_state.Checking) (_hooks.Assertion ?? throw new InvalidOperationException("Dude 도착 진단 미연결"))(0x153); goto case Drop;
            case Drop: case Notice: (_hooks.Destroy ?? throw new InvalidOperationException("Dude 도착 실제 삭제 미연결"))(sid, 0); return 1001;
            case Walk: return 1000;
            case Falling: if (_state.Checking) (_hooks.Assertion ?? throw new InvalidOperationException("Dude 도착 진단 미연결"))(0x157); goto case Return;
            case Return: (_hooks.Destroy ?? throw new InvalidOperationException("Dude 도착 실제 삭제 미연결"))(sid, 0); return 1001;
            default: (_hooks.Assertion ?? throw new InvalidOperationException("Dude 도착 진단 미연결"))(0x15b); return 1000;
        }
    }
    /// <summary>독립 구성 검사만 유지하고 Native와 같은 목록 압축/공통 후처리를 수행한다.</summary>
    public void PostDestroy(int sid, uint flags)
    {
        if (!_state.Native && (Raw(sid)[40] & 9) == 0) _ = Population.Items(); PostDestroyNative(Pool, Population, sid, flags, _hooks.BasePostDestroy);
    }
    /// <summary>실제 VT 선택 뒤 추가 TYPE/생존 검사 없이 현재 목록 제거→공통 Post를 한 번 실행한다.</summary>
    public static void PostDestroyNative(RawSidPool pool, RawPostPopList population, int sid, uint flags, Action<int, uint>? basePostDestroy)
    {
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("Native Dude 후처리 판본 오류");
        if ((pool.Slot(sid)[40] & 9) == 0) RawStateSidLists.Remove(population, unchecked((uint)sid));
        (basePostDestroy ?? throw new InvalidOperationException("Dude 공통 후처리 미연결"))(sid, flags);
    }
}
