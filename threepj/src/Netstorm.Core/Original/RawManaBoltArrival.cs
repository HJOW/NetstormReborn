using System.Buffers.Binary;

// cpppj/src/o/RawManaBoltArrival.cpp의 마나 볼트 대상 탐색과 도착 효과다.
namespace Netstorm.Core.Original;

/// <summary>각 제거와 예약 직전에 현재 owner에서 다시 읽는 원본 전역이다.</summary>
public sealed class ManaBoltArrivalState
{
    /// <summary>독립 입력의 일반 정기 프로세스 TYPE이다.</summary>
    public uint RegularType { get; set; } = 46;
    /// <summary>독립 입력의 공유 정기 프로세스 TYPE이다.</summary>
    public uint SharedRegularType { get; set; } = 61;
    /// <summary>독립 입력의 event1 예약 간격이다.</summary>
    public float Delay { get; set; } = .05f;
    /// <summary>실제 같은 장기 일반 정기 TYPE owner다.</summary>
    public UIntBox? CurrentRegularType { get; set; }
    /// <summary>실제 같은 장기 공유 정기 TYPE owner다.</summary>
    public UIntBox? CurrentSharedRegularType { get; set; }
    /// <summary>실제 같은 장기 event1 예약 간격 owner다.</summary>
    public FloatBox? CurrentDelay { get; set; }
    /// <summary>첫 제거가 선택된 현재 일반 TYPE이다.</summary>
    public uint ReadRegularType() => CurrentRegularType?.Value ?? RegularType;
    /// <summary>첫 제거 효과 뒤 다시 읽는 공유 TYPE이다.</summary>
    public uint ReadSharedRegularType() => CurrentSharedRegularType?.Value ?? SharedRegularType;
    /// <summary>예약 확보 효과 뒤 다시 읽는 현재 간격이다.</summary>
    public float ReadDelay() => CurrentDelay?.Value ?? Delay;
}

/// <summary>선택된 음향·프로세스 삭제·정기 예약과 자기 삭제의 실제 경계다.</summary>
public sealed record ManaBoltArrivalHooks
{
    /// <summary>현재 볼트 위치와 원문 파일명으로 음향을 재생한다.</summary>
    public Action<float, float, string>? Sound { get; init; }
    /// <summary>해당 TYPE의 현재 포함 프로세스를 모두 제거한다.</summary>
    public Action<int, uint>? RemoveProcesses { get; init; }
    /// <summary>원문 정기 객체 확보의 성공 여부다.</summary>
    public Func<bool>? ReserveRegular { get; init; }
    /// <summary>확보한 정기를 현재 간격으로 실제 부착한다.</summary>
    public Action<int, uint, float>? AddRegular { get; init; }
    /// <summary>대상이 없을 때 볼트를 실제 가상 삭제한다.</summary>
    public Action<int, uint>? Destroy { get; init; }
}

/// <summary>같은 공간과 현재 소유자로 볼트가 전달할 건설 대상을 찾는다.</summary>
public sealed class RawManaBoltArrival
{
    /// <summary>볼트와 후보가 공유하는 실제 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 네 단계 공간 해시다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>finder가 현재 발자국을 읽는 타입 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>선택 위치마다 다시 읽는 현재 전역이다.</summary>
    private readonly ManaBoltArrivalState _state;
    /// <summary>선택된 효과를 호출 끝까지 보존하는 함수 사본이다.</summary>
    private readonly ManaBoltArrivalHooks _hooks;
    /// <summary>다른 월드의 경로와 잘못 연결하지 않도록 현재 풀을 공개한다.</summary>
    public RawSidPool Pool => _pool;
    /// <summary>PATCH 판본과 실제 전체 TYPE 표를 첫 효과 전에 확인한다.</summary>
    public RawManaBoltArrival(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, ManaBoltArrivalState state, ManaBoltArrivalHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188) throw new ArgumentException("마나 볼트 도착 판본/TYPE 오류"); _pool = pool; _hash = hash; _types = types; _state = state; _hooks = hooks with { };
    }
    /// <summary>선택된 하위 경계가 없으면 빈 성공 대신 명시적으로 거부한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("실제 마나 볼트 도착 경계 미연결");
    /// <summary>원문 CRT의 64비트 절삭 후 하위 signed DWORD를 보존한다.</summary>
    private static int Cell(float value) => !float.IsFinite(value) || Math.Abs((double)value) >= 9223372036854775808d ? 0 : unchecked((int)(long)value);
    /// <summary>같은 칸의 abstract·비예측·같은 현재 소유자 후보를 첫 순서로 반환한다.</summary>
    public int Target(int bolt)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(bolt); int x = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[14..])), y = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[18..])); var finder = new RawSquidFinder(_pool, _hash, _types);
        // 현재 후보와 볼트 소유자는 각 탐색 위치에서 다시 읽는다.
        for (int sid = finder.Begin(new(x, y, x, y), 1); sid != 0; sid = finder.Next())
        {
            ReadOnlySpan<byte> candidate = _pool.Slot(sid); if ((candidate[40] & 1) != 0 && (candidate[40] & 8) == 0 && candidate[34] == _pool.Slot(bolt)[34]) return sid;
        }
        return 0;
    }
    /// <summary>현재 위치 음향 뒤 정기 교체·예약 또는 자기 삭제를 원문 순서대로 실행한다.</summary>
    public uint Arrive(int bolt)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(bolt); Need(_hooks.Sound)(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), "sunCannonRaiseLower5.wav");
        if (Target(bolt) != 0)
        {
            Need(_hooks.RemoveProcesses)(bolt, _state.ReadRegularType()); Need(_hooks.RemoveProcesses)(bolt, _state.ReadSharedRegularType()); if (Need(_hooks.ReserveRegular)()) Need(_hooks.AddRegular)(bolt, 1, _state.ReadDelay()); return 1000;
        }
        Need(_hooks.Destroy)(bolt, 0); return 1001;
    }
}
