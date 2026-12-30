// 골렘의 귀환·간헐천 목록 수집과 실제 경로 시각에 따른 후보 평가를 복원한다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 CarrierChoiceState, CarrierChoiceHooks, RawCarrierChoice 형식이 있다.
namespace Netstorm.Core.Original;

// 운반 후보 모듈을 담는 네임스페이스다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.
// 근거: cpppj o/RawCarrierChoice.h/.cpp의 RawCarrierChoice다.

// 후보 평가가 읽는 현재 전역과 원본 임시 metric DWORD다.
public sealed class CarrierChoiceState
{
    /// <summary>AI/비행체가 아니면 거친 점수보다 나은 후보의 경로를 평가한다. 원문 초기값 true다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public bool ComparePaths { get; set; } = true;

    /// <summary>488fb0이 현재 타입 getter 네 개와 비교하는 순서다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public uint[] CardinalTypes { get; set; } = [137, 156, 135, 187];

    /// <summary>540bf8의 마지막에는 float 변환 없이 DWORD를 복사한다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public uint BaselineBits { get; set; } = 0x461c4000u;

    /// <summary>540bfc의 마지막에는 float 변환 없이 DWORD를 복사한다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public uint CurrentMetricBits { get; set; } = 0x461c4000u;
}

// 기존 발자국/BFS/유효성 몸체와 관측용 주소 재배치만 외부 경계로 둔다.
public sealed class CarrierChoiceHooks
{
    /// <summary>현재 TYPE+e0/e4의 speed/turningSpeed를 처음에 한 번 읽는다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public Func<Sid, RawPathPoint>? Movement { get; set; }

    /// <summary>현재 4ade70이며 호출 전 보관한 좌표를 임의 재조회하지 않는다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public Func<Sid, SquidFootprint>? Footprint { get; set; }

    /// <summary>같은 실제 488af0/BFS이며 임시 경로에만 결과를 쓴다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public Action<RawPathRuntime, Sid, RawPathPoint, RawPathPoint, uint>? Search { get; set; }

    /// <summary>기존 4274b0의 현재 소유권/Graph/상태 검사다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public Func<Sid, Sid, bool>? ValidReturn { get; set; }

    /// <summary>기존 427580의 현재 소유권/Graph/상태 검사다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public Func<Sid, Sid, bool>? ValidGeyser { get; set; }

    /// <summary>429420의 반환값을 쓰지 않는 462bc0 호출도 생략하지 않는다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public Func<Sid, uint>? GraphFor { get; set; }

    /// <summary>실제 Carrier.cpp ace/b03 진단이며 복귀 뒤 현재 값을 다시 읽는다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    public Action<uint>? Assertion { get; set; }
}

// 참조하는 현재 Player9/두 목록/시계/검사 전역은 이 객체보다 오래 살아야 한다.
// 근거: cpppj o/RawCarrierChoice.h/.cpp의 RawCarrierChoice다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.
public sealed class RawCarrierChoice
{
    /// <summary>_ftol의 masked invalid signed64 경계다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private const double Int64Boundary = 9223372036854775808.0;

    /// <summary>부모·후보·임시 거리의 같은 물리 저장소다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>현재 genus/surface 플래그를 읽는다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>현재 9개 Player의 귀환점/AI 포인터를 읽는다. 9개 Player의 0xb4 stride다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly byte[] _players;

    /// <summary>55a70c/710/714의 현재 별도 신전·아웃포스트 목록이다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly RawPostPopList _returns;

    /// <summary>5950dc/e0/e4의 현재 간헐천 목록이다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly RawPostPopList _geysers;

    /// <summary>실제 55b4d0 QWORD이며 탐색 뒤 현재 시각을 사용한다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly Func<double> _now;

    /// <summary>실제 5e4794 진단 전역이다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly RawCheckingFlag _checking;

    /// <summary>복원한 일반 접근점 41d530을 재사용한다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly RawBoardTarget _board;

    /// <summary>현재 탐색 설정/타입/임시 metric의 공유 전역이다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly CarrierChoiceState _state;

    /// <summary>실제 큰 하위와 관측용 주소 변환이다. 2026-12-10 R6-live4c26 귀환 선택 본체 이식에서 추가됐다.</summary>
    private readonly CarrierChoiceHooks _hooks;

