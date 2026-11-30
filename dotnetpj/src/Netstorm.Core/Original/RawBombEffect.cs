using System.Buffers.Binary;

// 원문420bf0의 현재 대상 목록/자원 누적·지연 생성·효과 뒤 현재 조회를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>효과 수신이 사용하는 현재 TYPE 비용·음향·지연이다.</summary>
public sealed class BombEffectType
{
    /// <summary>TYPE+c4의 실제 float 비용이다.</summary>
    public float Cost { get; set; }
    /// <summary>TYPE+70의 현재 효과음 토큰이다.</summary>
    public uint Sound { get; set; }
    /// <summary>TYPE+1cc의 signed 지연 시간이다.</summary>
    public int Delay { get; set; }
    /// <summary>Native의 현재 TYPE 비용을 소비할 때 읽고 독립 입력만 Cost를 사용한다.</summary>
    public Func<float>? CurrentCost { get; set; }
    /// <summary>같은 장기 TYPE+1cc 효과 시간을 소비 위치에서 읽는다.</summary>
    public Func<int>? CurrentDelay { get; set; }
    /// <summary>선택한 현재 비용 조회기를 사용하며 초기 사본으로 대체하지 않는다.</summary>
    public float ReadCost() => CurrentCost?.Invoke() ?? Cost;
    /// <summary>현재 효과 시간 또는 독립 입력의 signed 지연을 반환한다.</summary>
    public int ReadDelay() => CurrentDelay?.Invoke() ?? Delay;
}

/// <summary>외부 효과 뒤 같은 원문 위치에서 다시 읽는 현재 전역이다.</summary>
public sealed class BombEffectState
{
    /// <summary>현재 권한 DWORD다.</summary>
    public uint Boss { get; set; }
    /// <summary>첫 지연 효과의 현재 TYPE다.</summary>
    public uint FirstType { get; set; } = 117;
    /// <summary>둘째 지연 효과의 현재 TYPE다.</summary>
    public uint SecondType { get; set; } = 118;
    /// <summary>현재 예약 Kernel 종류다.</summary>
    public uint ProcessType { get; set; } = 57;
    /// <summary>공유 전역 미연결 독립 입력의 자원 누적 DWORD다. SP 잔액과 구별한다.</summary>
    public uint SpentCounter { get; set; }
    /// <summary>Reward/Login과 같은 실제 signed 자원 DWORD다.</summary>
    public IntBox? SharedSpentCounter { get; set; }
    /// <summary>Native 현재 권한을 외부 효과 뒤 소비 위치에서 읽는다.</summary>
    public Func<uint>? CurrentBoss { get; set; }
    /// <summary>실제 예약 직전 같은 타이머 역할 DWORD를 읽는다.</summary>
    public Func<uint>? CurrentProcessType { get; set; }
    /// <summary>현재 권한 또는 독립 입력의 전체DWORD를 반환한다.</summary>
    public uint ReadBoss() => CurrentBoss?.Invoke() ?? Boss;
    /// <summary>현재 타이머 역할 또는 독립 입력을 반환한다.</summary>
    public uint ReadProcessType() => CurrentProcessType?.Invoke() ?? ProcessType;
    /// <summary>외부 효과 뒤 현재 자원 DWORD를 unsigned 비트로 읽는다.</summary>
    public uint ReadSpentCounter() => SharedSpentCounter is { } shared ? unchecked((uint)shared.Value) : SpentCounter;
    /// <summary>같은 물리 DWORD에 가산 wrap 비트를 보존한다.</summary>
    public void StoreSpentCounter(uint value)
    {
        if (SharedSpentCounter is { } shared) shared.Value = unchecked((int)value);
        else SpentCounter = value;
    }
}

/// <summary>같은 확보 메모리에 signed 지연·최초 용량·실제 저장 목록·효과 종류를 생성한다.</summary>
public delegate uint BombEffectConstruct(int delay, uint capacity, ReadOnlySpan<uint> targets, uint kind);

