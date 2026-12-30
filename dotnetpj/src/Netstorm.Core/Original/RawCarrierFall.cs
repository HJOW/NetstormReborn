// cpppj/src/o/RawCarrierTask.cpp·RawCarrierFallStart.cpp·RawCarrierFalling.cpp의 운반체 낙하다.
using System.Buffers.Binary;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 CarrierFallHooks, RawCarrierFall 형식이 있다.
namespace Netstorm.Core.Original;

/// <summary>운반체 낙하의 선택된 실제 하위다.</summary>
/// <remarks>2026-12-19 2.304에서 추가했다. 사용법은 같은 월드의 조회·삭제·생성을 채운다.</remarks>
public sealed class CarrierFallHooks
{
    /// <summary>부모에 지정 사건의 정기 프로세스가 있는지 확인한다(4afb40).</summary>
    public Func<int, uint, bool>? HasRegular { get; set; }

    /// <summary>운반체 task(사건 &amp; 0xfff0 == 0x5100) 프로세스를 찾는다(4afbe0).</summary>
    public Func<int, RegularProcess?>? FindTask { get; set; }

    /// <summary>새 task 프로세스를 만들어 부착한다. 마지막 인자는 shared 여부다.</summary>
    public Func<int, uint, bool, RegularProcess?>? ConstructTask { get; set; }

    /// <summary>현재 시각이다.</summary>
    public Func<double>? Now { get; set; }

    /// <summary>TYPE의 이동 프로세스 TYPE이다(488fe0).</summary>
    public Func<uint, uint>? MovementType { get; set; }

    /// <summary>부모의 이동 프로세스를 지운다(4b1a90).</summary>
    public Action<int, uint>? RemoveMovement { get; set; }

    /// <summary>현재 UI 선택을 해제한다(4d5c90).</summary>
    public Action? ClearSelection { get; set; }

    /// <summary>부모의 첫 지정 TYPE 내용물 Form을 찾는다(4b26f0). 없으면 0이다.</summary>
    public Func<int, uint, int>? FindKind { get; set; }

    /// <summary>mask·kind·index 내용물 검색이다(4ac9f0).</summary>
    public Func<int, uint, uint, uint, int>? Find { get; set; }

    /// <summary>새 객체를 만든다(4af530).</summary>
    public Func<uint, uint, int>? Create { get; set; }

    /// <summary>객체의 WORD를 쓴다(4ac220).</summary>
    public Action<int, uint>? SetWord { get; set; }

    /// <summary>객체 소유자를 정한다.</summary>
    public Action<int, uint>? SetOwner { get; set; }

    /// <summary>가상 삭제다.</summary>
    public Action<int, uint>? Destroy { get; set; }

    /// <summary>지도에서 내린다.</summary>
    public Action<int, uint>? Unpop { get; set; }

    /// <summary>지정 좌표에 올린다.</summary>
    public Action<int, float, float, uint>? Pop { get; set; }

    /// <summary>해방한 사제의 낙하 검사다(가상 c8).</summary>
    public Action<int>? FallWalker { get; set; }
}

/// <summary>지면을 잃은 운반체의 낙하 시작·낙하·포획 사제 해방이다.</summary>
/// <remarks>2026-12-19 2.304에서 추가했다. 이 본체가 없어 골렘 등이 서 있던 다리가 무너지면 게임이 종료됐다.
/// 사용법은 낙하 검사가 <see cref="Begin"/>를, 운반체 정기 0x5105가 <see cref="Fall"/>을 부른다.</remarks>
public sealed class RawCarrierFall
{
    /// <summary>운반체 task의 낙하 사건이다.</summary>
    public const uint FallEvent = 0x5105u;

    /// <summary>같은 물리 풀이다.</summary>
    private readonly RawSidPool _pool;

    /// <summary>0xb4바이트 Player 기록이다.</summary>
    private readonly Func<byte[]> _players;

    /// <summary>현재 권한이다.</summary>
    private readonly Func<bool> _boss;

    /// <summary>현재 사제 TYPE이다.</summary>
    private readonly Func<uint> _priestType;

    /// <summary>실제 하위다.</summary>
    private readonly CarrierFallHooks _hooks;

    /// <summary>같은 월드의 풀·Player 기록·권한을 빌린다.</summary>
    /// <param name="pool">PATCH 풀이다.</param>
    /// <param name="players">Player 기록 조회다.</param>
    /// <param name="boss">현재 권한 조회다.</param>
    /// <param name="priestType">현재 사제 TYPE 조회다.</param>
    /// <param name="hooks">실제 하위다.</param>
    public RawCarrierFall(RawSidPool pool, Func<byte[]> players, Func<bool> boss, Func<uint> priestType, CarrierFallHooks hooks)
    {
        _pool = pool ?? throw new ArgumentNullException(nameof(pool));
        _players = players ?? throw new ArgumentNullException(nameof(players));
        _boss = boss ?? throw new ArgumentNullException(nameof(boss));
        _priestType = priestType ?? throw new ArgumentNullException(nameof(priestType));
        _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        if (pool.Edition != OriginalEdition.Patch1078) throw new ArgumentException("운반체 낙하는 PATCH 전용이다", nameof(pool));
    }

