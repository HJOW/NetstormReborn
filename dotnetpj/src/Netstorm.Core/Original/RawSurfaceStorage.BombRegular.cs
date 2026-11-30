using System.Buffers.Binary;

// RawSurfaceBomb.cpp의 현재 권한·실제 검색 메모리·약한 Runtime과 장기 정기를 연결한다.
namespace Netstorm.Core.Original;

/// <summary>실제 플레어/대상 검색/수신과 전체 Runtime 보유 경계다. Native Client는 장기 소유하며 현재 Session을 조회한다.</summary>
public sealed class RawSurfaceBombBindings
{
    /// <summary>현재 사제의 실제 시전 플레어 본체다.</summary>
    public Action<int, uint, uint>? Notice { get; set; }
    /// <summary>실제 확보100DWORD에 현재 순서의 대상 SID를 쓴다.</summary>
    public BombRegularTargets? Targets { get; set; }
    /// <summary>같은 패킷을 현재 전체 효과 수신기로 보낸다.</summary>
    public Action<uint, uint, ReadOnlyMemory<byte>>? Receive { get; set; }
    /// <summary>선택된 효과의 정상/예외 복귀까지 실제 전체 Runtime을 보유한다.</summary>
    public Func<object?>? Pin { get; set; }
}

/// <summary>같은 실제 Client의 현재 TYPE/권한과 약한 후단을 보유하는 장기 주문 정기 owner다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>현재 실제41e6a0에 연결된 열여섯 원문 가상표다.</summary>
    private static readonly uint[] ConnectedBombTables = [0x503188, 0x5026a0, 0x502778, 0x502840, 0x502908, 0x502b70, 0x5029d0, 0x502aa8, 0x5030c0, 0x502448, 0x502370, 0x502510, 0x5025d8, 0x502e68, 0x502f30, 0x502ff8];
    /// <summary>현재 후단만 약하게 빌리며 오래된 World를 소유하지 않는다.</summary>
    private WeakReference<RawSurfaceBombBindings>? _bombRuntime;
    /// <summary>같은 장기 권한/로컬 Player와 최초 BSS WORD0 헤더다.</summary>
    private BombRegularState? _bombRegularState;
    /// <summary>실제 검색에서 사용 중인400BYTE 배열의 중첩 확보 스택이다.</summary>
    private readonly List<uint[]> _bombSearchMemory = [];
    /// <summary>World 교체 뒤에도 유지되는 같은 실제 정기 본체다.</summary>
    private RawBombRegular? _bombRegular;

    /// <summary>Native 현재 후단의 중복 설치를 거부하고 게임 상태는 초기화하지 않는다.</summary>
    public void BindBombRuntime(RawSurfaceBombBindings runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        if (!UsesNativeTransmissionDevices() || (_bombRuntime is not null && _bombRuntime.TryGetTarget(out _))) throw new ArgumentException("현재 Bomb 후단 대여 중복/누락", nameof(runtime));
        _bombRuntime = new(runtime);
    }
    /// <summary>같은 자기 대여만 결정적으로 반납하며 장기 본체/메모리를 지우지 않는다.</summary>
    public void ReleaseBombRuntime(RawSurfaceBombBindings runtime)
    {
        if (!ReferenceEquals(CurrentBombRuntime(), runtime)) throw new ArgumentException("같은 현재 Bomb 후단 반납 필요", nameof(runtime));
        _bombRuntime = null;
    }
    /// <summary>선택 위치에서 살아 있는 실제 후단만 요구한다.</summary>
    private RawSurfaceBombBindings CurrentBombRuntime() => _bombRuntime is not null && _bombRuntime.TryGetTarget(out var current) ? current : throw new InvalidOperationException("장기 Bomb의 실제 현재 Runtime 미연결");
    /// <summary>도달한 미연결 효과만 실패하며 이전 원문 효과를 되돌리지 않는다.</summary>
    private static T NeedBomb<T>(T? callback) where T : Delegate => callback ?? throw new InvalidOperationException("장기 Bomb의 실제 선택 하위 미연결");
    /// <summary>소비 시점에 같은 권한과 현재 전체 로컬 owner를 읽고 값 사본을 만들지 않는다.</summary>
    public BombRegularState BombState()
    {
        if (!UsesNativeTransmissionDevices() || Pool.Edition != OriginalEdition.Patch1078) throw new InvalidOperationException("장기 Bomb의 실제 PATCH Client 장치 미연결");
        return _bombRegularState ??= new()
        {
            Effect = new(0x5f, 1, 0), CurrentBoss = () => Authority().Boss,
            CurrentLocalOwner = () => NeedBomb(_postPopDevices.LocalOwner)(),
        };
    }
    /// <summary>현재 VT가 실제 연결된 열여섯 몸체 중 하나인지 판정한다.</summary>
    public bool HasBombRegular(int sid) => Pool.Edition == OriginalEdition.Patch1078 && Array.IndexOf(ConnectedBombTables, BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid))) >= 0;
    /// <summary>누락/예외 후 실제 미반납 검색 배열의 개수다.</summary>
    public int BombSearchReservations() => _bombSearchMemory.Count;
    /// <summary>방금 실제 확보한 같은100DWORD를 빌린다. 호출자 Span과의 별칭을 유지하며 복사하지 않는다.</summary>
    public Memory<uint> BombSearchBuffer() => _bombSearchMemory.Count > 0 ? _bombSearchMemory[^1] : throw new InvalidOperationException("장기 Bomb의 실제 확보 검색 배열 미연결");
    /// <summary>선택한 실제 시전 플레어와 전체 owner를 복귀까지 보유한다.</summary>
    private void BombNotice(int sid, uint count, uint ev)
    {
        var current = CurrentBombRuntime(); object owner = NeedBomb(current.Pin)() ?? throw new InvalidOperationException("Bomb의 실제 전체 Runtime owner 반납");
        try { NeedBomb(current.Notice)(sid, count, ev); }
        // 원문 weak.lock의 현재 묶음도 호출 대여의 반납이 끝날 때까지 보유한다.
        finally { try { RawRuntimePin.Release(owner); } finally { GC.KeepAlive(current); } }
    }
    /// <summary>방금 확보한 같은 배열에 실제 현재 후단이 대상 목록을 쓴다.</summary>
    private uint BombTargets(int sid, Span<uint> targets)
    {
        var current = CurrentBombRuntime(); object owner = NeedBomb(current.Pin)() ?? throw new InvalidOperationException("Bomb의 실제 전체 Runtime owner 반납");
        try { return NeedBomb(current.Targets)(sid, targets); }
        // 선택된 묶음은 자기 반납/교체 중에도 현재 호출의 마지막 정리까지 유지한다.
        finally { try { RawRuntimePin.Release(owner); } finally { GC.KeepAlive(current); } }
    }
    /// <summary>방송 뒤 같은 패킷/현재 owner를 실제 수신기에 전달한다.</summary>
    private void BombReceive(uint player, uint connection, ReadOnlyMemory<byte> packet)
    {
        var current = CurrentBombRuntime(); object owner = NeedBomb(current.Pin)() ?? throw new InvalidOperationException("Bomb의 실제 전체 Runtime owner 반납");
        try { NeedBomb(current.Receive)(player, connection, packet); }
        // 원문 현재 shared_ptr와 실제 Runtime owner의 중첩 수명을 보존한다.
        finally { try { RawRuntimePin.Release(owner); } finally { GC.KeepAlive(current); } }
    }
    /// <summary>현재 프레임/최초 시전 시간과 실제 확보/송수신을 같은 전체 정기에 연결한다.</summary>
    public RawBombRegular BombRegular()
    {
        if (_bombRegular is null)
        {
            _ = BombCastTimes();
            _bombRegular = new(Pool, BombState(), new()
            {
                Notice = BombNotice,
                Frame = (sid, frame, flags) => FrameExecutor().Set(sid, unchecked((int)frame), flags),
                Animate = (sid, delta, flags) => new RawFrameAdvance(Pool, Frames, FrameExecutor()).Advance(sid, unchecked((int)delta), flags),
                Allocate = bytes =>
                {
                    if (bytes != 400) throw new InvalidOperationException("장기 Bomb의 원문 검색 할당 크기 불일치");
                    try { _bombSearchMemory.Add(new uint[100]); return true; } catch (OutOfMemoryException) { return false; }
                },
                TargetBuffer = BombSearchBuffer,
                Targets = BombTargets, Broadcast = BroadcastAssetPacket, Receive = BombReceive,
                Release = bytes =>
                {
                    if (bytes != 400 || _bombSearchMemory.Count == 0) throw new InvalidOperationException("장기 Bomb의 실제 검색 메모리 해제 순서 오류");
                    _bombSearchMemory.RemoveAt(_bombSearchMemory.Count - 1);
                },
            }, type =>
            {
                if (type >= Frames.Count) throw new ArgumentOutOfRangeException(nameof(type), "장기 Bomb의 현재 TYPE 물리 범위");
                return new(Frames[(int)type].Run((byte)'A').First, BombCastTimes()[type]);
            });
        }
        return _bombRegular;
    }
}