/// <summary>수신 순서를 대체하지 않는 실제 월드/Host/음향/확보 경계다.</summary>
public sealed class BombEffectHooks
{
    /// <summary>운반체493의 실제 시전 프로세스를 종료한다.</summary>
    public Action<int>? StopCast { get; set; }
    /// <summary>대상 DWORD 배열 또는 지연 객체40BYTE의 실제 확보 성공 여부다.</summary>
    public Func<uint, bool>? Allocate { get; set; }
    /// <summary>최초 확보한 같은 DWORD 배열이다. 독립 입력만 본체의 지역 배열을 사용한다.</summary>
    public Func<Memory<uint>>? TargetBuffer { get; set; }
    /// <summary>현재 부모 가상 표+c0의 실제 대상 효과다.</summary>
    public Action<int, uint, int>? Apply { get; set; }
    /// <summary>확보된 지연 객체의 실제 생성이다.</summary>
    public BombEffectConstruct? Construct { get; set; }
    /// <summary>원문41e0a0(0,0)의 실제 예약 인자다.</summary>
    public Func<uint, uint, uint>? Argument { get; set; }
    /// <summary>새 객체/현재 Kernel/예약 인자/0/0의 실제 부착이다.</summary>
    public Action<uint, uint, uint, uint, uint>? Attach { get; set; }
    /// <summary>현재 소리/0/0/0/1/0의 실제 음향 장치다.</summary>
    public Action<uint, uint, uint, uint, uint, uint>? Sound { get; set; }
    /// <summary>현재 부모 가상 표+10의 실제 flags100048 삭제다.</summary>
    public Action<int, uint, uint>? Destroy { get; set; }
    /// <summary>최초 확보한 대상 배열만 해제한다. 지연 객체는 실제 Host 수명을 따른다.</summary>
    public Action? Release { get; set; }
}

