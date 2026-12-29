using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 선택된 사정거리 표시를 같은 세션의 실제 월드·총·게임 시계에 연결한다.
namespace Netstorm.Client.Host;

// 실제 세션의 Native 커서 사정거리 표시 결선이다. 2026-12-02 H-1f1b21c2b에서 추가됐다.
public sealed partial class HostSession
{
    /// <summary>같은 세션의 실제 사정거리 표시 논리다. 프로세스보다 오래 살아야 한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private RawCursorRange? _worldCursorRange;

    /// <summary>같은 세션의 실제 사정거리 표시 전역이다. 마나 좌표와 총 표적을 같은 객체로 공유한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private CursorRangeGlobals? _worldCursorRangeGlobals;

    /// <summary>현재 세션이 준비한 사정거리 표시 논리를 빌린다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    public RawCursorRange WorldCursorRange { get { RequireWorldEffectLifetime(); return _worldCursorRange ?? throw new InvalidOperationException("실제 커서 사정거리 미설치"); } }

    /// <summary>같은 실제 풀·TYPE·게임 시계·커서·총에 사정거리 표시 논리를 설치한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    /// <remarks>원문 `RawCampaignSession`의 사정거리 몸체 조립(`RawCursorRange` 생성자·`BindCursorManaWorld` 1331행 공유 월드·1332~1344행 전용 후크)에 대응한다. 생성·중심·표시 후크는 마나와 같은 실제 저장소·총 중심·세션 월드를 빌리며, 사거리·내용물·모드·방향·발자국·발사구·프레임·진단은 같은 실제 총·운반체·모드·프레임 장치를 빌린다. 호출자는 `PrepareNativeCarrierDropWorld`처럼 마나 설치 뒤 실제 선택 전에 한 번 부른다.</remarks>
    public void BuildCursorRangeWorldDevices(Action<uint, string> diagnostic)
    {
        RequireWorldEffectLifetime();
        if (_worldCursorRange is not null) throw new InvalidOperationException("실제 커서 사정거리 중복 설치");
        ArgumentNullException.ThrowIfNull(diagnostic);
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("사정거리 표시의 실제 Native Surface 미연결");
        IReadOnlyList<OriginalTypeRecord> types = FixedPacketNeed(_terrainPopTypes);
        IReadOnlyList<SquidDisplayShape> shapes = FixedPacketNeed(_terrainPopShapes);
        var clock = new SquidProcessState { SharedNow = ProcessTime };
        var coordinates = new CursorManaGlobals { MapLimit = () => Gameplay.WorldCells.Value, RadiusLimit = () => Gameplay.ManaRadius };
        GunTargetState targeting = WorldGunTargetState;
        var globals = new CursorRangeGlobals { Coordinates = coordinates, Targeting = targeting };
        _worldCursorRangeGlobals = globals;
        _worldCursorRange = new RawCursorRange(Pool, types, clock, globals, Gameplay.Cursor, new CursorRangeHooks
        {
            World = new()
            {
                Create = (type, flags) => { RequireCursorRangeWorld(); return storage.CreateAsset(type, flags); },
                Detach = (sid, flags) => { RequireCursorRangeWorld(); UnpopWorldObject(sid, flags); },
                Unpop = (sid, flags) => { RequireCursorRangeWorld(); RepopWorldObject(sid, flags); },
                Position = (sid, x, y, flags) => { RequireCursorRangeWorld(); PopWorldObject(sid, x, y, flags); },
                Destroy = (sid, flags) => { RequireCursorRangeWorld(); DestroyWorldObject(sid, flags); },
                Center = sid => { RequireCursorRangeWorld(); return WorldGunTarget.Center(sid); },
            },
            Scale = UnitScale,
            Range = type =>
            {
                RequireCursorRangeWorld();
                IReadOnlyList<GunTargetType> ranges = WorldGunTargetTypes;
                if (type >= (uint)ranges.Count) throw new ArgumentOutOfRangeException(nameof(type), "현재 사정거리 TYPE 범위 오류");
                return ranges[(int)type].Range;
            },
            FirstContent = parent => { RequireCursorRangeWorld(); return PriestWorld.Carrier.FindContained(parent, 1, 0, 0); },
            Mode = parent => { RequireCursorRangeWorld(); return WorldGunMode.Get(checked((ushort)parent)); },
            CannonDirection = (query, direction) =>
            {
                RequireCursorRangeWorld();
                return WorldGunTarget.CannonDirection(query, direction);
            },
            Footprint = parent => { RequireCursorRangeWorld(); return WorldGunTarget.Footprint(parent, false); },
            DirectionFrame = (sid, direction) =>
            {
                RequireCursorRangeWorld();
                return WorldGunTarget.DirectionFrame(Pool.Slot(sid)[10], direction);
            },
            FiringOffset = (type, frame) =>
            {
                RequireCursorRangeWorld();
                if (type < 70 || type >= (uint)types.Count) throw new ArgumentOutOfRangeException(nameof(type), "실제 사정거리 발사구 자산 범위 오류");
                SquidDisplayShape shape = shapes[(int)type];
                long limit = (long)shape.FrameCount * ((types[(int)type].Flags1 & 0x440000u) != 0 ? 2L : 1L);
                if (frame < 0 || !shape.Loaded || frame >= limit || frame >= shape.Frames.Count) throw new ArgumentOutOfRangeException(nameof(frame), "실제 사정거리 발사구 프레임 범위 오류");
                SquidDisplayFrame current = shape.Frames[frame];
                return (current.MuzzleX, current.MuzzleY);
            },
            FrameRun = (type, variant) =>
            {
                RequireCursorRangeWorld();
                if (type >= (uint)WorldFrames.Length || variant >= 16) throw new ArgumentOutOfRangeException(nameof(type), "실제 사정거리 Run 범위 오류");
                return WorldFrames[(int)type].Run(unchecked((byte)('A' + variant)));
            },
            Diagnostic = (color, text) => { RequireCursorRangeWorld(); diagnostic(color, text); },
        });
    }

