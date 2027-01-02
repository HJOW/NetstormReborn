using System.Buffers.Binary;
using Netstorm.Core.Original;

// RawCampaignHitBindings의 현재 주변 반응과 장기 Dude 본체를 실제 Session에 결합한다.
namespace Netstorm.Client.Host;

/// <summary>같은 실제 Host/연소·현재 거주 구역/속도와 기존 경로 시작의 연결이다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 대피와 경로 metadata가 함께 읽고 쓰는 실제 TYPE 보충 속도 표다.</summary>
    private DudeNoticeTypeData[]? _worldDudeSpeeds;
    /// <summary>같은 현재 finder/Regular/연소·경로를 사용하는 실제 반응 본체다.</summary>
    private RawDudeNotice? _worldDudeNotice;
    /// <summary>실제 World 정기 사슬에 장기 Dude 본문을 한 번 연결했는지다.</summary>
    private bool _worldDudeRegularBound;
    /// <summary>미설치/반납을 거부하고 같은 실제 현재 반응 본체를 반환한다.</summary>
    public RawDudeNotice WorldDudeNotice { get { RequireWorldEffectLifetime(); return _worldDudeNotice ?? throw new InvalidOperationException("Dude 실제 주변 반응 미설치"); } }
    /// <summary>같은 현재 mutable 속도 표를 경로 metadata에 제공한다.</summary>
    public IReadOnlyList<DudeNoticeTypeData> WorldDudeSpeeds { get { RequireWorldEffectLifetime(); return _worldDudeSpeeds ?? throw new InvalidOperationException("Dude 실제 속도 표 미설치"); } }
    /// <summary>같은 Native Pool/지도/목록을 사용하는 장기 부모를 대여한다.</summary>
    public RawDudeBehavior WorldDudeBehavior { get { RequireWorldEffectLifetime(); return FixedPacketNeed(_surfaceStorage).DudeBehavior(); } }
    /// <summary>같은 Native Host 정기와 현재 역할/공급원 순환을 대여한다.</summary>
    public RawDudeRegular WorldDudeRegular { get { RequireWorldEffectLifetime(); return FixedPacketNeed(_surfaceStorage).DudeRegular(); } }
    /// <summary>현재 실제 자산/장치만 조립하며 Player/지도/난수/Kernel·장기 순환은 초기화하지 않는다.</summary>
    public void BuildDudeNoticeWorldDevices(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        RequireWorldEffectLifetime(); ArgumentNullException.ThrowIfNull(definitions); RawSurfaceStorage storage = FixedPacketNeed(_surfaceStorage);
        if (_worldDudeNotice is not null || _worldDudeRegularBound) throw new InvalidOperationException("Dude 실제 주변 반응 중복 설치");
        if (storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(source.Definitions, definitions)) throw new ArgumentException("Dude 같은 실제 자산 정의 필요", nameof(definitions));
        var speeds = new DudeNoticeTypeData[storage.Types.Count];
        // process/BSS 칸도 같은 원문 vector 크기로 확보하며 실제 asset block만 뒤에서 적재한다.
        for (int type = 0; type < speeds.Length; type++) speeds[type] = new();
        // 실제 파일의 block+70만 순서대로 읽고 TYPE가 없는 BSS 칸은 그대로 둔다.
        for (int block = 0; block < definitions.Count; block++)
        {
            int type = block + 70; if (type >= speeds.Length) throw new ArgumentException("Dude 실제 속도 TYPE 범위", nameof(definitions)); speeds[type].Speed = (float)(definitions[block].Number("speed") ?? 0);
        }
        var notice = new RawDudeNotice(Pool, FixedPacketNeed(_terrainHash), storage.Types, WorldFrames, speeds, SidLists.Residences,
            new() { Clock = PlayerProcessClock, SharedPathType = () => GameAux.DudePathTypeBox.Value }, RawDudeNotice.MakeHostHooks(Pool, PlayerProcesses, new()
            {
                CreateBurning = sid => { RequireWorldEffectLifetime(); _ = WorldBurning.Add(sid, 0); },
                PathEndpoint = sid => { RequireWorldEffectLifetime(); RawPathProcess? path = CurrentBoundPath(sid); if (path is null) return null; RawPathPoint point = path.Runtime.Point(path.Runtime.Count - 1); return (point.X, point.Y); },
                StartPath = (sid, x, y) => { RequireWorldEffectLifetime(); return StartDudePath(new(sid, new(x, y))) is not null; },
                SetFrame = (sid, frame, flags) => FixedPacketNeed(_liveFrame).Set(sid, frame, flags), NotifySurface = sid => FixedPacketNeed(_fortBuilding).NotifySurface(sid),
            }));
        RegularHandler previous = PlayerProcesses.Regular() ?? throw new InvalidOperationException("Dude 외 실제 World Regular 미연결");
        PlayerProcesses.SetRegularHandler((sid, ev, count, payload) => BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) == 0x508cc8 ? storage.DudeRegular().Handle(checked((ushort)sid), ev, count, payload) : previous(sid, ev, count, payload));
        _worldDudeSpeeds = speeds; _worldDudeNotice = notice; _worldDudeRegularBound = true;
    }
    /// <summary>실제 지면 충돌의 Clamp 뒤 같은 현재 finder/반응을 실행한다.</summary>
    public void EmitGroundGunImpact(float x, float y) { RequireWorldEffectLifetime(); (_worldGunImpact ?? throw new InvalidOperationException("지면 충돌 실제 본체 미설치")).Ground(x, y); }
    /// <summary>Host 자식 정리 뒤 세션 보충 참조만 반납하고 장기 본체/순환은 보존한다.</summary>
    private void ReleaseDudeNoticeWorld() { _worldDudeNotice = null; _worldDudeSpeeds = null; _worldDudeRegularBound = false; }
}
