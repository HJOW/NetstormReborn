using System.Buffers.Binary;

// 사제 의식의 604 프레임을 현재 코드표와 실제 정기·음향 장치에 연결한다.
namespace Netstorm.Core.Original;

/// <summary>사제 604에서 사용하는 실제 프레임·사건 조회·위치 음향이다.</summary>
public sealed class PriestRitualFrameHooks
{
    /// <summary>현재 프레임 지정 장치다.</summary>
    public Action<int, int, uint>? SetFrame { get; set; }
    /// <summary>현재 사제의 605 사건 유무를 조회한다.</summary>
    public Func<int, uint, bool>? EventExists { get; set; }
    /// <summary>현재 좌표에 위치 음향을 요청한다.</summary>
    public Action<float, float, string, uint>? PlayAt { get; set; }
    /// <summary>생성 후 외부 훅 교체가 이 본체에 영향을 주지 않도록 복사한다.</summary>
    internal PriestRitualFrameHooks Copy() => (PriestRitualFrameHooks)MemberwiseClone();
}

/// <summary>10.78 사제 604의 현재 프레임 진행과 위치 음향을 처리한다.</summary>
public sealed class RawPriestRitualFrame
{
    /// <summary>좌표와 현재 프레임을 읽는 동일한 실제 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 타입별 프레임 코드표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>생성 시 확보한 실제 하위 장치다.</summary>
    private readonly PriestRitualFrameHooks _hooks;

    /// <summary>패치판 타입표와 세 필수 장치를 검증하고 같은 풀을 빌린다.</summary>
    public RawPriestRitualFrame(RawSidPool pool, IReadOnlyList<RiftTypeFrames> frames, PriestRitualFrameHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(frames);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || frames.Count != 188
            || hooks.SetFrame is null || hooks.EventExists is null || hooks.PlayAt is null)
            throw new ArgumentException("사제604 판본/현재표/필수 효과 오류");
        _pool = pool;
        _frames = frames;
        _hooks = hooks.Copy();
    }

    /// <summary>K~O 구간의 다음 프레임을 계산하고 605가 없을 때 지정 위치 음향을 재생한다.</summary>
    public float Tick(int priest)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(priest);
        int type = raw[10];
        if (type >= _frames.Count) throw new ArgumentOutOfRangeException(nameof(priest), "사제604 현재 TYPE 범위");
        uint current = BinaryPrimitives.ReadUInt32LittleEndian(raw[36..]);
        int direction = RawPathAnimation.Direction(_frames[type], unchecked((int)current));
        if (direction <= 9 || direction >= 15) return 0;
        var run = _frames[type].Run((byte)('A' + direction));
        uint first = unchecked((uint)run.First);
        uint next = unchecked(current + 1);
        if (unchecked((int)(next - first)) >= run.Count) next = unchecked(first + 4);
        if (next == unchecked(first + 14) && !_hooks.EventExists!(priest, 605))
        {
            // 사건 조회 중 객체가 바뀔 수 있으므로 좌표는 다시 읽는다.
            ReadOnlySpan<byte> after = _pool.Slot(priest);
            _hooks.PlayAt!(BinaryPrimitives.ReadSingleLittleEndian(after[14..]),
                BinaryPrimitives.ReadSingleLittleEndian(after[18..]), "beamOver03.wav", 0);
        }
        _hooks.SetFrame!(priest, unchecked((int)next), 0);
        return 0.08f;
    }
}
