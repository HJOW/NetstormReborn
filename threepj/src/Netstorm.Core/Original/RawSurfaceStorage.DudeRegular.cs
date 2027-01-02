using System.Buffers.Binary;

// RawSurfaceDudeRegular.cpp의 장기 task/행동·정기와 큰 이동의 실제 Runtime 대여다.
namespace Netstorm.Core.Original;

/// <summary>순수 상태를 복사하지 않고 큰 이동 함수만 현재 전체 Runtime에서 선택한다.</summary>
public sealed class RawSurfaceDudeBindings
{
    /// <summary>현재 부모 TYPE의 실제 이동 프로세스 종류다.</summary>
    public Func<uint, uint>? MovementType { get; set; }
    /// <summary>현재 거주 구역의 실제 출입구다.</summary>
    public Func<int, RawPathPoint>? Entrance { get; set; }
    /// <summary>같은 현재 Notice/실제 경로의 대피 요청이다.</summary>
    public Func<int, RawPathPoint, bool, bool>? Move { get; set; }
    /// <summary>선택한 큰 함수가 끝날 때까지 실제 전체 owner를 보유한다.</summary>
    public Func<object?>? Pin { get; set; }
}
/// <summary>같은 장기 Pool/지도/목록/Host의 Dude 세 본체다.</summary>
public sealed partial class RawSurfaceStorage
{
    /// <summary>현재 큰 이동 묶음만 약하게 공개한다.</summary>
    private WeakReference<RawSurfaceDudeBindings>? _dudeRuntime;
    /// <summary>현재 Host 시계/Regular/WORD를 사용하는 장기 setter다.</summary>
    private RawDudeTask? _nativeDudeTask;
    /// <summary>현재 지도/task/종속과 장기 population의 부모다.</summary>
    private RawDudeBehavior? _nativeDudeBehavior;
    /// <summary>현재 실제 난수/역할/공급원/순환 값을 사용하는 장기 정기다.</summary>
    private RawDudeRegular? _nativeDudeRegular;
    /// <summary>실제 함수/대여만 등록하며 현재 값이나 본체를 초기화하지 않는다.</summary>
    public void BindDudeRuntime(RawSurfaceDudeBindings runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime); if (!UsesNativeTransmissionDevices() || _dudeRuntime is not null && _dudeRuntime.TryGetTarget(out _)) throw new ArgumentException("Dude 실제 현재 Runtime 대여 계약", nameof(runtime)); _dudeRuntime = new(runtime);
    }
    /// <summary>선택된 큰 함수와 같은 묶음/전체 owner를 정상·예외 복귀까지 유지한다.</summary>
    private TResult DudeCall<TResult>(Func<RawSurfaceDudeBindings, TResult> call)
    {
        var current = _dudeRuntime is not null && _dudeRuntime.TryGetTarget(out var selected) ? selected : throw new InvalidOperationException("Dude 실제 현재 이동 Runtime 미연결");
        object owner = (current.Pin ?? throw new InvalidOperationException("Dude 실제 전체 pin 미연결"))() ?? throw new InvalidOperationException("Dude 실제 전체 owner 반납");
        try { return call(current); }
        finally { try { RawRuntimePin.Release(owner); } finally { GC.KeepAlive(current); } }
    }
    /// <summary>동일 원문 표현/파일/행을 현재 공통 진단 장치에 전달한다.</summary>
    private void DudeAssert(uint line) => AssertDisplay(line == 0xde ? "!s.isDead() && !s.isFree()" : line == 0x127 ? "walkSid" : line == 0x9c ? "task == taskFALL" : "0", @".\Dude.cpp", line);
    /// <summary>실제4ac220의 WORD 저장 뒤 현재 TYPE/전체 Bridge 역할을 다시 비교한다.</summary>
    private void SetDudeWord(int sid, uint value)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(Pool.RawSlot(sid)[12..], unchecked((ushort)value)); if (Pool.Slot(sid)[10] == Links.BridgeType) BuildingExecutor().NotifySurface(sid);
    }
    /// <summary>같은 현재 masked Regular와 double 시계/WORD를 장기로 제공한다.</summary>
    public RawDudeTask DudeTask()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("Dude task 실제 Native 장치 미연결");
        return _nativeDudeTask ??= new(Pool, new() { Clock = Processes().State(), Native = true }, RawDudeTask.MakeHostHooks(Pool, Processes().Host(), new()
        {
            Assertion = () => DudeAssert(0x9c), SetWord = SetDudeWord, NotifySurface = sid => BuildingExecutor().NotifySurface(sid),
        }));
    }
    /// <summary>현재 점유 지도/task/종속과 실제 전체 삭제를 같은 장기 부모에 연결한다.</summary>
    public RawDudeBehavior DudeBehavior()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("Dude 부모 실제 Native 장치 미연결");
        return _nativeDudeBehavior ??= new(Pool, Spots, new() { Checking = Checking(), Population = SidLists.Dudes, Native = true }, new()
        {
            Task = (sid, ev, delay) => DudeTask().Set(sid, ev, delay), MovementType = type => DudeCall(current => (current.MovementType ?? throw new InvalidOperationException("Dude 실제 이동 종류 미연결"))(type)),
            Find = (sid, type, index, remove) => new RawContainedLookup(Pool, (form, flags) => DestroyAsset(form, flags)).Find(sid, type, index, remove),
            Destroy = (sid, flags) => DestroyAsset(sid, flags), BasePostDestroy = (sid, flags) => CommonDeletion().PostDestroy(sid, flags), Assertion = DudeAssert,
        });
    }
    /// <summary>450fa0과 순수 하위가 같은 현재 TYPE/난수·역할·공급원/순환을 사용한다.</summary>
    public RawDudeRegular DudeRegular()
    {
        if (!UsesNativeTransmissionDevices()) throw new InvalidOperationException("Dude 정기 실제 Native 장치 미연결");
        if (_nativeDudeRegular is null)
        {
            var state = new DudeRegularState(Checking(), SidLists.Providers, 0) { Native = true, SharedProviderIndex = GameAux().DudeProviderIndexBox, SharedPollEvent = GameAux().DamageRegularEventBox, SharedPathType = GameAux().DudePathTypeBox };
            _nativeDudeRegular = new(Pool, Frames, () => (_resourceDevices.Random ?? throw new InvalidOperationException("Dude 같은 현재 게임 난수 미연결"))(), state, new()
            {
                CheckSpace = sid => DudeBehavior().CheckSpace(sid), FindPath = (sid, type) => checked((ushort)new RawContainedLookup(Pool, (form, flags) => DestroyAsset(form, flags)).Find(sid, type)), Task = (sid, ev, delay) => DudeTask().Set(sid, ev, delay),
                NearestResidence = sid => checked((ushort)RawDudeNotice.NearestResidenceCurrent(Pool, SidLists.Residences, sid)), Entrance = sid => DudeCall(current => (current.Entrance ?? throw new InvalidOperationException("Dude 실제 출입구 미연결"))(sid)),
                Move = (sid, point, quickly) => DudeCall(current => (current.Move ?? throw new InvalidOperationException("Dude 실제 이동 본문 미연결"))(sid, point, quickly)),
                SetFrame = (sid, frame, flags) => FrameExecutor().Set(sid, frame, flags), Unpop = (sid, flags) => UnpopAsset(sid, flags), Pop = (sid, point, flags) => PopAsset(sid, point.X, point.Y, flags), Destroy = (sid, flags) => DestroyAsset(sid, flags), Assertion = DudeAssert, SetWord = (sid, word) => SetDudeWord(sid, word),
            });
        }
        return _nativeDudeRegular;
    }
}
