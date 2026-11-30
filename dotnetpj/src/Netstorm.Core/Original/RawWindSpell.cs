using System.Buffers.Binary;

// 세 Wind 주문의 자격 호출 안에서 실제 원주 생산 프로세스 이미지를 준비한다.
namespace Netstorm.Core.Original;

/// <summary>고정한 주문TYPE의 현재 signed spawns와 현재 생성 역할을 빌린다.</summary>
public sealed class WindSpellState
{
    /// <summary>원문 Session의 현재59 역할 상자다. GameAux의 생산 역할과 별개다.</summary>
    public UIntBox ProcessType { get; }
    /// <summary>541304/308/30c의 현재 세 주문DWORD다.</summary>
    public uint[] Spells { get; } = [171, 172, 173];
    /// <summary>같은188TYPE+1c8의 현재 signed spawns 저장소다.</summary>
    public IReadOnlyList<int> Counts { get; }
    /// <summary>현재 배열/역할을 복제하지 않고 빌린다.</summary>
    public WindSpellState(IReadOnlyList<int> counts, UIntBox processType)
    {
        ArgumentNullException.ThrowIfNull(counts); ArgumentNullException.ThrowIfNull(processType);
        if (counts.Count != 188) throw new ArgumentException("Wind 주문 현재188TYPE 필요", nameof(counts)); Counts = counts; ProcessType = processType;
    }
}

/// <summary>현재 조회·원문 미정80BYTE 확보·실제 Host 부착의 세 경계다.</summary>
public sealed class WindSpellHooks
{
    /// <summary>현재 운반체/프로세스TYPE의 첫 nondead 존재 여부다.</summary>
    public Func<ushort, uint, bool>? Exists { get; set; }
    /// <summary>원본 new50의 실제80BYTE 또는 실패다.</summary>
    public Func<WindAviaryProcessFields?>? Allocate { get; set; }
    /// <summary>원문 이미지/현재 운반체/프로세스TYPE/flags8의 실제 Host 부착이다.</summary>
    public Action<WindAviaryProcessFields, ushort, uint, uint>? Attach { get; set; }
}

/// <summary>41ecf0/41fb60/41fcc0의 생성 부수 효과를 수행하고 항상false를 반환한다.</summary>
public sealed class RawWindSpell
{
    /// <summary>현재 부모WORD/가상 표를 읽는 실제50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>최초 관문과 각 생성자에서 읽는 현재 서버다.</summary>
    private readonly Func<bool> _server;
    /// <summary>각 생성자에 전달하는 같은 현재 게임 시각이다.</summary>
    private readonly Func<double> _now;
    /// <summary>같은 장기 역할과 현재TYPE 개수다.</summary>
    private readonly WindSpellState _state;
    /// <summary>선택한 실제 하위만 요구하는 장치다.</summary>
    private readonly WindSpellHooks _hooks;
    /// <summary>같은 PATCH 풀/현재 전역·TYPE 행과 장치만 빌린다.</summary>
    public RawWindSpell(RawSidPool pool, Func<bool> server, Func<double> now, WindSpellState state, WindSpellHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(server); ArgumentNullException.ThrowIfNull(now); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("Wind 주문 PATCH 필요", nameof(pool));
        _pool = pool; _server = server; _now = now; _state = state; _hooks = hooks;
    }
    /// <summary>같은 실제 Runtime 풀 대여를 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>도달한 실제 하위 누락을 명시 실패로 남긴다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("Wind 주문 실제 하위 미연결");
    /// <summary>원문 현재QA WORD만 읽고 전체DWORD로 넓히지 않는다.</summary>
    private ushort Carrier(int spell) => BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(spell)[12..]);
    /// <summary>현재 표 선택→서버/기존59 관문→현재 한도 반복 생성/부착 순서다.</summary>
    public bool MayTarget(int spell)
    {
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(spell)); int variant = table switch { 0x5025d8 => 0, 0x502e68 => 1, 0x502f30 => 2, _ => throw new ArgumentException("Wind 주문 현재VT 불일치") };
        if (!_server()) return false;
        if (Need(_hooks.Exists)(Carrier(spell), _state.ProcessType.Value)) return false;
        uint kind = _state.Spells[variant]; if (kind >= _state.Counts.Count) throw new ArgumentOutOfRangeException(nameof(spell), "Wind 주문 현재TYPE 범위");
        // 최초 선택TYPE는 고정하고 생성/부착 뒤 같은 행의 현재 signed 한도를 다시 읽는다.
        for (int index = 0; index < _state.Counts[(int)kind]; index = unchecked(index + 1))
        {
            WindAviaryProcessFields fields = Need(_hooks.Allocate)() ?? throw new OutOfMemoryException("Wind 주문80BYTE 확보 실패");
            RawWindAviaryState.Initialize(fields, _server(), _now());
            BinaryPrimitives.WriteInt32LittleEndian(fields.Bytes.AsSpan(68), _state.Counts[(int)kind]); BinaryPrimitives.WriteInt32LittleEndian(fields.Bytes.AsSpan(72), index);
            Need(_hooks.Attach)(fields, Carrier(spell), _state.ProcessType.Value, 8);
        }
        return false;
    }
}