    /// <summary>낙하를 시작한다. 이미 낙하 중이면 바로 참이다(4287d0).</summary>
    /// <param name="parent">운반체 번호다.</param>
    public bool Begin(int parent)
    {
        if (Need(_hooks.HasRegular)(parent, FallEvent)) return true;
        if (_boss())
        {
            uint movement = Need(_hooks.MovementType)(_pool.Slot(parent)[10]);
            Need(_hooks.RemoveMovement)(parent, movement);
        }
        if ((_pool.Slot(parent)[40] & 4) != 0) Need(_hooks.ClearSelection)();
        int form = Need(_hooks.FindKind)(parent, _priestType());
        if (form != 0)
        {
            float x = AlmostCeil(ReadFloat(parent, 14)), y = AlmostCeil(ReadFloat(parent, 18));
            int at = (_pool.Slot(form)[12] & 0x7f) * 0xb4;
            byte[] players = _players();
            if (at + 0xb4 > players.Length) throw new InvalidOperationException("운반체 사제 복귀 Player 범위 오류");
            // 잡혀 있던 사제의 이전 소유자에게 복귀 좌표를 남긴다.
            BinaryPrimitives.WriteSingleLittleEndian(players.AsSpan(at + 0xa8), x);
            BinaryPrimitives.WriteSingleLittleEndian(players.AsSpan(at + 0xac), y);
            if (_boss()) ReleasePriest(parent);
        }
        SetTask(parent, FallEvent, 0.0f);
        return true;
    }

    /// <summary>낙하 한 단계다. 100회를 넘으면 사제를 해방하고 삭제한다(426ef0).</summary>
    /// <param name="parent">운반체 번호다.</param>
    /// <param name="count">정기 실행 횟수다.</param>
    public float Fall(int parent, uint count)
    {
        int signedCount = unchecked((int)count);
        if (signedCount > 100)
        {
            if (!_boss()) return 1.0f;
            if (Need(_hooks.Find)(parent, 0x20u, _priestType(), 0) != 0) ReleasePriest(parent);
            Need(_hooks.Destroy)(parent, 0);
            return -1.0f;
        }
        if (signedCount == 10) _pool.AllocatedBytes(parent)[35] = 20;
        float x = ReadFloat(parent, 14);
        float y = (float)((signedCount * 0.5 + 1.0) * 0.0625 + ReadFloat(parent, 18));
        if (254.0f < y) y = 254.0f;
        Need(_hooks.Unpop)(parent, 0);
        Need(_hooks.Pop)(parent, x, y, 0x40u);
        return 0.05f;
    }

    /// <summary>잡혀 있던 사제를 이전 소유자의 복귀 좌표에 되살린다(426c80).</summary>
    /// <param name="parent">운반체 번호다.</param>
    public void ReleasePriest(int parent)
    {
        if (!_boss()) return;
        int source = Need(_hooks.FindKind)(parent, _priestType());
        if (source == 0) return;
        int priest = Need(_hooks.Create)(_priestType(), 0);
        Need(_hooks.SetWord)(priest, BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(source)[12..]));
        Need(_hooks.SetOwner)(priest, 0);
        int at = (_pool.Slot(source)[12] & 0x7f) * 0xb4;
        byte[] players = _players();
        float x = BinaryPrimitives.ReadSingleLittleEndian(players.AsSpan(at + 0xa8));
        float y = BinaryPrimitives.ReadSingleLittleEndian(players.AsSpan(at + 0xac));
        Need(_hooks.Pop)(priest, x, y, 0);
        Need(_hooks.FallWalker)(priest);
        Need(_hooks.Destroy)(source, 0);
    }

    /// <summary>운반체 task를 새로 만들거나 갱신한다. 낙하 중인 task는 유지한다(426db0).</summary>
    /// <param name="parent">운반체 번호다.</param>
    /// <param name="task">사건 번호다.</param>
    /// <param name="delay">지연 시간이다.</param>
    public void SetTask(int parent, uint task, float delay)
    {
        RegularProcess? process = Need(_hooks.FindTask)(parent);
        uint effective = task;
        if (process is null)
        {
            process = Need(_hooks.ConstructTask)(parent, task, task != FallEvent)
                ?? throw new InvalidOperationException("운반체 task 생성 실패");
            process.SetNextTime(delay + Need(_hooks.Now)());
            return;
        }
        if (process.Event() == FallEvent) effective = FallEvent;
        process.ResetTask(effective, delay + Need(_hooks.Now)());
    }

    /// <summary>원본의 거의 올림(41d7a0)이다.</summary>
    private static float AlmostCeil(float value)
    {
        double adjusted = value + (double)0.99999f;
        return double.IsFinite(adjusted) ? (int)adjusted : 0.0f;
    }

    /// <summary>비정렬 좌표를 읽는다.</summary>
    private float ReadFloat(int sid, int at) => BinaryPrimitives.ReadSingleLittleEndian(_pool.Slot(sid)[at..]);

    /// <summary>선택된 하위의 연결을 확인한다.</summary>
    private static T Need<T>(T? hook) where T : class => hook ?? throw new InvalidOperationException("운반체 낙하 실제 하위 미연결");
}