    /// <summary>PATCH의 물리 폭과 참조 계약을 확인한다.</summary>
    /// <param name="pool">부모·후보·임시 거리의 실제 풀이다.</param>
    /// <param name="types">현재 전체 TYPE 표다.</param>
    /// <param name="players">현재 9개 Player의 귀환점/AI 포인터다. 9개 Player의 0xb4 stride여야 한다.</param>
    /// <param name="returns">현재 별도 신전·아웃포스트 목록이다.</param>
    /// <param name="geysers">현재 간헐천 목록이다.</param>
    /// <param name="now">탐색 뒤 읽는 실제 시각이다.</param>
    /// <param name="checking">실제 진단 전역이다.</param>
    /// <param name="board">복원한 일반 접근점 기하다.</param>
    /// <param name="state">현재 탐색 설정/타입/임시 metric의 공유 전역이다.</param>
    /// <param name="hooks">실제 큰 하위 경계다.</param>
    public RawCarrierChoice(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, byte[] players, RawPostPopList returns, RawPostPopList geysers, Func<double> now, RawCheckingFlag checking, RawBoardTarget board, CarrierChoiceState state, CarrierChoiceHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(returns);
        ArgumentNullException.ThrowIfNull(geysers);
        ArgumentNullException.ThrowIfNull(now);
        ArgumentNullException.ThrowIfNull(checking);
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount || players.Length != 9 * 0xb4)
        {
            throw new ArgumentException("운반 후보의 판본/TYPE/Player9 오류", nameof(pool));
        }

