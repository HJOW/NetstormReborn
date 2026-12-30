using System.Buffers.Binary;

// cpppj/src/o/RawNuggetRegular.cpp의 너겟(스톰 크리스탈 조각, VT 0x50dc30) 정기 본체다.
// 왕복 프레임(반짝임)·수명 삭제·발밑이 빈 곳의 낙하를 수행한다. 2026-12-20 2.337에서 추가했다.
namespace Netstorm.Core.Original;

/// <summary>너겟 정기가 빌리는 실제 공간·프레임·난수·예약 효과다. 2026-12-20 2.337에서 추가했다.</summary>
public sealed class NuggetRegularHooks
{
    /// <summary>현재 프레임 쓰기다.</summary>
    public required Action<int, int> SetFrame { get; init; }

    /// <summary>늘어나는 프레임 뒤의 화면 갱신이다.</summary>
    public required Action<int> Refresh { get; init; }

    /// <summary>왕복 끝점의 새 예약 메모리 확보다. 실패하면 난수를 소비하지 않는다.</summary>
    public required Func<bool> Allocate { get; init; }

    /// <summary>[low, high) 범위의 게임 정수 난수다.</summary>
    public required Func<int, int, int> RandomInteger { get; init; }

    /// <summary>확보한 예약을 (객체, 사건, 지연)으로 부착한다.</summary>
    public required Action<int, uint, float> Construct { get; init; }

    /// <summary>현재 가상 삭제다.</summary>
    public required Action<int, uint> Destroy { get; init; }

    /// <summary>현재 객체를 지도에서 뺀다.</summary>
    public required Action<int, uint> Unpop { get; init; }

    /// <summary>객체를 새 좌표에 다시 놓는다.</summary>
    public required Action<int, float, float, uint> Pop { get; init; }

    /// <summary>나머지 사건을 받는 Damageable 정기다.</summary>
    public required Func<int, uint, uint, float, float> Damageable { get; init; }

    /// <summary>타입의 A 구간 프레임 수를 읽는다.</summary>
    public required Func<byte, int> FrameCount { get; init; }
}

/// <summary>너겟 정기의 사건 0~3과 낙하를 처리한다. 2026-12-20 2.337에서 추가했다.</summary>
/// <remarks>사용법: VT가 0x50dc30인 객체의 정기 사건을 <see cref="Handle"/>에 넘긴다. 반환값은 다음 실행까지의 지연이며 음수는 예약 종료다.</remarks>
public sealed class RawNuggetRegular
{
    /// <summary>너겟 객체의 가상 표다.</summary>
    public const uint NuggetVtable = 0x50dc30;

    /// <summary>객체 슬롯을 담은 SID 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>지도 칸마다의 표면 플래그 배열이다.</summary>
    private readonly byte[] _spots;
    /// <summary>보스 상태인지 알려 주는 함수다.</summary>
    private readonly Func<bool> _boss;
    /// <summary>너겟의 정기 처리에서 외부 효과를 맡는 장치다.</summary>
    private readonly NuggetRegularHooks _hooks;

    /// <summary>현재 풀·점유 지도·권한과 효과를 빌린다.</summary>
    /// <param name="pool">현재 객체 풀이다.</param>
    /// <param name="spots">x + 256*y의 점유 표식 지도다.</param>
    /// <param name="boss">낙하 상한에서 삭제를 결정하는 현재 권한이다.</param>
    /// <param name="hooks">공간·프레임·난수·예약 효과다.</param>
    public RawNuggetRegular(RawSidPool pool, byte[] spots, Func<bool> boss, NuggetRegularHooks hooks)
    {
        _pool = pool ?? throw new ArgumentNullException(nameof(pool));
        _spots = spots ?? throw new ArgumentNullException(nameof(spots));
        _boss = boss ?? throw new ArgumentNullException(nameof(boss));
        _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
    }

