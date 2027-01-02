using System.Buffers.Binary;

// 원문0041fe90/0041feb0의 현재 방향/강화 후보·게임 난수/실제 프레임·플레어를 복원한다.
namespace Netstorm.Core.Original;

/// <summary>같은 실제 풀/188TYPE·프레임·게임 난수/프레임 지정기를 빌리는 하드너 본체다.</summary>
public sealed class RawBombHardener
{
    /// <summary>시전자/대상의 현재50BYTE 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 자격 genus를 읽는188TYPE다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 방향과 강화 후보의 원문 코드 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>후보가 있을 때만 한 번 소비할 같은 게임 난수다.</summary>
    private readonly GameRandom _random;
    /// <summary>원문4acee0의 실제 표시/공간/프레임 지정기다.</summary>
    private readonly SquidFrame _setter;
    /// <summary>검색 실패에도 호출할 실제 기본 방향 플레어다.</summary>
    private readonly Action<int, int, uint>? _flare;
    /// <summary>동일 PATCH 풀/현재 표/지정기를 검사하고 실제 장치를 빌린다.</summary>
    public RawBombHardener(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, IReadOnlyList<RiftTypeFrames> frames, GameRandom random, SquidFrame setter, Action<int, int, uint>? flare)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(random); ArgumentNullException.ThrowIfNull(setter);
        if (pool.Edition != OriginalEdition.Patch1078 || types.Count != 188 || frames.Count != 188 || !ReferenceEquals(setter.Pool, pool)) throw new ArgumentException("하드너 실제 PATCH 풀/현재 TYPE/프레임 계약 오류");
        _pool = pool; _types = types; _frames = frames; _random = random; _setter = setter; _flare = flare;
    }
    /// <summary>그 위치의 현재 raw TYPE를 확인한다.</summary>
    private int Type(int sid)
    {
        int kind = _pool.Slot(sid)[10]; if (kind >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "하드너 현재 TYPE 범위 오류"); return kind;
    }
    /// <summary>HP/동맹/강화 상태를 추가 검사하지 않고 현재 다리 비트4를 그대로 반환한다.</summary>
    public uint MayTarget(int target) => _types[Type(target)].Flags2 & 4;
    /// <summary>현재 signed 방향의 처음256개 강화 후보 순서만 보관하고 실패 시 난수를 소비하지 않는다.</summary>
    private int ChooseFrame(int target)
    {
        int side = RawPathAnimation.Side(_frames[Type(target)], BinaryPrimitives.ReadInt32LittleEndian(_pool.Slot(target)[36..]));
        IReadOnlyList<RiftFrameCode> codes = _frames[Type(target)].Codes; List<int> candidates = new(256);
        // 후보 상한에 도달해도 원문 전체 코드 순회와 순서를 유지한다.
        for (int i = 0; i < codes.Count; i++)
        {
            RiftFrameCode code = codes[i]; if (code.Side == unchecked((byte)side) && code.Variant == (byte)'P' && (code.Flags & 0x40) != 0 && candidates.Count < 256) candidates.Add(i);
        }
        return candidates.Count == 0 ? -1 : candidates[(int)_random.Next((uint)candidates.Count)];
    }
    /// <summary>QA 제외→현재 방향 강화 검색/실제 프레임 지정→항상 플레어(1,2) 순서다.</summary>
    public void Apply(int parent, int target)
    {
        if (target == BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(parent)[12..])) return;
        int selected = ChooseFrame(target); if (selected != -1) _setter.Set(target, selected, 0);
        Action<int, int, uint> flare = _flare ?? throw new InvalidOperationException("하드너 실제 플레어 미연결"); flare(target, 1, 2);
    }
}