        _pool = pool;
        _types = types;
        _players = players;
        _returns = returns;
        _geysers = geysers;
        _now = now;
        _checking = checking;
        _board = board;
        _state = state;
        _hooks = hooks;
    }

    /// <summary>같은 실제 풀 연결을 확인한다.</summary>
    /// <returns>이 몸체가 쓰는 슬롯 풀이다.</returns>
    public RawSidPool Pool => _pool;

    /// <summary>선택된 실제 하위가 없으면 빈 효과나 성공값으로 바꾸지 않는다.</summary>
    /// <typeparam name="T">장치 대리자 형식이다.</typeparam>
    /// <param name="function">확인할 장치다.</param>
    /// <returns>연결된 장치다.</returns>
    private static T Need<T>(T? function) where T : class => function ?? throw new InvalidOperationException("운반 후보의 실제 하위 미연결");

    /// <summary>0번 슬롯도 물리 범위에는 포함되며 free/dead 필터를 넣지 않는다.</summary>
    /// <param name="number">바꿀 DWORD 후보 값이다.</param>
    /// <returns>물리 SID다.</returns>
    private Sid Number(uint number)
    {
        if (number >= (uint)_pool.Capacity || number > 0xffffu)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "운반 후보의 물리 SID 범위 오류");
        }

        return new Sid(unchecked((ushort)number));
    }

    /// <summary>순수 조회 사이에도 getter 효과가 있을 수 있는 호출 순서를 바꾸지 않는다.</summary>
    /// <param name="sid">조회할 SID다.</param>
    /// <returns>현재 raw 좌표다.</returns>
    private RawPathPoint Position(Sid sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid.Value);
        return new(BitConverter.ToSingle(raw.Slice(14, 4)), BitConverter.ToSingle(raw.Slice(18, 4)));
    }

    /// <summary>원래 BYTE 타입 번호와 같은 표를 읽는다.</summary>
    /// <param name="sid">조회할 SID다.</param>
    /// <returns>현재 TYPE 레코드다.</returns>
    private OriginalTypeRecord Type(Sid sid)
    {
        byte kind = _pool.Slot(sid.Value)[RawSidPool.TypeOffset];
        if (kind >= _types.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "운반 후보의 현재 TYPE 범위 오류");
        }

        return _types[kind];
    }

    /// <summary>처음에 만든 AI bool 사본으로 후보 경로 분기를 결정하지 않는다.</summary>
    /// <param name="sid">조회할 SID다.</param>
    /// <returns>AI가 조종 중이면 참이다.</returns>
    private bool Controlled(Sid sid)
    {
        byte owner = _pool.Slot(sid.Value)[34];
        if (owner == 0)
        {
            return false;
        }

        if (owner > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "운반 후보의 현재 Player 범위 오류");
        }

        return BinaryPrimitives.ReadUInt32LittleEndian(_players.AsSpan((int)owner * 0xb4 + 0xb0, 4)) != 0;
    }

    /// <summary>이 필드는 객체의 실제 임시 scratch이며 할당 여부나 타입으로 쓰기를 막지 않는다.</summary>
    /// <param name="sid">쓸 SID다.</param>
    /// <param name="value">쓸 WORD 값이다.</param>
    private void Metric(Sid sid, ushort value)
    {
        Span<byte> raw = _pool.RawSlot(sid.Value);
        raw[8] = (byte)value;
        raw[9] = (byte)(value >> 8);
    }

    /// <summary>원본 signed count를 보존한다.</summary>
    /// <param name="list">잴 목록이다.</param>
    /// <returns>부호 있는 개수다.</returns>
    private static int Count(RawPostPopList list) => unchecked((int)list.Count);

    /// <summary>41cfc0의 넓은 거리/speed와 _ftol 하위 WORD다. 디컴파일 C에 누락된 428210의 FDIV를 보존한다.</summary>
    /// <param name="first">잴 첫 좌표다.</param>
    /// <param name="second">잴 둘째 좌표다.</param>
    /// <param name="speed">나눌 속도다.</param>
    /// <returns>시간의 하위 WORD다.</returns>
    private static ushort TravelWord(RawPathPoint first, RawPathPoint second, float speed)
    {
        double dx = (double)first.X - second.X, dy = (double)first.Y - second.Y;
        double time = Math.Sqrt(dy * dy + dx * dx) / speed;
        if (!double.IsFinite(time) || time >= Int64Boundary || time < -Int64Boundary)
        {
            return 0;
        }

        return unchecked((ushort)unchecked((ulong)unchecked((long)time)));
    }

    /// <summary>4280a0: WORD 거리→원본 정렬→필요한 임시 경로→엄격한 최소값이다.</summary>
    /// <param name="candidates">평가할 후보 목록이다. 정렬과 WORD 쓰기로 직접 바뀐다.</param>
    /// <param name="anchor">볼 기준 SID다.</param>
    /// <param name="mover">이동자 SID다. 0이거나 범위 밖이면 기본 이동값을 쓴다.</param>
    /// <returns>고른 후보 SID며 없으면 빈 SID다.</returns>
    public Sid Evaluate(RawPostPopList candidates, Sid anchor, Sid mover)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var movement = new RawPathPoint(1f, 90f);
        bool skipProbe = false;
        // 무효 mover의 원본 기본값과 처음에 고정한 탐색 생략 여부다.
        if (mover.Value != 0 && mover.Value < _pool.Capacity)
        {
            movement = Need(_hooks.Movement)(mover);
            skipProbe = Controlled(mover) || (Type(mover).Flags2 & 0x20000u) != 0;
        }

        int index = 0, seen = 0, total = Count(candidates);
        // 첫 순회에서 surface는 진단 후 재검사하고 여전히 surface면 seen을 늘리지 않는다.
        if (total > 0)
        {
            // 점수를 매길 후보를 차례로 골라 평가한다.
            do
            {
                if (index >= candidates.Entries.Length) break;
                if (total != 0)
                {
                    Sid candidate = Number(candidates.Entries[index % total]);
                    if (candidate.Value != 0)
                    {
                        if ((Type(candidate).Flags1 & 0x800u) != 0)
                        {
                            Need(_hooks.Assertion)(0xace);
                        }

                        if ((Type(candidate).Flags1 & 0x800u) == 0)
                        {
                            RawPathPoint point = Position(candidate);
                            SquidFootprint anchorRect = Need(_hooks.Footprint)(anchor);
                            RawPathPoint first = _board.Nearest(anchorRect, point, 1);
                            SquidFootprint rectangle = Need(_hooks.Footprint)(candidate);
                            RawPathPoint second = _board.Nearest(rectangle, first, 1);
                            Metric(candidate, TravelWord(second, first, movement.X));
                            ++seen;
                        }
                    }
                }

                total = Count(candidates);
                ++index;
            } while (seen < total);
        }

        if (candidates.Count > (uint)candidates.Entries.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(candidates), "운반 후보 정렬의 count/capacity 오류");
        }

        // 실제 원본 비교기와 같은 폭·동률·pivot 순서를 쓴다.
        var sorter = new RawCarrierCandidateSort(_pool);
        sorter.Sort(new ArraySegment<uint>(candidates.Entries, 0, (int)candidates.Count));
        float best = 10000f;
        var chosen = new Sid(0);
        index = 0;
        seen = 0;
        total = Count(candidates);
        // 원본의 엄격한 최소값과 두 번째 순회다. 경로 탐색은 거친 WORD 점수가 현재 최소값보다 작을 때만 수행한다.
        if (total > 0)
        {
            // 점수를 매길 후보를 차례로 골라 평가한다.
            do
            {
                if (index >= candidates.Entries.Length) break;
                if (total != 0)
                {
                    Sid candidate = Number(candidates.Entries[index % total]);
                    if (candidate.Value != 0)
                    {
                        ReadOnlySpan<byte> raw = _pool.Slot(candidate.Value);
                        double metric = raw[8] | ((uint)raw[9] << 8);
                        if (_state.ComparePaths && !skipProbe && metric < best)
                        {
                            var temporary = new RawPathRuntime(OriginalEdition.Patch1078);
                            // 원문처럼 매 탐색 전에 count와 5000개 시각을 0으로 만든다.
                            RawPathPoint candidatePoint = Position(candidate), startPoint = Position(anchor);
                            // 둘 다 첫 발자국 효과 전에 보관한다.
                            SquidFootprint candidateRect = Need(_hooks.Footprint)(candidate);
                            RawPathPoint destination = _board.Nearest(candidateRect, startPoint, 1);
                            SquidFootprint anchorRect = Need(_hooks.Footprint)(anchor);
                            RawPathPoint start = _board.Nearest(anchorRect, candidatePoint, 1);
                            byte kind = _pool.Slot(mover.Value)[RawSidPool.TypeOffset];
                            bool cardinal = Array.IndexOf(_state.CardinalTypes, (uint)kind) >= 0;
                            Need(_hooks.Search)(temporary, mover, start, destination, cardinal ? 1u : 0u);
                            if (temporary.Count > 0)
                            {
                                double now = _now();
                                temporary.Prepare(now, now, movement.X, movement.Y, 0);
                                metric = temporary.Time(temporary.Count - 1) - now;
                                _state.CurrentMetricBits = BitConverter.SingleToUInt32Bits((float)((double)movement.X * metric));
                            }
                        }

                        if (metric < best)
                        {
                            best = (float)metric;
                            chosen = candidate;
                        }

                        ++seen;
                    }
                }

                total = Count(candidates);
                ++index;
            } while (seen < total);
        }

        if ((bool)_checking && seen != Count(candidates))
        {
            Need(_hooks.Assertion)(0xb03);
        }

        _state.CurrentMetricBits = _state.BaselineBits;
        return chosen;
    }

    /// <summary>현재 home을 선두에 넣고 outposts의 nonzero 수를 세며 원래 500개 상한과 중복을 유지한다.</summary>
    /// <param name="parent">수집할 부모 SID다.</param>
    /// <returns>고른 귀환 SID며 없으면 빈 SID다.</returns>
    public Sid ChooseReturn(Sid parent)
    {
        byte owner = _pool.Slot(parent.Value)[34];
        if (owner > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(parent), "귀환 후보의 현재 Player 범위 오류");
        }

        var candidates = new RawPostPopList { Entries = new uint[500] };
        uint home = BinaryPrimitives.ReadUInt32LittleEndian(_players.AsSpan((int)owner * 0xb4 + 0x7c, 4));
        if (home != 0 && Need(_hooks.ValidReturn)(parent, Number(home)))
        {
            candidates.Entries[candidates.Count++] = home;
        }

        int index = 0, seen = 0, total = Count(_returns);
        // 빈 항목은 seen을 늘리지 않고 capacity에 도달하면 멈춘다.
        if (total > 0)
        {
            // 귀환 후보를 차례로 평가해 갈 곳을 고른다.
            do
            {
                if (index >= _returns.Entries.Length) break;
                if (total != 0)
                {
                    uint target = _returns.Entries[index % total];
                    if (target != 0)
                    {
                        if (Need(_hooks.ValidReturn)(parent, Number(target)) && candidates.Count < 500)
                        {
                            candidates.Entries[candidates.Count++] = target;
                        }

                        ++seen;
                    }
                }

                total = Count(_returns);
                ++index;
            } while (seen < total);
        }

        return Evaluate(candidates, parent, parent);
    }

    /// <summary>귀환점이 물리 범위 안일 때만 Graph 조회/간헐천 수집을 수행한다.</summary>
    /// <param name="parent">수집할 부모 SID다.</param>
    /// <returns>고른 간헐천 SID며 없으면 빈 SID다.</returns>
    public Sid ChooseGeyser(Sid parent)
    {
        Sid home = ChooseReturn(parent);
        if (home.Value == 0 || home.Value >= _pool.Capacity)
        {
            return new Sid(0);
        }

        _ = Need(_hooks.GraphFor)(parent);
        var candidates = new RawPostPopList { Entries = new uint[500] };
        int index = 0, total = Count(_geysers);
        // 여기서는 nonzero 수가 아니라 원래 index와 count를 비교한다.
        if (total > 0)
        {
            // 간헐천 후보를 차례로 평가해 갈 곳을 고른다.
            do
            {
                if (total != 0)
                {
                    uint target = _geysers.Entries[index % total];
                    if (target != 0 && Need(_hooks.ValidGeyser)(parent, Number(target)) && candidates.Count < 500)
                    {
                        candidates.Entries[candidates.Count++] = target;
                    }
                }

                total = Count(_geysers);
                ++index;
            } while (index < total);
        }

        return Evaluate(candidates, home, parent);
    }
}
