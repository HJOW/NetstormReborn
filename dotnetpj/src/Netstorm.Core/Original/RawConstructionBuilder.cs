using System.Buffers.Binary;

// 원문 건설 사제·자원 운반체의 생성, 경로와 공급원 소비를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>건설 운반에 필요한 현재 TYPE 속도와 프레임 표다.</summary>
public sealed class ConstructionBuilderType
{
    /// <summary>첫 건설 사제 속도다.</summary>
    public float Speed { get; set; }
    /// <summary>공급원이 고르는 운반체 프레임 인덱스다.</summary>
    public uint SourceFrameIndex { get; set; }
    /// <summary>운반체의 방향별 최초 프레임 16개다.</summary>
    public int[] FirstFrames { get; } = new int[16];
}

/// <summary>실제 경로 또는 독립 관측 경로의 현재 도착 시각이다.</summary>
public sealed class ConstructionBuilderPath
{
    /// <summary>독립 관측의 현재 시각 인덱스다.</summary>
    public uint CurrentStep { get; set; }
    /// <summary>독립 관측의 도착 시각 배열이다.</summary>
    public double[] ArrivalTimes { get; set; } = [];
    /// <summary>실제 경로가 있으면 현재 도착 시각을 직접 읽는다.</summary>
    public Func<double>? ReadArrival { get; set; }
    /// <summary>실제 경로 재준비를 선택적으로 빌린다.</summary>
    public Action<float, uint>? Prepare { get; set; }
}

/// <summary>현재 객체 역할과 공급원 목록을 보존하는 건설 전역이다.</summary>
public sealed class ConstructionBuilderState
{
    /// <summary>첫 건설 사제 TYPE다.</summary>
    public uint BuilderType { get; set; }
    /// <summary>자원 운반체 TYPE다.</summary>
    public uint CarrierType { get; set; }
    /// <summary>단어 쓰기 뒤 표면을 통지할 다리 TYPE다.</summary>
    public uint BridgeType { get; set; } = 82;
    /// <summary>기준점 접근의 현재 genus 마스크다.</summary>
    public uint ApproachMask { get; set; }
    /// <summary>운반체 Regular에 전달할 현재 payload다.</summary>
    public float TimerPayload { get; set; } = .05f;
    /// <summary>속도 계산의 현재 게임 시각이다.</summary>
    public double Now { get; set; }
    /// <summary>독립 검사에서 소비하는 같은 현재 공급원 목록이다.</summary>
    public RawPostPopList Sources { get; } = new();
}

/// <summary>실제 생성·경로·자원과 표시의 하위 효과다.</summary>
public sealed record ConstructionBuilderHooks
{
    /// <summary>현재 소유자와 대상의 실제 기준점을 찾는다.</summary>
    public Func<uint, uint, float, float, uint>? Anchor { get; init; }
    /// <summary>TYPE와 flags로 실제 자산을 생성한다.</summary>
    public Func<uint, uint, int>? Create { get; init; }
    /// <summary>같은 자산의 현재 소유자를 지정한다.</summary>
    public Action<int, uint>? SetOwner { get; init; }
    /// <summary>현재 기준점 사각형에서 출발점을 구한다.</summary>
    public Func<float[], float, float, uint, ConstructionNoticePoint>? Approach { get; init; }
    /// <summary>실제 공간에 자산을 놓는다.</summary>
    public Action<int, float, float, uint>? Pop { get; init; }
    /// <summary>현재 자산의 목적지 경로를 시작한다.</summary>
    public Func<int, float, float, ConstructionBuilderPath?>? Move { get; init; }
    /// <summary>첫 경로를 조정한 속도로 다시 준비한다.</summary>
    public Action<ConstructionBuilderPath, float, uint>? Speed { get; init; }
    /// <summary>독립 입력에서 요구 공급원을 선택한다.</summary>
    public Action<float, float, uint, uint>? ChooseSources { get; init; }
    /// <summary>독립 입력에서 선택된 공급원을 정렬한다.</summary>
    public Action<float, float>? SortSources { get; init; }
    /// <summary>현재 다리 TYPE의 단어 변경을 표면에 알린다.</summary>
    public Action<int>? NotifySurface { get; init; }
    /// <summary>Regular 생성 예약의 성공 여부다.</summary>
    public Func<bool>? ReserveTimer { get; init; }
    /// <summary>예약한 Regular를 같은 자산에 부착한다.</summary>
    public Action<int, uint, float>? AddTimer { get; init; }
}

