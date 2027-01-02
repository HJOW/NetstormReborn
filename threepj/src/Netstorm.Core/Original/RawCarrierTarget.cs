// AI 운반 대상의 실제 접근/간헐천 이동/귀환 명령을 같은 경로 시작기에 연결한다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 CarrierTargetHooks, RawCarrierTarget 형식이 있다.
namespace Netstorm.Core.Original;

// 운반 대상 모듈을 담는 네임스페이스다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.
// 근거: cpppj o/RawCarrierTarget.h/.cpp의 RawCarrierTarget다.

// 순수 기하와 현재 raw 조회는 내부에서 수행하고 경로 시작/귀환 후보만 외부에 둔다.
public sealed class CarrierTargetHooks
{
    /// <summary>현재 발자국이다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    public Func<Sid, SquidFootprint>? Footprint { get; set; }

    /// <summary>실제 경로 시작이다. 0이면 실패이며 0이 아니면 시작한 경로 값이다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    public Func<RawPathStartRequest, ulong>? Start { get; set; }

    /// <summary>현재 귀환 후보이다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    public Func<Sid, Sid>? ChooseReturn { get; set; }
}

// 운반체의 대상 접근/간헐천 이동/귀환 명령을 실제 경로 시작에 연결한다.
// 근거: cpppj o/RawCarrierTarget.h/.cpp의 RawCarrierTarget이다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.
public sealed class RawCarrierTarget
{
    /// <summary>간헐천 TYPE 판정의 genus 비트다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    private const uint GeyserGenus = 0x10000000u;

    /// <summary>같은 실제 부모/대상 raw를 읽는 슬롯 풀이다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>현재 대상 TYPE의 flags2를 조회한다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;

    /// <summary>현재 Player AI 포인터를 읽는다. 9개 Player의 0xb4 stride다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    private readonly byte[] _players;

    /// <summary>귀환 wrapper 시작 때 현재 권한을 읽는다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가했다.</summary>
    private readonly Func<bool> _boss;

    /// <summary>실제 접근점 기하다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    private readonly RawBoardTarget _board;

    /// <summary>실제 발자국/경로 시작/귀환 선택이다. 2026-12-10 R6-live4c20 운반 대상 본체 이식에서 추가됐다.</summary>
    private readonly CarrierTargetHooks _hooks;

    /// <summary>같은 PATCH 풀/TYPE/Player와 현재 권한/접근점 기하를 빌린다.</summary>
    /// <param name="pool">현재 부모/대상의 실제 풀이다.</param>
    /// <param name="types">현재 전체 TYPE 표다.</param>
    /// <param name="players">현재 Player AI 포인터다. 9개 Player의 0xb4 stride여야 한다.</param>
    /// <param name="boss">귀환 wrapper 시작 때 읽는 현재 권한이다.</param>
    /// <param name="board">실제 접근점 기하다.</param>
    /// <param name="hooks">실제 발자국/경로 시작/귀환 선택이다.</param>
    public RawCarrierTarget(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, byte[] players, Func<bool> boss, RawBoardTarget board, CarrierTargetHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(boss);
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != OriginalConstructors.TypeCount || players.Length != 9 * 0xb4)
        {
            throw new ArgumentException("운반 대상 이동의 판본/TYPE/Player9 누락", nameof(pool));
        }

