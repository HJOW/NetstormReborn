using System.Buffers.Binary;

// 다이스에 사제 내용물이 부착될 때 제단 프레임과 원래 소유자 WORD를 갱신한다.
namespace Netstorm.Core.Original;

/// <summary>다이스 내용물 통지가 각 시점에 읽는 현재 전역과 공간 장치다.</summary>
public sealed class DaisContentNoticeHooks
{
    /// <summary>현재 사제 내용물 종류다.</summary>
    public Func<uint>? PriestType { get; set; }
    /// <summary>현재 로컬 플레이어다.</summary>
    public Func<uint>? LocalOwner { get; set; }
    /// <summary>WORD 저장 후 비교할 현재 다리 타입이다.</summary>
    public Func<uint>? BridgeType { get; set; }
    /// <summary>같은 현재 위치의 typed 제단 조회다.</summary>
    public Func<int, int>? FindAltar { get; set; }
    /// <summary>제단의 현재 공간 등록을 해제한다.</summary>
    public Action<int, uint>? Unpop { get; set; }
    /// <summary>프레임과 WORD를 쓴 제단을 재등록한다.</summary>
    public Action<int, uint>? Repop { get; set; }
    /// <summary>로컬 다이스 포획의 원본 명령 큐를 호출한다.</summary>
    public Action<uint, uint, uint>? StopVoice { get; set; }
    /// <summary>WORD setter가 현재 다리 타입에서 선택하는 표면 통지다.</summary>
    public Action<int>? NotifySurface { get; set; }
    /// <summary>장치 변경과 실행 중인 통지의 함수 수명을 분리한다.</summary>
    internal DaisContentNoticeHooks Copy() => (DaisContentNoticeHooks)MemberwiseClone();
}

/// <summary>두 판본의 다이스 VT+24 내용물 통지 본체다.</summary>
public sealed class RawDaisContentNotice
{
    /// <summary>원본 포획 통지 명령이다.</summary>
    private readonly uint _cue;
    /// <summary>같은 객체의 원시 슬롯 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>효과 이후 현재 제단 TYPE으로 다시 읽는 프레임 표다.</summary>
    private readonly IReadOnlyList<RiftTypeFrames> _frames;
    /// <summary>실제 선택된 외부 장치다.</summary>
    private readonly DaisContentNoticeHooks _hooks;
    /// <summary>선택 장치가 없으면 선행 효과를 보존하며 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("다이스 내용물 통지의 선택 장치 미연결");
    /// <summary>같은 풀과 판본의 현재 프레임 표 및 외부 장치를 빌린다.</summary>
    public RawDaisContentNotice(RawSidPool pool, IReadOnlyList<RiftTypeFrames> frames, uint cue, DaisContentNoticeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(frames); ArgumentNullException.ThrowIfNull(hooks);
        if (frames.Count != (pool.Edition == OriginalEdition.Patch1078 ? 188 : 171)
            || (pool.Edition == OriginalEdition.Cd1072 && (hooks.Unpop is null || hooks.Repop is null || hooks.StopVoice is null || hooks.NotifySurface is null)))
            throw new ArgumentException("다이스 내용물 통지의 판본 프레임 표 범위", nameof(frames));
        _pool = pool; _frames = frames; _cue = cue; _hooks = hooks.Copy();
    }
    /// <summary>현재 부모의 실제 다이스 가상표만 판정한다.</summary>
    public bool Handles(int dais) => BinaryPrimitives.ReadUInt32LittleEndian(_pool.Slot(dais)) ==
        (_pool.Edition == OriginalEdition.Patch1078 ? 0x00507950u : 0x00504090u);
    /// <summary>부착 사제의 원래 owner와 O 프레임을 현재 제단에 반영하고 로컬 명령을 보낸다.</summary>
    public void Notice(int dais, int form, uint reason)
    {
        if (!Handles(dais)) throw new ArgumentException("다이스 내용물 통지 부모 가상표 오류", nameof(dais));
        if ((reason & 1) == 0 || BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(form)[18..]) != Need(_hooks.PriestType)()) return;
        int altar = Need(_hooks.FindAltar)(dais);
        if (altar != 0)
        {
            Need(_hooks.Unpop)(altar, 0);
            int type = _pool.Slot(altar)[10];
            if (type >= _frames.Count) throw new ArgumentOutOfRangeException(nameof(altar), "다이스 내용물 통지 제단 TYPE 범위");
            int frame = _frames[type].Run((byte)'O').First;
            Span<byte> raw = _pool.Edition == OriginalEdition.Patch1078 ? _pool.RawSlot(altar) : _pool.AllocatedBytes(altar);
            if (_pool.Edition == OriginalEdition.Patch1078) BinaryPrimitives.WriteInt32LittleEndian(raw[36..], frame);
            else raw[34] = unchecked((byte)frame);
            ushort word = (ushort)(BinaryPrimitives.ReadUInt16LittleEndian(_pool.Slot(form)[12..]) & 127);
            RawSquidWord.Set(_pool, altar, word, Need(_hooks.BridgeType), _hooks.NotifySurface);
            Need(_hooks.Repop)(altar, 0);
        }
        if (_pool.Slot(dais)[_pool.Edition == OriginalEdition.Patch1078 ? 34 : 32] == Need(_hooks.LocalOwner)())
            Need(_hooks.StopVoice)(_cue, 0, 0);
    }
}