/// <summary>실제 Session 전역을 각 소비 지점에서 읽는 선택적 getter다.</summary>
public sealed record ConstructionBuilderReads
{
    /// <summary>현재 건설 사제 TYPE다.</summary>
    public Func<uint>? BuilderType { get; init; }
    /// <summary>현재 운반체 TYPE다.</summary>
    public Func<uint>? CarrierType { get; init; }
    /// <summary>현재 다리 TYPE다.</summary>
    public Func<uint>? BridgeType { get; init; }
    /// <summary>현재 접근 마스크다.</summary>
    public Func<uint>? ApproachMask { get; init; }
    /// <summary>현재 타이머 payload다.</summary>
    public Func<float>? TimerPayload { get; init; }
    /// <summary>현재 게임 시각이다.</summary>
    public Func<double>? Now { get; init; }
}

/// <summary>cpppj RawConstructionBuilder의 생성·배치·이동과 실패 접두다.</summary>
public sealed class RawConstructionBuilder
{
    /// <summary>기준점과 첫 경로 실패의 원문 반환이다.</summary>
    private const double FailureTime = 5;
    /// <summary>생성과 현재 자산이 공유하는 풀이다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>현재 발자국과 genus 표다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 속도와 운반 프레임 표다.</summary>
    private readonly IReadOnlyList<ConstructionBuilderType> _metadata;
    /// <summary>독립 또는 장기 공급원 상태다.</summary>
    private readonly ConstructionBuilderState _state;
    /// <summary>현재 객체의 외부 효과다.</summary>
    private readonly ConstructionBuilderHooks _hooks;
    /// <summary>연결됐으면 실제 에너지 공급원 목록을 사용한다.</summary>
    private readonly RawEnergySupply? _supply;
    /// <summary>선택된 실제 현재 전역 getter다.</summary>
    private readonly ConstructionBuilderReads _reads;

