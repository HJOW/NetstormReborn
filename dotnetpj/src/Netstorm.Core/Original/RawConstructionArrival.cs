using System.Buffers.Binary;

// cpppj/src/o/RawConstructionArrival.cpp의 현재 후보와 건설 사제 도착 판정이다.
namespace Netstorm.Core.Original;

/// <summary>도착 중에도 현재 값을 다시 읽는 원본 전역이다.</summary>
public sealed class ConstructionArrivalState
{
    /// <summary>예측 대기에서 표시 제거를 생략하는 현재 진단 값이다.</summary>
    public RawCheckingFlag Checking { get; set; } = new();
    /// <summary>독립 입력에서 제거할 Streak 프로세스 TYPE이다.</summary>
    public uint StreakProcessType { get; set; } = 12;
    /// <summary>실제 세션의 같은 장기 Streak TYPE 소유자다.</summary>
    public UIntBox? SharedStreakProcessType { get; set; }
    /// <summary>각 서버 후보에 전달할 현재 건설 지속 시간이다.</summary>
    public float Duration { get; set; } = .6f;
    /// <summary>실제 선택 지점의 현재 TYPE을 읽는다.</summary>
    public uint CurrentStreakProcessType => SharedStreakProcessType?.Value ?? StreakProcessType;
}

/// <summary>도착 판정이 선택한 실제 건설 시작·표시 제거·자기 삭제 장치다.</summary>
public sealed record ConstructionArrivalHooks
{
    /// <summary>현재 서버 후보의 건설을 시작한다.</summary>
    public Action<int, float>? Start { get; init; }
    /// <summary>예측 대기 중 첫 Streak Form을 제거한다.</summary>
    public Action<int, uint>? RemoveContained { get; init; }
    /// <summary>운반 객체를 원문 권한으로 가상 삭제한다.</summary>
    public Action<int, uint>? Destroy { get; init; }
}

/// <summary>같은 풀·공간 찾기로 도착한 건설 사제의 실제 대상을 판정한다.</summary>
public sealed class RawConstructionArrival
{
    /// <summary>원문 TYPE의 건설 사제 필요 비트다.</summary>
    private const uint NeedsBuilder = 0x8000;
    /// <summary>도착 객체와 후보가 공유하는 현재 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 현재 공간 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>현재 발자국과 건설 필요 플래그다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>각 효과 지점에서 다시 읽는 현재 전역이다.</summary>
    private readonly ConstructionArrivalState _state;
    /// <summary>실제 하위 효과 함수 사본이다.</summary>
    private readonly ConstructionArrivalHooks _hooks;
    /// <summary>다른 하위 장치에서 같은 풀인지 확인한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>판본의 TYPE 개수와 필요한 실제 효과를 쓰기 전에 확인한다.</summary>
    public RawConstructionArrival(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, ConstructionArrivalState state, ConstructionArrivalHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (types.Count != (pool.Edition == OriginalEdition.Patch1078 ? 188 : 171) || hooks.Start is null || hooks.RemoveContained is null || hooks.Destroy is null) throw new ArgumentException("건설 도착 자료/효과 연결 오류");
        _pool = pool; _hash = hash; _types = types; _state = state; _hooks = hooks with { };
    }
    /// <summary>원문 CRT의 64비트 절삭 후 하위 signed DWORD를 보존한다.</summary>
    private static int Truncate(float value) => !float.IsFinite(value) || Math.Abs((double)value) >= 9223372036854775808d ? 0 : unchecked((int)(long)value);
    /// <summary>현재 좌표 칸의 전체 후보를 방문해 시작·예측 대기·자기 삭제를 선택한다.</summary>
    public uint Arrive(int builder)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(builder); int x = Truncate((float)Truncate(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]))), y = Truncate((float)Truncate(BinaryPrimitives.ReadSingleLittleEndian(raw[18..])));
        int extra = _pool.Edition == OriginalEdition.Patch1078 ? 40 : 35; bool found = false, started = false; var finder = new RawSquidFinder(_pool, _hash, _types);
        // finder가 다음 체인을 먼저 저장하므로 하위 효과 뒤에는 각 후보의 현재 raw를 다시 읽는다.
        for (int candidate = finder.Begin(new(x, y, x, y)); candidate != 0; candidate = finder.Next())
        {
            ReadOnlySpan<byte> current = _pool.Slot(candidate); if ((current[extra] & 1) == 0) continue;
            int type = current[10]; if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(candidate), "건설 도착 후보 TYPE 오류");
            if ((_types[type].Flags1 & NeedsBuilder) == 0) continue; found = true;
            if (candidate < 5 || candidate >= _pool.ServerFirstValue) { started = true; _hooks.Start!(candidate, _state.Duration); }
        }
        if (!started && found) { if (!_state.Checking.IsEnabled) _hooks.RemoveContained!(builder, _state.CurrentStreakProcessType); return 1002; }
        _hooks.Destroy!(builder, 0); return 1001;
    }
    /// <summary>같은 물리 풀의 실제 건설 진행 시작을 하위 경계에 연결한다.</summary>
    public static ConstructionArrivalHooks WithConstruction(RawSidPool pool, RawConstructionProcess process, ConstructionArrivalHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(process); ArgumentNullException.ThrowIfNull(hooks);
        if (!ReferenceEquals(pool, process.Pool)) throw new ArgumentException("건설 도착/진행 SID 풀 불일치"); return hooks with { Start = process.Start };
    }
}
