using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

// 건설 사제와 운반체가 같은 실제 에너지·경로·생성/정기 장치를 사용하도록 연결한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 World의 건설 Builder와 현재 경로 대여다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Session의 실제 건설 운반 본체다.</summary>
    private RawConstructionBuilder? _worldConstructionBuilder;
    /// <summary>생성 예약부터 부착까지 보관할 실제 Regular다.</summary>
    private RegularProcess? _builderPendingRegular;
    /// <summary>같은 SID에 대한 현재 경로 뷰를 안정된 객체로 보존한다.</summary>
    private readonly Dictionary<int, ConstructionBuilderPath> _builderPaths = [];
    /// <summary>원문 005424b8의 현재 접근점 genus 마스크다.</summary>
    public UIntBox BuilderApproachMask { get; } = new() { Value = 0x50444200 };
    /// <summary>준비한 실제 Builder만 빌린다.</summary>
    public RawConstructionBuilder WorldConstructionBuilder { get { RequireConstructionBuilderWorld(); return _worldConstructionBuilder!; } }

    /// <summary>동일 TYPE/AST·현재 에너지/경로와 실제 생성·소유권·정기 장치를 준비한다.</summary>
    public void BuildConstructionBuilderWorldDevices(ClientConstructionGlobals owner, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(owner); ArgumentNullException.ThrowIfNull(definitions); RequireConstructionPlaceWorld();
        if (_worldConstructionBuilder is not null) throw new InvalidOperationException("실제 건설 Builder 중복 설치");
        if (!ReferenceEquals(owner, _worldConstructionFailureOwner)) throw new ArgumentException("건설 Builder의 같은 Client owner 필요", nameof(owner));
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("건설 Builder의 실제 저장소 미연결");
        if (storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(definitions, source.Definitions)) throw new ArgumentException("건설 Builder의 같은 TYPE/AST 필요", nameof(definitions));
        RequireNativeEnergyWorld(); _ = PathStarter; RawSquidFactory factory = _fortFactory ?? throw new InvalidOperationException("건설 Builder 공장 미연결");
        _ = _playerOwner ?? throw new InvalidOperationException("건설 Builder 소유권 미연결"); _ = _fortBuilding ?? throw new InvalidOperationException("건설 Builder 표면 미연결");
        var metadata = new ConstructionBuilderType[storage.Types.Count];
        // 내장 타입까지 현재 원소와 원문의 16방향 최초 프레임을 같은 번호로 보관한다.
        for (int type = 0; type < metadata.Length; type++)
        {
            var item = new ConstructionBuilderType { SourceFrameIndex = unchecked((uint)storage.Types[type].Theme) };
            // 실제 프레임 Run의 없는 값 -1도 보존한다.
            for (int direction = 0; direction < item.FirstFrames.Length; direction++) item.FirstFrames[direction] = WorldFrames[type].Run((byte)('A' + direction)).First;
            if (type >= 70 && type < 70 + definitions.Count) item.Speed = (float)(definitions[type - 70].Number("speed") ?? 0);
            metadata[type] = item;
        }
        var reads = new ConstructionBuilderReads
        {
            BuilderType = () => { RequireConstructionBuilderWorld(); return PathStartState.TeleportType; },
            CarrierType = () => { RequireConstructionBuilderWorld(); return PathStartState.ManaBoltType; },
            BridgeType = () => { RequireConstructionBuilderWorld(); return BridgeState.BridgeType; },
            ApproachMask = () => { RequireConstructionBuilderWorld(); return BuilderApproachMask.Value; },
            TimerPayload = () => { RequireConstructionBuilderWorld(); return .05f; },
            Now = () => { RequireConstructionBuilderWorld(); return PlayerProcessClock.Now; },
        };
        var hooks = new ConstructionBuilderHooks
        {
            Anchor = (player, type, x, y) => { RequireConstructionBuilderWorld(); return owner.LocateAnchor(player, type, x, y); },
            Create = (type, flags) => { RequireConstructionBuilderWorld(); return factory.Create(type, (SidAllocation)flags); },
            SetOwner = (sid, player) => { RequireConstructionBuilderWorld(); SetWorldObjectOwner(sid, player); },
            Approach = (rectangle, x, y, flags) =>
            {
                RequireConstructionBuilderWorld(); var approach = new RawBoardApproach((px, py) => { RequireConstructionBuilderWorld(); return owner.GraphAt(px, py); }, () => storage.AssertDisplay("0", @"\Ns\O\Boardcoord.cpp", 0x235));
                return approach.Find((float[])rectangle.Clone(), x, y, flags, new(() => AiChecking.Read()));
            },
            Pop = (sid, x, y, flags) => { RequireConstructionBuilderWorld(); storage.PopAsset(sid, x, y, flags); },
            Move = (sid, x, y) => StartWorldConstructionBuilderPath(sid, x, y, definitions),
            Speed = (path, speed, flags) => (path.Prepare ?? throw new InvalidOperationException("건설 Builder 실제 경로 준비 미연결"))(speed, flags),
            NotifySurface = sid => { RequireConstructionBuilderWorld(); FixedPacketNeed(_fortBuilding).NotifySurface(sid); },
            ReserveTimer = ReserveWorldBuilderRegular, AddTimer = AttachWorldBuilderRegular,
        };
        _worldConstructionBuilder = new(Pool, storage.Types, metadata, new(), hooks, EnergySupply, reads);
    }
    /// <summary>실제 경로의 PID와 현재 끝 시각·재준비를 같은 안정된 SID 뷰에 연결한다.</summary>
    private ConstructionBuilderPath? StartWorldConstructionBuilderPath(int sid, float x, float y, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        RequireConstructionBuilderWorld(); RawPathProcess? path = StartConstructionPath(new(sid, new(x, y))); if (path is null) return null; uint pid = Kernel.Find(path);
        if (!_builderPaths.TryGetValue(sid, out ConstructionBuilderPath? view)) _builderPaths[sid] = view = new();
        view.ReadArrival = () =>
        {
            RequireConstructionBuilderWorld(); if (!ReferenceEquals(Kernel.Get(pid), path) || path.Runtime.Count < 1) throw new InvalidOperationException("건설 Builder 실제 경로 수명/꼭짓점 오류");
            return path.Runtime.Time(path.Runtime.Count - 1);
        };
        view.Prepare = (speed, flags) =>
        {
            RequireConstructionBuilderWorld(); if (flags != 0 || !ReferenceEquals(Kernel.Get(pid), path)) throw new InvalidOperationException("건설 Builder 실제 경로 준비 수명/flags 오류");
            int type = Pool.Slot(sid)[10]; if (type < 70 || type - 70 >= definitions.Count) throw new ArgumentOutOfRangeException(nameof(sid), "건설 Builder 현재 TYPE 정의 범위");
            RiftTypeDefinition definition = definitions[type - 70]; path.Prepare(speed, (float)(definition.Number("speed") ?? throw new InvalidOperationException("건설 Builder 실제 속도 누락")), (float)(definition.Number("turningSpeed") ?? throw new InvalidOperationException("건설 Builder 실제 회전 속도 누락")));
        };
        return view;
    }
    /// <summary>원문 Regular 객체를 부착 전 실제로 확보한다.</summary>
    private bool ReserveWorldBuilderRegular()
    {
        RequireConstructionBuilderWorld(); if (_builderPendingRegular is not null) throw new InvalidOperationException("건설 Builder Regular 중복 예약");
        try { _builderPendingRegular = new RegularProcess(0, .05f); return true; } catch (OutOfMemoryException) { return false; }
    }
    /// <summary>확보한 같은 Regular를 실제 Host에 붙이고 현재 시각으로 사건을 재설정한다.</summary>
    private void AttachWorldBuilderRegular(int sid, uint ev, float payload)
    {
        RequireConstructionBuilderWorld(); RegularProcess pending = _builderPendingRegular ?? throw new InvalidOperationException("건설 Builder Regular 예약 누락");
        if (payload != .05f) throw new InvalidOperationException("건설 Builder Regular 실제 payload 불일치"); _builderPendingRegular = null;
        RegularProcess attached = PlayerProcesses.AttachRegular(pending, sid, false) ?? throw new InvalidOperationException("건설 Builder Regular 실제 부착 실패"); attached.ResetTask(ev, PlayerProcessClock.Now);
    }
    /// <summary>준비 전이나 세션 반납 뒤 기존 Builder 경계를 거부한다.</summary>
    private void RequireConstructionBuilderWorld()
    {
        RequireConstructionPlaceWorld(); if (_worldConstructionBuilder is null) throw new InvalidOperationException("실제 건설 Builder 미설치");
    }
    /// <summary>실제 Host 자식 정리 뒤 이 세션의 뷰와 미소비 예약만 반납한다.</summary>
    private void ReleaseConstructionBuilderWorld() { _worldConstructionBuilder = null; _builderPendingRegular = null; _builderPaths.Clear(); }
}
