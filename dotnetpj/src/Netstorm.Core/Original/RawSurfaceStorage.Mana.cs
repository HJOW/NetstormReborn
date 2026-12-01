// cpppj/src/client/RawSurfaceMana.cpp의 장기 마나 볼트 도착·정기 장치다.
namespace Netstorm.Core.Original;

/// <summary>같은 Client의 현재 카메라와 실제 위치 음향을 장기 저장소에 빌려준다.</summary>
public sealed record RawSurfaceManaDevices
{
    /// <summary>현재 위치와 원문 파일명의 실제 음향이다.</summary>
    public Action<float, float, string>? Sound { get; init; }
    /// <summary>같은 현재 카메라의 월드→화면 투영이다.</summary>
    public Func<float, float, (int X, int Y)>? Project { get; init; }
    /// <summary>같은 현재 카메라의 화면→월드 역투영이다.</summary>
    public Func<int, int, (float X, float Y)>? Inverse { get; init; }
}

/// <summary>Native 저장소와 같은 현재 물리·프로세스·카메라의 마나 볼트 본체다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>Client가 최초 연결한 실제 카메라와 위치 음향 함수다.</summary>
    private RawSurfaceManaDevices? _manaDevices;
    /// <summary>도착 예약과 정기가 같은 주소로 읽는 장기 간격이다.</summary>
    private readonly FloatBox _manaInterval = new() { Value = .05f };
    /// <summary>현재 화면 간격과 같은 장기 정기 상태다.</summary>
    private ManaBoltRegularState? _manaRegularState;
    /// <summary>같은 실제 finder와 정기 예약을 빌리는 장기 도착이다.</summary>
    private RawManaBoltArrival? _manaArrival;
    /// <summary>같은 실제 프레임·현재 카메라를 쓰는 장기 정기 본체다.</summary>
    private RawManaBoltRegular? _manaRegular;
    /// <summary>도착의 별도 new 예약이며 다른 자원 정기와 섞지 않는다.</summary>
    private RegularProcess? _manaReservation;
    /// <summary>실제 Native의 카메라·음향을 첫 연결에서만 고정한다.</summary>
    public void BindManaDevices(RawSurfaceManaDevices devices)
    {
        ArgumentNullException.ThrowIfNull(devices);
        if (!UsesNativeTransmissionDevices() || _manaDevices is not null || devices.Sound is null || devices.Project is null || devices.Inverse is null) throw new ArgumentException("마나 볼트 실제 최초 카메라/음향 계약 오류");
        _manaDevices = devices with { };
    }
    /// <summary>실제 도착과 정기가 공유하는 같은 장기 간격 owner다.</summary>
    public FloatBox ManaInterval => _manaInterval;
    /// <summary>현재 spacing과 간격을 같은 장기 owner로 유지한다.</summary>
    public ManaBoltRegularState ManaState() => _manaRegularState ??= new() { SharedInterval = _manaInterval };
    /// <summary>도달한 실제 장치가 없으면 빈 성공으로 대체하지 않는다.</summary>
    private static T NeedMana<T>(T? value) where T : class => value ?? throw new InvalidOperationException("마나 볼트 실제 장기 장치 미연결");
    /// <summary>별도 정기 객체를 한 번 확보하며 실제 메모리 실패만 false로 돌린다.</summary>
    private bool ReserveManaRegular()
    {
        if (_manaReservation is not null) throw new InvalidOperationException("마나 볼트 정기 확보 중첩");
        try { _manaReservation = new RegularProcess(0, 0); return true; } catch (OutOfMemoryException) { return false; }
    }
    /// <summary>확보한 동일 객체를 실제 Host에 붙이고 현재 시각에 다음 실행을 설정한다.</summary>
    private void AttachManaRegular(int parent, uint ev, float payload)
    {
        RegularProcess reserved = _manaReservation ?? throw new InvalidOperationException("마나 볼트 정기 확보 누락"); _manaReservation = null; reserved.InitializeReserved(ev, payload);
        RegularProcess attached = Processes().Host().AttachRegular(reserved, parent, false) ?? throw new InvalidOperationException("마나 볼트 실제 정기 부착 실패"); attached.ResetTask(ev, Processes().State().Now); GC.KeepAlive(reserved);
    }
    /// <summary>같은 현재 풀·finder·프로세스 TYPE·예약을 쓰는 도착 본체를 한 번 만든다.</summary>
    public RawManaBoltArrival ManaArrival()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("마나 볼트 Native 도착 미연결");
        if (_manaArrival is null)
        {
            var state = new ManaBoltArrivalState { CurrentRegularType = GameAux().RegularProcessTypeBox, CurrentSharedRegularType = GameAux().SharedRegularProcessTypeBox, CurrentDelay = _manaInterval };
            _manaArrival = new(Pool, Hash, Types, state, new()
            {
                Sound = (x, y, name) => NeedMana(_manaDevices?.Sound)(x, y, name), RemoveProcesses = (sid, type) => RawProcessRemoval.RemoveAttached(Processes().Host(), sid, type),
                ReserveRegular = ReserveManaRegular, AddRegular = AttachManaRegular, Destroy = (sid, flags) => { _ = DestroyAsset(sid, flags); },
            });
        }
        return _manaArrival;
    }
    /// <summary>현재 TYPE의 원문 SHP0 진단을 수행한 뒤 같은 실제 헤더를 읽는다.</summary>
    private SquidDisplayFrame ManaFrameZero(uint type)
    {
        OriginalTypeRecord record = Types[(int)type]; SquidDisplayShape shape = Shapes[(int)type];
        var hooks = new RiftShapeAccessHooks
        {
            TypeNumber = view => view.Token, FrameError = RecordDisplayFrameError, Assertion = AssertDisplay,
            Shape = (selected, frame) =>
            {
                SquidDisplayShape current = Shapes[(int)selected]; if (!current.Loaded || frame < 0 || frame >= current.Frames.Count) throw new ArgumentOutOfRangeException(nameof(frame), "마나 볼트 진단 뒤 실제 SHP 범위");
                SquidDisplayFrame header = current.Frames[frame]; return [header.CellWidth, header.CellHeight];
            },
        };
        _ = RawRiftShapeAccess.ReadFrame(new(type, record.Flags1, shape.FrameCount, shape.Loaded, record.MaxHitPoints), 0, 0, hooks); return Shapes[(int)type].Frames[0];
    }
    /// <summary>같은 도착·시각·프레임과 현재 카메라의 장기 정기 본체를 한 번 만든다.</summary>
    public RawManaBoltRegular ManaRegular()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("마나 볼트 Native 정기 미연결");
        if (_manaRegular is null)
        {
            _manaRegular = new(Pool, Types, Frames, Shapes, ManaArrival(), ManaState(), new()
            {
                SetFrame = (sid, frame, flags) => FrameExecutor().Set(sid, frame, flags), Sound = (x, y, name) => NeedMana(_manaDevices?.Sound)(x, y, name),
                Project = (x, y) => NeedMana(_manaDevices?.Project)(x, y), Inverse = (x, y) => NeedMana(_manaDevices?.Inverse)(x, y),
                Unpop = UnpopAsset, Pop = PopAsset, Destroy = (sid, flags) => { _ = DestroyAsset(sid, flags); }, FrameZero = ManaFrameZero,
            });
        }
        return _manaRegular;
    }
}
