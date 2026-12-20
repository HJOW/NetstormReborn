using System.Buffers;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

// 건설 확정 통지의 예측 정리·최근 배치·실제 배치와 사제 후단을 복원한다.
namespace Netstorm.Core.Original;

/// <summary>통지가 소비하는 현재 소유자·권한·역할과 같은 Client 배치 이력이다.</summary>
public sealed class ConstructionNoticeState
{
    /// <summary>typed 통지가 BYTE 소유자와 비교하는 독립 전체 번호다.</summary>
    public uint LocalPlayer { get; set; }
    /// <summary>독립 입력의 서버 권한이다.</summary>
    public bool Authority { get; set; } = true;
    /// <summary>참이면 로컬 Player의 건설 사제도 다시 이동시킨다.</summary>
    public bool MoveLocalBuilder { get; set; }
    /// <summary>HP 비트 없이도 abstract로 놓는 독립 다이스 TYPE다.</summary>
    public uint DaisType { get; set; } = 165;
    /// <summary>contained 타입 조회에 넘기는 독립 사제 TYPE다.</summary>
    public uint PriestType { get; set; } = 158;
    /// <summary>독립 원문 재생의 최신 순서 다섯 좌표다.</summary>
    public ConstructionNoticePoint[] History { get; } = new ConstructionNoticePoint[5];
    /// <summary>독립 원문 재생의 Tab 순번이다.</summary>
    public uint HistoryCounter { get; set; }
    /// <summary>배치 효과 뒤 현재 서버 권한을 읽는다.</summary>
    public Func<bool>? SharedAuthority { get; set; }
    /// <summary>AI 배치가 요청 중 변경하는 같은 장기 건설 사제 이동 플래그다.</summary>
    public Func<bool>? SharedMoveLocalBuilder { get; set; }
    /// <summary>실제 Client/카메라와 같은40BYTE·Tab 순번 owner다.</summary>
    public ConstructionHistoryState? SharedHistory { get; set; }
    /// <summary>실제 wire 처리의 소비 위치마다 현재 전체 로컬 번호를 읽는다.</summary>
    public Func<uint>? SharedLocalPlayer { get; set; }
    /// <summary>실제 abstract 선택에 쓰는 같은 장기 다이스 TYPE다.</summary>
    public UIntBox? SharedDaisType { get; set; }
    /// <summary>실제 첫 사제 조회 뒤 읽는 같은 장기 사제 TYPE다.</summary>
    public UIntBox? SharedPriestType { get; set; }
    /// <summary>같은 Client 또는 독립 이력 배열을 사본 없이 선택한다.</summary>
    public ConstructionNoticePoint[] CurrentHistory() => SharedHistory?.Points ?? History;
    /// <summary>같은 이력 owner의 Tab 순번만 읽고 쓴다.</summary>
    public uint CurrentHistoryCounter { get => SharedHistory?.Index ?? HistoryCounter; set { if (SharedHistory is { } shared) shared.Index = value; else HistoryCounter = value; } }
    /// <summary>현재 서버 권한을 선택한다.</summary>
    public bool CurrentAuthority() => SharedAuthority?.Invoke() ?? Authority;
    /// <summary>현재 AI 배치의 로컬 건설 사제 이동 플래그를 선택한다.</summary>
    public bool CurrentMoveLocalBuilder() => SharedMoveLocalBuilder?.Invoke() ?? MoveLocalBuilder;
    /// <summary>현재 전체 로컬 번호를 선택한다.</summary>
    public uint CurrentLocalPlayer() => SharedLocalPlayer?.Invoke() ?? LocalPlayer;
    /// <summary>현재 다이스 TYPE를 선택한다.</summary>
    public uint CurrentDaisType() => SharedDaisType?.Value ?? DaisType;
    /// <summary>현재 사제 TYPE를 선택한다.</summary>
    public uint CurrentPriestType() => SharedPriestType?.Value ?? PriestType;
}