        _pool = pool;
        _types = types;
        _players = players;
        _boss = boss;
        _board = board;
        _hooks = hooks;
    }

    /// <summary>도달한 실제 하위 누락을 빈 경로로 대신하지 않는다.</summary>
    /// <typeparam name="T">장치 대리자 형식이다.</typeparam>
    /// <param name="function">확인할 장치다.</param>
    /// <returns>연결된 장치다.</returns>
    private static T Need<T>(T? function) where T : class => function ?? throw new InvalidOperationException("운반 대상 이동의 실제 하위 미연결");

    /// <summary>원문 좌표는 비정렬 float32 두 개다.</summary>
    /// <param name="sid">조회할 SID 값이다.</param>
    /// <returns>현재 raw 좌표다.</returns>
    private RawPathPoint Position(int sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        return new(BitConverter.ToSingle(raw.Slice(14, 4)), BitConverter.ToSingle(raw.Slice(18, 4)));
    }

    /// <summary>owner 0은 즉시 거짓이며 그 외 현재 Player+b0을 읽는다.</summary>
    /// <param name="sid">조회할 SID 값이다.</param>
    /// <returns>AI가 조종 중이면 참이다.</returns>
    private bool Controlled(int sid)
    {
        byte owner = _pool.Slot(sid)[34];
        if (owner == 0)
        {
            return false;
        }

        if (owner > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(sid), "운반 대상 이동의 현재 owner 범위");
        }

        return BinaryPrimitives.ReadUInt32LittleEndian(_players.AsSpan((int)owner * 0xb4 + 0xb0, 4)) != 0;
    }

    /// <summary>첫 접근점 뒤 북/동/남/서 순서로 최대 네 번 재시도한다.</summary>
    /// <param name="parent">이동할 부모 SID다.</param>
    /// <param name="target">목표 SID다.</param>
    /// <param name="replaceStart">대체 시작 값이다.</param>
    /// <param name="helper">보조 값이다.</param>
    /// <returns>시작한 경로 값이며 모두 실패하면 0이다.</returns>
    public ulong StartTarget(Sid parent, Sid target, uint replaceStart, uint helper)
    {
        SquidFootprint rectangle = Need(_hooks.Footprint)(target);
        RawPathPoint point = _board.Nearest(rectangle, Position(parent.Value), 1);
        ulong result = Need(_hooks.Start)(new RawPathStartRequest(parent.Value, point, replaceStart, helper, 0, 0, 0));
        // 첫 시도 실패 뒤 북/동/남/서의 네 변만 순서대로 시도하는 반복문이다.
        for (uint side = 0; side < 7 && result == 0; side += 2)
        {
            result = Need(_hooks.Start)(new RawPathStartRequest(parent.Value, _board.Side(rectangle, side, 1), replaceStart, helper, 0, 0, 0));
        }

        return result;
    }

    /// <summary>두 단일 접근 명령은 발자국 효과 전에 부모 좌표를 보관한다.</summary>
    /// <param name="parent">이동할 부모 SID다.</param>
    /// <param name="target">목표 SID다.</param>
    /// <returns>시작한 경로 값이며 AI 조종 중이면 0이다.</returns>
    public ulong GoReturn(Sid parent, Sid target)
    {
        if (Controlled(parent.Value))
        {
            return 0;
        }

        RawPathPoint source = Position(parent.Value);
        SquidFootprint rectangle = Need(_hooks.Footprint)(target);
        return Need(_hooks.Start)(new RawPathStartRequest(parent.Value, _board.Nearest(rectangle, source, 1), 0, 0, 0, 0, 0));
    }

    /// <summary>free만 검사하고 dead 비트/owner/특정 타입 번호 필터를 추가하지 않는다.</summary>
    /// <param name="parent">이동할 부모 SID다.</param>
    /// <param name="target">간헐천 SID다.</param>
    /// <returns>시작한 경로 값이며 조건 밖이면 0이다.</returns>
    public ulong GoGeyser(Sid parent, Sid target)
    {
        if (Controlled(parent.Value) || (_pool.Slot(target.Value)[RawSidPool.StateOffset] & 1u) != 0)
        {
            return 0;
        }

        uint kind = _pool.Slot(target.Value)[RawSidPool.TypeOffset];
        if (kind >= (uint)_types.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(target), "간헐천 이동 대상 TYPE 범위");
        }

        if ((_types[(int)kind].Flags2 & GeyserGenus) == 0)
        {
            return 0;
        }

        RawPathPoint source = Position(parent.Value);
        SquidFootprint rectangle = Need(_hooks.Footprint)(target);
        return Need(_hooks.Start)(new RawPathStartRequest(parent.Value, _board.Nearest(rectangle, source, 1), 0, 0, 0, 0, 0));
    }

    /// <summary>현재 권한이 꺼져 있으면 StartTarget을 타지 않고 끝낸다.</summary>
    /// <param name="parent">귀환할 부모 SID다.</param>
    /// <returns>시작한 경로 값이며 권한이 없으면 0이다.</returns>
    public ulong GoHome(Sid parent)
    {
        if (Need(_boss)())
        {
            Sid target = Need(_hooks.ChooseReturn)(parent);
            if (target.Value != 0)
            {
                return StartTarget(parent, target, 0, 0);
            }
        }

        return 0;
    }

    /// <summary>같은 실제 풀 연결을 확인한다.</summary>
    /// <returns>이 몸체가 쓰는 슬롯 풀이다.</returns>
    public RawSidPool Pool => _pool;
}