    /// <summary>실제 사정거리 표시 프로세스를 같은 Host에 만들어 붙이고 돌려준다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    /// <param name="parent">표시를 붙일 부모 SID다.</param>
    /// <param name="form">고를 Form SID다. 0이면 새로 만든다.</param>
    /// <returns>붙은 실제 프로세스다.</returns>
    /// <remarks>원문 `CreateCursorRangeProcess`의 실제 new/Attach를 같은 세션 Host에 연결한다. Form WORD 범위를 벗어나면 원문과 같이 거부한다.</remarks>
    public CursorRangeProcess ShowCursorRange(int parent, uint form)
    {
        RequireWorldEffectLifetime();
        if (form > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(form), "선택 사정거리 Form WORD 오류");
        RawCursorRange logic = _worldCursorRange ?? throw new InvalidOperationException("실제 커서 사정거리 미설치");
        return RawCursorRange.CreateCursorRangeProcess(PlayerProcesses, logic, parent, unchecked((int)form))
            ?? throw new InvalidOperationException("사정거리 표시의 실제 메모리 확보 실패");
    }

    /// <summary>같은 세션의 사정거리 표시 논리를 지운다. 프로세스는 Kernel 반납이 정리한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    /// <remarks>사용법은 Player 프로세스 반납 때 호출한다. 조회로 새로 만들지 않는다.</remarks>
    private void ReleaseCursorRangeWorld() { _worldCursorRange = null; _worldCursorRangeGlobals = null; }

    /// <summary>준비 전이나 반납 뒤 현재 세션을 빌리지 못하게 한다. 2026-12-02 H-1f1b21c2b에서 추가됐다.</summary>
    private void RequireCursorRangeWorld() { RequireWorldEffectLifetime(); if (_worldCursorRange is null) throw new InvalidOperationException("실제 커서 사정거리 미설치"); }
}