/// <summary>RawBombEffect.cpp의 현재 패킷 순회와 효과/지연/음향/삭제/해제 본체다.</summary>
public sealed class RawBombEffect
{
    /// <summary>원문_ftol의 유효 signed64 변환 상한이다.</summary>
    private const double Signed64Limit = 9223372036854775808.0;
    /// <summary>현재 부모/운반체/대상50BYTE 물리 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은188TYPE의 현재 비용/소리/지연이다.</summary>
    private readonly IReadOnlyList<BombEffectType> _types;
    /// <summary>실제 권한/종류/누적값의 현재 전역이다.</summary>
    private readonly BombEffectState _state;
    /// <summary>선택된 실제 하위만 요구하는 장치다.</summary>
    private readonly BombEffectHooks _hooks;
    /// <summary>같은10.78 물리 풀/188TYPE/현재 전역을 빌리며 효과나 초기화를 실행하지 않는다.</summary>
    public RawBombEffect(RawSidPool pool, IReadOnlyList<BombEffectType> types, BombEffectState state, BombEffectHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("Bomb 효과 판본/TYPE 오류");
        _pool = pool; _types = types; _state = state; _hooks = hooks;
    }
    /// <summary>다른 Session의 하위가 섞이지 않도록 실제 풀을 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>실제 도달한 하위 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Bomb 효과 실제 하위 미연결");
    /// <summary>현재 호출자 버퍼의 비정렬 원문 폭을 읽고 실제 경계 밖은 거부한다.</summary>
    private static uint Bytes(ReadOnlySpan<byte> bytes, long offset, int width)
    {
        if (offset < 0 || offset > bytes.Length || width > bytes.Length - offset) throw new ArgumentException("Bomb 효과 패킷 길이 부족");
        return width switch { 1 => bytes[(int)offset], 2 => BinaryPrimitives.ReadUInt16LittleEndian(bytes[(int)offset..]), 4 => BinaryPrimitives.ReadUInt32LittleEndian(bytes[(int)offset..]), _ => throw new ArgumentOutOfRangeException(nameof(width)) };
    }
    /// <summary>같은 현재 물리 슬롯을 읽으며0번/free/dead에 별도 필터를 추가하지 않는다.</summary>
    private uint Read(int sid, int offset, int width) => Bytes(_pool.Slot(sid), offset, width);
    /// <summary>효과 뒤 바뀐 현재 TYPE를 매 원문 소비 위치에서 검사한다.</summary>
    private BombEffectType Type(uint kind) => kind < _types.Count ? _types[(int)kind] : throw new ArgumentOutOfRangeException(nameof(kind), "Bomb 효과 현재TYPE 범위");
    /// <summary>signed64 절삭의 하위DWORD이며 비유한/범위 밖 indefinite의 하위값은0이다.</summary>
    private static uint CostLow(float value) => value >= -Signed64Limit && value < Signed64Limit ? unchecked((uint)(long)value) : 0;
    /// <summary>최초 용량은 캡처하고 순회 수/가상 표/현재 전역은 외부 효과 뒤 원문 위치에서 다시 읽는다.</summary>
    public void Receive(ReadOnlySpan<byte> packet)
    {
        int parent = (ushort)Bytes(packet, 4, 2);
        if ((Read(parent, 11, 1) & 3) != 0) return;
        int carrier = (ushort)Read(parent, 12, 2);
        if ((Read(carrier, 11, 1) & 7) == 0)
        {
            Need(_hooks.StopCast)(carrier);
            _state.StoreSpentCounter(unchecked(_state.ReadSpentCounter() + CostLow(Type(Read(parent, 10, 1)).ReadCost())));
        }
        uint capacity = Bytes(packet, 6, 4);
        if (unchecked((int)capacity) < 0 || capacity > (packet.Length - 10) / 2) throw new ArgumentException("Bomb 효과 최초 대상 목록 범위", nameof(packet));
        if (!Need(_hooks.Allocate)(unchecked(capacity * 4))) throw new OutOfMemoryException("Bomb 효과 대상 배열 확보 실패");
        try
        {
            Memory<uint> targets = _hooks.TargetBuffer?.Invoke() ?? new uint[(int)capacity]; uint saved = 0;
            if (targets.Length < capacity) throw new ArgumentException("Bomb 효과 실제 확보 대상 배열 범위");
            // 현재 패킷 count는 매번 다시 읽으며 최초 capacity만 저장 한도로 사용한다.
            for (uint index = 0; unchecked((int)index) < unchecked((int)Bytes(packet, 6, 4)); index++)
            {
                int target = (ushort)Bytes(packet, 10 + 2L * index, 2);
                if ((Read(target, 11, 1) & 3) != 0) continue;
                Need(_hooks.Apply)(parent, Read(parent, 0, 4), target);
                if (saved < capacity) targets.Span[(int)saved++] = (uint)target;
            }
            if (_state.ReadBoss() != 0 && (Read(parent, 10, 1) == _state.FirstType || Read(parent, 10, 1) == _state.SecondType))
            {
                BombEffectType first = Type(_state.FirstType), second = Type(_state.SecondType);
                bool secondEffect = Read(parent, 10, 1) != _state.FirstType; uint process = 0;
                if (Need(_hooks.Allocate)(40)) process = Need(_hooks.Construct)(secondEffect ? second.ReadDelay() : first.ReadDelay(), capacity, targets.Span[..(int)saved], secondEffect ? 2u : 1u);
                uint argument = Need(_hooks.Argument)(0, 0);
                Need(_hooks.Attach)(process, _state.ReadProcessType(), argument, 0, 0);
            }
            Need(_hooks.Sound)(Type(Read(parent, 10, 1)).Sound, 0, 0, 0, 1, 0);
            Need(_hooks.Destroy)(parent, Read(parent, 0, 4), 0x100048);
        }
        catch
        {
            Need(_hooks.Release)();
            throw;
        }
        Need(_hooks.Release)();
    }
}