/// <summary>같은 실제 정리/배치·사제/건설 시작과 환불/삭제·표시 장치다.</summary>
public sealed record ConstructionNoticeHooks
{
    /// <summary>통지 위치의 로컬 예측 조각을 먼저 지운다.</summary>
    public Action<ConstructionClearRequest>? Clear { get; init; }
    /// <summary>typed SID 메모리와 계산한 abstract로 조각을 놓는다.</summary>
    public Action<ConstructionPlaceRequest>? Place { get; init; }
    /// <summary>전체 Player·첫 SID·도착 시각 두 DWORD로 건설 사제 이동을 요청한다.</summary>
    public Action<uint, int, uint, uint>? MoveBuilder { get; init; }
    /// <summary>현재 Player 소유 사제의 SID WORD를 조회한다.</summary>
    public Func<uint, int>? FindPriest { get; init; }
    /// <summary>현재 사제 TYPE에 해당하는 contained TYPE를 조회한다.</summary>
    public Func<uint, uint>? ContainedType { get; init; }
    /// <summary>다시 조회한 사제에서 지정 contained의 첫 객체를 제거한다.</summary>
    public Action<int, uint>? RemoveContained { get; init; }
    /// <summary>처음 조회한 사제의 현재 이동 불가 상태를 읽는다.</summary>
    public Func<int, bool>? Immobile { get; init; }
    /// <summary>현재 사제 좌표에 가까운 대상 접근점을 플래그7/3으로 찾는다.</summary>
    public Func<int, float, float, uint, ConstructionNoticePoint>? Approach { get; init; }
    /// <summary>거의 올림한 좌표로 같은 사제를 첫 대상에 이동시킨다.</summary>
    public Func<int, float, float, int, bool>? TryMove { get; init; }
    /// <summary>실패한 첫 조각의 현재 TYPE/owner 비용을 환불한다.</summary>
    public Action<uint, uint>? Refund { get; init; }
    /// <summary>환불 뒤 같은 첫 조각을 플래그0으로 삭제한다.</summary>
    public Action<int, uint>? Destroy { get; init; }
    /// <summary>사제 이동이 필요 없는 첫 조각의 자동 건설을 시작한다.</summary>
    public Action<int, uint>? Start { get; init; }
    /// <summary>정상 처리 마지막에 실제 표시 갱신을 요청한다.</summary>
    public Action? Refresh { get; init; }
    /// <summary>고정 scalar/count와 같은 wire의 lazy SID reader를 실제 배치기에 넘긴다.</summary>
    public Action<ConstructionPlaceRequest, uint, Func<uint, ushort>>? ActualPlace { get; init; }
}

/// <summary>4441b0/CD4d1d00의 typed 전체 검사와 실제 현재 BYTE 처리 경계를 보존한다.</summary>
public sealed class RawConstructionNotice
{
    /// <summary>HP가 있는 건물의 abstract 선택 비트다.</summary>
    private const uint HasHp = 0x10;
    /// <summary>별도 건설 사제가 필요한 TYPE 비트다.</summary>
    private const uint NeedsBuilder = 0x8000;
    /// <summary>소유 사제를 접근시키는 대상 genus 마스크다.</summary>
    private const uint PriestTargets = 0x404200;
    /// <summary>조회한 객체가 사제인지 확인하는 genus 비트다.</summary>
    private const uint PriestGenus = 0x200000;
    /// <summary>원문 거의 올림의 단정도 보정값이다.</summary>
    private const float RoundUpBias = 0.9999899864196777f;
    /// <summary>같은 실제 풀을 상위 결합 검사에 공개한다.</summary>
    public RawSidPool Pool { get; }
    /// <summary>같은 현재 TYPE의 flags/group/genus를 읽는다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>현재 권한/역할과 공유 이력 owner다.</summary>
    private readonly ConstructionNoticeState _state;
    /// <summary>생성 시 함수 값으로 복사한 실제 효과다.</summary>
    private readonly ConstructionNoticeHooks _hooks;