    /// <summary>첫 효과 전에 판본별 자료 크기와 실제 필수 경계를 확인한다.</summary>
    public RawConstructionBuilder(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<ConstructionBuilderType> metadata, ConstructionBuilderState state, ConstructionBuilderHooks hooks, RawEnergySupply? supply = null, ConstructionBuilderReads? reads = null)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(metadata); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (types.Count != (pool.Edition == OriginalEdition.Patch1078 ? 188 : 171) || metadata.Count != types.Count || hooks.Anchor is null || hooks.Create is null || hooks.SetOwner is null || hooks.Approach is null || hooks.Pop is null || hooks.Move is null || hooks.Speed is null || (supply is null && (hooks.ChooseSources is null || hooks.SortSources is null)) || (supply is not null && !ReferenceEquals(supply.Pool, pool)) || hooks.NotifySurface is null || hooks.ReserveTimer is null || hooks.AddTimer is null) throw new ArgumentException("건설 사제 자료/효과 연결 오류");
        Pool = pool; _types = types; _metadata = metadata; _state = state; _hooks = hooks with { }; _supply = supply; _reads = reads is null ? new() : reads with { };
    }
    /// <summary>DWORD SID를 WORD로 바꾸기 전 실제 풀 범위를 확인한다.</summary>
    private int CheckedSid(uint sid) => sid < Pool.Capacity ? unchecked((ushort)sid) : throw new ArgumentOutOfRangeException(nameof(sid));
    /// <summary>현재 raw TYPE에 해당하는 레코드를 읽는다.</summary>
    private OriginalTypeRecord Type(int sid) { byte type = Pool.Slot(sid)[10]; return type < _types.Count ? _types[type] : throw new ArgumentOutOfRangeException(nameof(sid)); }
    /// <summary>현재 raw TYPE에 해당하는 속도·프레임을 읽는다.</summary>
    private ConstructionBuilderType Metadata(int sid) { byte type = Pool.Slot(sid)[10]; return type < _metadata.Count ? _metadata[type] : throw new ArgumentOutOfRangeException(nameof(sid)); }
    /// <summary>비정렬 좌표를 같은 단정도 비트로 읽는다.</summary>
    private static float Coordinate(ReadOnlySpan<byte> raw, int offset) => BinaryPrimitives.ReadSingleLittleEndian(raw[offset..]);
    /// <summary>유효 좌표와 원문 발자국 크기만 계산한다.</summary>
    private static void Validate(float x, float y, OriginalTypeRecord type)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || type.FootX < 1 || type.FootY < 1 || type.FootX > 256 || type.FootY > 256) throw new ArgumentOutOfRangeException(nameof(type), "건설 사제 좌표/발자국 오류");
    }
    /// <summary>현재 발자국을 지도 범위로 보정해 사각형으로 만든다.</summary>
    private float[] Footprint(int sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid); float x = Coordinate(raw, 14), y = Coordinate(raw, 18); OriginalTypeRecord type = Type(sid); Validate(x, y, type);
        float px = Math.Clamp((float)((double)x + 1 - type.FootX), 1f, 255f), py = Math.Clamp((float)((double)y + 1 - type.FootY), 1f, 255f); bool valid = x > 0 && y > 0 && x < 256 && y < 256;
        return [valid ? Math.Min(x, px) : px, valid ? Math.Min(y, py) : py, valid ? Math.Max(x, px) : px, valid ? Math.Max(y, py) : py];
    }
    /// <summary>대상 발자국 위쪽 가운데를 원문 반올림한다.</summary>
    private ConstructionNoticePoint Destination(int sid)
    {
        float[] r = Footprint(sid); float middle = (float)(((double)r[2] - r[0]) * .5 + r[0]); return new((float)Math.Floor((double)middle + .5), (float)Math.Floor((double)r[1] + .5));
    }
    /// <summary>공급원 위치에서 폭과 높이의 절반을 빼 중심을 구한다.</summary>
    private ConstructionNoticePoint Center(int sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid); float x = Coordinate(raw, 14), y = Coordinate(raw, 18); OriginalTypeRecord type = Type(sid); Validate(x, y, type);
        return new((float)((double)x - type.FootX * .5), (float)((double)y - type.FootY * .5));
    }
    /// <summary>경로 재준비나 운반 이동 뒤 현재 도착 시각을 다시 읽는다.</summary>
    private static double Arrival(ConstructionBuilderPath path) => path.ReadArrival is { } read ? read() : path.CurrentStep < path.ArrivalTimes.Length ? path.ArrivalTimes[path.CurrentStep] : throw new ArgumentOutOfRangeException(nameof(path));
    /// <summary>flags 2로 생성하고 실제 할당된 결과를 확인한다.</summary>
    private int Create(uint type)
    {
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(type)); int sid = _hooks.Create!(type, 2);
        if (sid < 5 || sid >= Pool.Capacity || (Pool.Slot(sid)[11] & 1) != 0) throw new ArgumentException("건설 사제 생성 결과 오류"); return sid;
    }
    /// <summary>현재 공급원 목록에서 처음 0이 아닌 DWORD만 지우고 반환한다.</summary>
    public uint TakeSource()
    {
        if (_supply is not null) return _supply.TakeSource(); RawPostPopList sources = _state.Sources; if (unchecked((int)sources.Count) <= 0) return 0; _ = sources.Items();
        // 매번 첫 항목부터 다시 읽어 경계의 현재 목록 변경을 보존한다.
        for (uint index = 0; index < sources.Count; index++) { uint sid = sources.Storage[(int)index]; if (sid == 0) continue; sources.Storage[(int)index] = 0; return sid; }
        return 0;
    }
    /// <summary>현재 대상·기준점으로 첫 사제와 각 공급원 운반체를 원문 순서로 만든다.</summary>
    public double Move(uint player, int target, uint timeLow, uint timeHigh)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(target); uint anchorValue = _hooks.Anchor!(player, raw[10], Coordinate(raw, 14), Coordinate(raw, 18)); if (anchorValue == 0) return FailureTime;
        int anchor = CheckedSid(anchorValue), first = Create(_reads.BuilderType?.Invoke() ?? _state.BuilderType); _hooks.SetOwner!(first, player);
        ConstructionNoticePoint destination = Destination(target); uint mask = _reads.ApproachMask?.Invoke() ?? _state.ApproachMask, flags = (Type(anchor).Flags2 & mask) != 0 ? mask | 1u : 1u;
        ConstructionNoticePoint start = _hooks.Approach!(Footprint(anchor), destination.X, destination.Y, flags); _hooks.Pop!(first, start.X, start.Y, 0x10);
        ConstructionBuilderPath? path = _hooks.Move!(first, destination.X, destination.Y); if (path is null) return FailureTime;
        double requested = BitConverter.Int64BitsToDouble(unchecked((long)(((ulong)timeHigh << 32) | timeLow)));
        if (requested != 0)
        {
            double arrival = Arrival(path); float speed = Metadata(first).Speed; double now = _reads.Now?.Invoke() ?? _state.Now;
            double rate = Pool.Edition == OriginalEdition.Patch1078 ? ((requested - now) * speed) / (arrival - now) : ((requested - now) / (arrival - now)) * speed;
            _hooks.Speed!(path, (float)rate, 0);
        }
        ReadOnlySpan<byte> current = Pool.Slot(target); int ownerOffset = Pool.Edition == OriginalEdition.Patch1078 ? 34 : 32; string demand = "";
        if (_supply is not null) _ = _supply.Evaluate(Coordinate(current, 14), Coordinate(current, 18), current[10], Pool.Slot(anchor)[ownerOffset], out demand);
        else _hooks.ChooseSources!(Coordinate(current, 14), Coordinate(current, 18), current[10], Pool.Slot(anchor)[ownerOffset]);
        ReadOnlySpan<byte> sorted = Pool.Slot(target);
        if (_supply is not null) _supply.SortSources(demand, Coordinate(sorted, 14), Coordinate(sorted, 18)); else _hooks.SortSources!(Coordinate(sorted, 14), Coordinate(sorted, 18));
        uint index = 0;
        // 첫 경로를 보관하고 각 운반 경로 실패도 다음 공급원 처리를 막지 않는다.
        for (uint value = TakeSource(); value != 0; value = TakeSource())
        {
            int source = CheckedSid(value), carrier = Create(_reads.CarrierType?.Invoke() ?? _state.CarrierType); BinaryPrimitives.WriteUInt16LittleEndian(Pool.AllocatedBytes(carrier)[12..], unchecked((ushort)index));
            if (Pool.Slot(carrier)[10] == (_reads.BridgeType?.Invoke() ?? _state.BridgeType)) _hooks.NotifySurface!(carrier);
            _hooks.SetOwner!(carrier, Pool.Slot(anchor)[ownerOffset]); uint frameIndex = Metadata(source).SourceFrameIndex; ConstructionBuilderType meta = Metadata(carrier);
            if (frameIndex >= meta.FirstFrames.Length) throw new ArgumentOutOfRangeException(nameof(frameIndex));
            Span<byte> carrierRaw = Pool.AllocatedBytes(carrier); if (Pool.Edition == OriginalEdition.Patch1078) BinaryPrimitives.WriteInt32LittleEndian(carrierRaw[36..], meta.FirstFrames[frameIndex]); else carrierRaw[34] = unchecked((byte)meta.FirstFrames[frameIndex]);
            ConstructionNoticePoint position = Center(source); _hooks.Pop!(carrier, position.X, position.Y, 0);
            if (_hooks.ReserveTimer!()) _hooks.AddTimer!(carrier, 0, _reads.TimerPayload?.Invoke() ?? _state.TimerPayload);
            _ = _hooks.Move!(carrier, destination.X, destination.Y); index++;
        }
        return Arrival(path);
    }
}