    /// <summary>현재 객체가 너겟 가상 표인지 확인한다.</summary>
    public bool Handles(int sid) => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(sid)) == NuggetVtable;

    /// <summary>발밑 칸에 지지(표식 2·4)가 없어 떨어질 수 있는지 확인한다. 원본 485fe0이다.</summary>
    public bool CanFall(int sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        uint y = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[18..])), x = Cell(BinaryPrimitives.ReadSingleLittleEndian(raw[14..]));
        uint index = unchecked((y << 8) + x);
        if (index >= _spots.Length) throw new ArgumentOutOfRangeException(nameof(sid), "너겟 지면 조회가 원본 지도 범위를 벗어났습니다");
        return (_spots[index] & 6) == 0;
    }

    /// <summary>count 0의 최초 지연 뒤 사건 0(줄어듦)·1(늘어남)·2(삭제)·3(낙하)과 그 밖의 피해 사건을 처리한다.</summary>
    /// <param name="sid">너겟 객체 번호다.</param>
    /// <param name="ev">정기 사건 번호다.</param>
    /// <param name="count">이 예약의 실행 횟수다.</param>
    /// <param name="payload">예약 때의 지연이다.</param>
    /// <returns>다음 실행까지의 지연이며 음수면 예약을 끝낸다.</returns>
    public float Handle(int sid, uint ev, uint count, float payload)
    {
        if (count == 0) return payload;
        if (ev == 0) return Animate(sid, false);
        if (ev == 1) return Animate(sid, true);
        if (ev == 2) { _hooks.Destroy(sid, 0x100000); return -1.0f; }
        if (ev == 3 && CanFall(sid)) return Fall(sid, unchecked((int)count));
        return _hooks.Damageable(sid, ev, count, payload);
    }

    /// <summary>프레임을 한 칸 옮긴다. 끝점이면 반대 방향 사건을 2~7초 뒤로 새로 예약한다.</summary>
    private float Animate(int sid, bool grow)
    {
        int frame = BinaryPrimitives.ReadInt32LittleEndian(_pool.Slot(sid)[36..]);
        bool endpoint = frame == 0;
        if (grow) endpoint = frame == _hooks.FrameCount(_pool.Slot(sid)[10]) - 1;
        if (endpoint)
        {
            if (_hooks.Allocate())
            {
                float delay = _hooks.RandomInteger(2, 8);
                _hooks.Construct(sid, grow ? 0u : 1u, delay);
            }

            return 0.0f;
        }

        int next = unchecked(BinaryPrimitives.ReadInt32LittleEndian(_pool.Slot(sid)[36..]) + (grow ? 1 : -1));
        _hooks.SetFrame(sid, next);
        if (grow) _hooks.Refresh(sid);
        return 0.1f;
    }

    /// <summary>가속하며 아래로 떨어진다. 100회를 넘으면 권한이 있을 때 삭제한다. 원본 484ec0이다.</summary>
    private float Fall(int sid, int count)
    {
        if ((_pool.Slot(sid)[11] & 2) != 0) return 0.0f;
        if (count > 100)
        {
            if (_boss()) _hooks.Destroy(sid, 0);
            return -1.0f;
        }

        if (count == 10) _pool.RawSlot(sid)[35] = 20;
        ReadOnlySpan<byte> raw = _pool.Slot(sid);
        float x = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]);
        float y = (float)((((double)count * 0.5 + 1.0) * 0.0625) + BinaryPrimitives.ReadSingleLittleEndian(raw[18..]));
        if (254.0f < y) y = 254.0f;
        _hooks.Unpop(sid, 0);
        _hooks.Pop(sid, x, y, 0x40);
        return 0.05f;
    }

    /// <summary>좌표에 0.9999를 더해 0 방향으로 자른 원본 칸 번호다. 범위 밖 값은 0이다.</summary>
    private static uint Cell(float value)
    {
        double adjusted = (double)value + 0.9999f;
        if (!double.IsFinite(adjusted) || adjusted < -9223372036854775808.0 || adjusted >= 9223372036854775808.0) return 0;
        return unchecked((uint)(long)adjusted);
    }
}