    /// <summary>통지의 같은 풀과 판본별 필수 효과를 첫 정리 전에 확인한다.</summary>
    public RawConstructionNotice(RawSidPool pool, IReadOnlyList<OriginalTypeRecord> types, ConstructionNoticeState state, ConstructionNoticeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(state); ArgumentNullException.ThrowIfNull(hooks);
        if (hooks.Clear is null || hooks.Place is null || hooks.MoveBuilder is null || hooks.FindPriest is null || hooks.Immobile is null || hooks.Approach is null || hooks.TryMove is null || hooks.Refund is null || hooks.Destroy is null || hooks.Start is null || hooks.Refresh is null || (pool.Edition == OriginalEdition.Patch1078 && (hooks.ContainedType is null || hooks.RemoveContained is null))) throw new ArgumentException("건설 통지의 필수 효과 연결 오류");
        Pool = pool; _types = types; _state = state; _hooks = hooks with { };
    }

    /// <summary>실제 배치 뒤 현재 조각 TYPE의 genus를 읽는다.</summary>
    private uint Genus(int sid)
    {
        byte type = Pool.Slot(sid)[10]; if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "건설 통지 객체 TYPE 범위"); return _types[type].Flags2;
    }
    /// <summary>x87 넓은 보정 뒤 signed64 절삭의 낮은 signed DWORD를 float로 저장한다.</summary>
    private static float Snap(float value)
    {
        double sum = (double)value + RoundUpBias;
        return !double.IsFinite(sum) || Math.Abs(sum) >= 9223372036854775808d ? 0f : unchecked((int)(uint)(long)sum);
    }
    /// <summary>재시도마다 같은 사제의 현재 좌표로 접근점을 찾고 거의 올림한 이동을 시도한다.</summary>
    private bool Approach(int priest, int target, uint flags)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(priest); ConstructionNoticePoint point = _hooks.Approach!(target, BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), flags);
        return _hooks.TryMove!(priest, Snap(point.X), Snap(point.Y), target);
    }
    /// <summary>같은 이력 배열을 뒤에서 앞으로 밀고 현재 좌표를 최신 칸에 넣는다.</summary>
    private void AddHistory(float x, float y)
    {
        ConstructionNoticePoint[] history = _state.CurrentHistory();
        // 겹친 원문40BYTE 복사와 같이 뒤쪽부터 이동한다.
        for (int index = history.Length - 1; index > 0; index--) history[index] = history[index - 1];
        history[0] = new(x, y); _state.CurrentHistoryCounter = 0;
    }

    /// <summary>SID 전체 선검사 뒤 정리→이력/배치→건설 사제 또는 소유 사제→갱신을 수행한다.</summary>
    public void Handle(ConstructionNotice notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        if (notice.Type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(notice), "건설 통지 TYPE 범위");
        if (notice.Sids.Count == 0 || notice.Sids.Count > 19) throw new ArgumentException("건설 통지 SID 개수 범위", nameof(notice));
        // 잘못된 모든 SID는 정리나 이력 변경 전에 거부한다.
        foreach (ushort sid in notice.Sids) { if (sid == 0) throw new ArgumentException("건설 통지 SID0", nameof(notice)); _ = Pool.Slot(sid).Length; }
        _hooks.Clear!(new(notice.Type, notice.X, notice.Y, notice.Argument, notice.Direction, notice.Player));
        OriginalTypeRecord type = _types[notice.Type]; bool abstractPlacement = ((type.Flags1 & HasHp) != 0 || notice.Type == _state.DaisType) && (notice.Flags & 1) == 0; bool needsBuilder = (type.Flags1 & NeedsBuilder) != 0 && (notice.Flags & 1) == 0;
        if (type.Group != 10 && notice.Player == _state.CurrentLocalPlayer()) AddHistory(notice.X, notice.Y);
        _hooks.Place!(new(notice.Type, notice.X, notice.Y, notice.Argument, notice.Direction, notice.Player, new NoticeSids(notice.Sids).Memory, abstractPlacement ? 1u : 0u, notice.Quality));
        int first = notice.Sids[0];
        if (abstractPlacement)
        {
            if (needsBuilder)
            {
                if (notice.Player != _state.CurrentLocalPlayer() || _state.MoveLocalBuilder) _hooks.MoveBuilder!(notice.Player, first, notice.TimeLow, notice.TimeHigh);
            }
            else if (_state.CurrentAuthority())
            {
                if ((Genus(first) & PriestTargets) != 0)
                {
                    int priest = unchecked((ushort)_hooks.FindPriest!(notice.Player));
                    if (Pool.Edition == OriginalEdition.Patch1078) { uint contained = _hooks.ContainedType!(_state.PriestType); int current = unchecked((ushort)_hooks.FindPriest!(notice.Player)); _hooks.RemoveContained!(current, contained); }
                    bool moved = (Pool.Slot(priest)[11] & 3) == 0 && (Genus(priest) & PriestGenus) != 0 && !_hooks.Immobile!(priest) && (Approach(priest, first, 7) || Approach(priest, first, 3));
                    if (!moved) { ReadOnlySpan<byte> raw = Pool.Slot(first); _hooks.Refund!(raw[10], raw[Pool.Edition == OriginalEdition.Patch1078 ? 34 : 32]); _hooks.Destroy!(first, 0); }
                }
                else _hooks.Start!(first, 0);
            }
        }
        _hooks.Refresh!();
    }

    /// <summary>전체 typed 사본/19개 선검사 없이 같은 현재 wire 필드를 원문 소비 위치에서 읽는다.</summary>
    public void ActualHandle(ReadOnlyMemory<byte> packet)
    {
        if (Pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("실제 건설 wire 통지는 PATCH 전용");
        if (_hooks.ActualPlace is null) throw new InvalidOperationException("실제 건설 통지 ActualPlace 장치 누락");
        var wire = new ConstructionPacketView(packet); uint firstType = wire.Type(), direction = wire.Direction(), argument = wire.Argument();
        if (firstType >= _types.Count) throw new ArgumentOutOfRangeException(nameof(packet), "실제 건설 통지 TYPE 물리 범위");
        OriginalTypeRecord selectedType = _types[(int)firstType]; uint clearPlayer = wire.Player(); float clearY = wire.Y(); uint clearType = wire.Type(); float clearX = wire.X(); _hooks.Clear!(new(clearType, clearX, clearY, argument, direction, clearPlayer));
        uint flags = selectedType.Flags1; bool abstractPlacement = ((flags & HasHp) != 0 || wire.Type() == _state.CurrentDaisType()) && (wire.Flags() & 1) == 0; bool needsBuilder = (flags & NeedsBuilder) != 0 && (wire.Flags() & 1) == 0;
        if (selectedType.Group != 10 && wire.Player() == _state.CurrentLocalPlayer()) AddHistory(wire.X(), wire.Y());
        uint quality = wire.Quality(); Func<uint, ushort> sidReader = wire.SidAt; uint count = wire.SidCount(); float y = wire.Y(); uint player = wire.Player(); float x = wire.X(); uint type = wire.Type();
        _hooks.ActualPlace(new(type, x, y, argument, direction, player, ReadOnlyMemory<ushort>.Empty, abstractPlacement ? 1u : 0u, quality), count, sidReader);
        if (abstractPlacement)
        {
            if (needsBuilder)
            {
                if (wire.Player() != _state.CurrentLocalPlayer() || _state.CurrentMoveLocalBuilder())
                {
                    uint high = wire.TimeHigh(), low = wire.TimeLow(); int first = wire.SidAt(0); uint owner = wire.Player(); _hooks.MoveBuilder!(owner, first, low, high); _hooks.Refresh!(); return;
                }
            }
            else if (_state.CurrentAuthority())
            {
                int first = wire.SidAt(0);
                if ((Genus(first) & PriestTargets) != 0)
                {
                    int priest = unchecked((ushort)_hooks.FindPriest!(wire.Player())); uint contained = _hooks.ContainedType!(_state.CurrentPriestType()); int current = unchecked((ushort)_hooks.FindPriest!(wire.Player())); _hooks.RemoveContained!(current, contained);
                    bool moved = (Pool.Slot(priest)[11] & 3) == 0 && (Genus(priest) & PriestGenus) != 0 && !_hooks.Immobile!(priest) && (Approach(priest, first, 7) || Approach(priest, first, 3));
                    if (!moved) { ReadOnlySpan<byte> raw = Pool.Slot(first); _hooks.Refund!(raw[10], raw[34]); _hooks.Destroy!(first, 0); _hooks.Refresh!(); return; }
                }
                else _hooks.Start!(wire.SidAt(0), 0);
            }
        }
        _hooks.Refresh!();
    }

    /// <summary>typed 목록의 같은 WORD 저장소를 빌려 Place 중 값 변경도 사본 없이 보이게 한다.</summary>
    private sealed class NoticeSids : MemoryManager<ushort>
    {
        /// <summary>원래 통지가 소유하는 같은 SID 목록이다.</summary>
        private readonly List<ushort> _sids;
        /// <summary>목록의 소유권을 옮기지 않고 현재 저장소만 빌린다.</summary>
        public NoticeSids(List<ushort> sids) => _sids = sids;
        /// <summary>생산 코드가 소비할 때 같은 현재 WORD span을 돌려준다.</summary>
        public override Span<ushort> GetSpan() => CollectionsMarshal.AsSpan(_sids);
        /// <summary>관리 코드의 동기 배치 전용 대여라 원시 포인터 고정을 제공하지 않는다.</summary>
        public override MemoryHandle Pin(int elementIndex = 0) => throw new NotSupportedException("건설 통지 SID는 동기 관리 메모리 대여다");
        /// <summary>고정한 원시 메모리가 없으므로 해제할 핀도 없다.</summary>
        public override void Unpin() { }
        /// <summary>원래 통지가 목록을 소유하므로 대여 해제 시 데이터를 버리지 않는다.</summary>
        protected override void Dispose(bool disposing) { }
    }

    /// <summary>같은 풀의 실제 Clear/Place/환불과 선택된 사제 이동 불가를 연결한다.</summary>
    public static ConstructionNoticeHooks MakeHooks(RawSidPool pool, RawConstructionClear clear, RawConstructionPlace place, ConstructionNoticeHooks hooks, RawPriestState? priest = null)
    {
        if (!ReferenceEquals(pool, clear.Pool) || !ReferenceEquals(pool, place.Pool) || (priest is not null && !ReferenceEquals(pool, priest.Pool))) throw new ArgumentException("건설 통지 어댑터 풀 불일치");
        Func<int, bool>? immobile = priest is null ? hooks.Immobile : priest.Immobile;
        return hooks with { Clear = clear.Clear, Place = place.Place, ActualPlace = place.ActualPlace, Refund = place.Refund, Immobile = immobile };
    }
    /// <summary>서버 확정의 typed 직접 처리를 같은 풀의 통지 처리기에 연결한다.</summary>
    public static ConstructionConfirmHooks MakeConfirmHooks(RawSidPool pool, RawConstructionNotice notice, ConstructionConfirmHooks hooks)
    {
        if (!ReferenceEquals(pool, notice.Pool)) throw new ArgumentException("건설 확정 통지 어댑터 풀 불일치");
        ConstructionConfirmHooks result = hooks.Copy(); result.Handle = notice.Handle; return result;
    }
}
