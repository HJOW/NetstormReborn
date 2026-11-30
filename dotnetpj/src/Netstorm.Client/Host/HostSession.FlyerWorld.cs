using System.Buffers.Binary;
using Netstorm.Core.Original;
using Netstorm.Net;

// RawCampaignSession.cpp의 ConnectFlyerFrame/Target와 총 시간·Rain 가상c0를 같은 실제 Host에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 비행 Frame/검색·피격은 같은 Pool/Host/음향/Player/의존 장치를 빌린다.</summary>
public sealed partial class HostSession
{
    /// <summary>공통 제어와 맨 오 워 전용 Frame의 실제 본체다.</summary>
    private RawFlyerFrame? _worldFlyerFrame;
    /// <summary>같은136BYTE를 사용하는 훨리기그 전용 Frame이다.</summary>
    private RawSunFlyerFrame? _worldSunFlyerFrame;
    /// <summary>현재 일반 finder/의존 watcher와 같은 실제 표적 본체다.</summary>
    private RawFlyerTarget? _worldFlyerTarget;
    /// <summary>같은 현재 총 압축 시각/가상 피격 본체다.</summary>
    private RawGunHit? _worldGunHit;
    /// <summary>원문 Session의 값 복사 보충표이며 현재 표 변경을 본체가 직접 읽는다.</summary>
    private GunHitType[]? _worldGunHitTypes;
    /// <summary>재진입 가능한 finder 교체에서도 현재 단일 커서를 보존한다.</summary>
    private RawSquidFinder? _worldFlyerFinder;
    /// <summary>후처리도 같은 실제 장기 이름표만 사용하도록 정체성을 보관한다.</summary>
    private IRawSurfaceAttackSoundNames? _worldFlyerSoundNames;
    /// <summary>원문 Session의 의존 TYPE1 주소이며 일반 준비에서 다시 쓰지 않는다.</summary>
    private readonly UIntBox _worldFlyerDependType = new() { Value = 1 };
    /// <summary>005412e4의 Session 소유 훨리기그 폭탄163 역할이다.</summary>
    public UIntBox WorldSunBombType { get; } = new() { Value = 163 };
    /// <summary>실제 Host/Player 반납 뒤 조회를 거부하는 같은 공통 Frame이다.</summary>
    public RawFlyerFrame WorldFlyerFrame { get { RequireFlyerWorld(); return _worldFlyerFrame!; } }
    /// <summary>같은 실제 훨리기그 Frame을 관측한다.</summary>
    public RawSunFlyerFrame WorldSunFlyerFrame { get { RequireFlyerWorld(); return _worldSunFlyerFrame!; } }
    /// <summary>같은 실제 finder/의존 장치의 검색 본체다.</summary>
    public RawFlyerTarget WorldFlyerTarget { get { RequireFlyerWorld(); return _worldFlyerTarget!; } }
    /// <summary>같은 총 피격/시간 본체를 관측한다. 실행은 수명을 검사하는 래퍼를 사용한다.</summary>
    public RawGunHit WorldGunHit { get { RequireFlyerWorld(); return _worldGunHit!; } }
    /// <summary>원문 vector와 같이 현재 DPS 변경을 공유하는188칸이다.</summary>
    public IReadOnlyList<GunHitType> WorldGunHitTypes { get { RequireFlyerWorld(); return _worldGunHitTypes!; } }
    /// <summary>준비 전/실제 Host·Player 반납 뒤 첫 비행 효과를 거부한다.</summary>
    private void RequireFlyerWorld()
    {
        RequireWorldEffectLifetime(); if (_worldFlyerFrame is null || _worldSunFlyerFrame is null || _worldFlyerTarget is null || _worldGunHit is null) throw new InvalidOperationException("실제 비행 Frame/표적/피격 미설치");
    }
    /// <summary>현재 실제 가상표의 이동/홈 보정만 반환한다.</summary>
    private (float X, float Y) WorldFlyerOffset(ushort sid, bool home) => BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) switch
    {
        0x50a050 => (0, 0), 0x50a1e8 => (2, home ? -2.5f : -4), 0x50a388 => (1, 0),
        _ => throw new InvalidOperationException("다른 실제 비행체 이동 offset 미복원"),
    };
    /// <summary>같은 실제 물리표에서 현재 프레임 글자의 전체 개수를 읽는다.</summary>
    private int WorldFlyerRunCount(ushort sid)
    {
        ReadOnlySpan<byte> raw = Pool.Slot(sid); int frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]); RiftTypeFrames table = WorldFrames[raw[10]];
        if (frame < 0 || frame >= table.Codes.Count) throw new ArgumentOutOfRangeException(nameof(sid), "비행 현재 글자 프레임 범위"); return table.Run(table.Codes[frame].Side).Count;
    }
    /// <summary>원문 범위 진단 뒤1 반환을 유지하고 임의 free/dead 선행검사를 추가하지 않는다.</summary>
    private bool RobustWorldFlyer(FlyerProcessFields fields)
    {
        uint form = fields.Form(), parent = fields.Parent(); if (form != 0 && form >= Pool.Capacity || parent != 0 && parent >= Pool.Capacity) throw new InvalidOperationException("비행 Baseprocess0041be80 Form/부모 범위 진단"); return true;
    }
    /// <summary>현재 Host가 가진 같은 raw 이미지의 비행 프로세스만 반환한다.</summary>
    private FlyerProcess CurrentWorldFlyer(FlyerProcessFields fields)
    {
        if (PlayerProcesses.FromForm(fields.Form()) is not FlyerProcess current || !ReferenceEquals(current.Fields, fields)) throw new InvalidOperationException("비행 현재 Host/raw 이미지 불일치"); return current;
    }
    /// <summary>같은 현재 TYPE/이름표·물리프레임·큰 장치를 한 번 조립하며 게임값은 초기화하지 않는다.</summary>
    public void BuildFlyerWorldDevices(IRawSurfaceAttackSoundNames names, Action<float, float, uint> sound, Func<bool> paused)
    {
        ArgumentNullException.ThrowIfNull(names); ArgumentNullException.ThrowIfNull(sound); ArgumentNullException.ThrowIfNull(paused); RequireGunTargetWorld();
        if (_worldFlyerFrame is not null || _worldGunHit is not null) throw new InvalidOperationException("실제 비행 Frame 중복 설치");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("비행 실제 Native 저장소 미연결");
        if (!storage.UsesNativeTransmissionDevices() || storage.Source() is not IRawSurfaceSpellAssetSource source) throw new InvalidOperationException("비행 실제 Native 정의/전송 미연결");
        _ = WorldLightning; _ = WorldShrapnel; _ = WorldDependencies; RawSoundProcessState soundState = WorldSoundState;
        // 같은 실제 이름표 정체성을 검사하며 기존 토큰/stamp는 보존한다.
        storage.BindAttackSound(names, sound);
        _worldFlyerSoundNames = names;
        IReadOnlyList<OriginalTypeRecord> types = _terrainPopTypes!;
        var hitTypes = new GunHitType[types.Count]; var frames = new FlyerFrameType[types.Count]; var bombs = new SunFlyerFrameType[types.Count]; var ranges = new float[types.Count];
        // 원문 보충 vector를 같은 TYPE 번호에서 값 복사하고 내장 타입도 빠뜨리지 않는다.
        for (int type = 0; type < types.Count; type++)
        {
            OriginalTypeRecord record = types[type]; hitTypes[type] = new() { DamagePerSecond = record.DamagePerSecond, SpecialFlyerDamage = record.UseAirDamage != 0, FlyerDamagePerSecond = record.AirDamagePerSecond }; uint token = 0;
            if (type >= 70 && type - 70 < source.Definitions.Count) { string? name = source.Definitions[type - 70].String("firingSound"); if (!string.IsNullOrEmpty(name)) token = names.Lookup(name); }
            ranges[type] = WorldGunTargetTypes[type].Range; frames[type] = new(ranges[type], token); bombs[type] = new(WorldFrames[type].Run((byte)'A').Count, WorldFrames[type].Run((byte)'B').First, WorldFrames[type].Run((byte)'B').Count, token);
        }
        var hitHooks = WorldDamageBindings.DamageHooks(new() { NotifySurface = sid => { RequireFlyerWorld(); FixedPacketNeed(_fortBuilding).NotifySurface(sid); }, ApplyOverride = ApplyWorldFlyerHit });
        _worldGunHitTypes = hitTypes; _worldGunHit = new(Pool, types, hitTypes, hitHooks);
        var hooks = new FlyerFrameHooks
        {
            Assertion = line => throw new InvalidOperationException($"실제 비행 원문 진단:{line:x}"), Robust = RobustWorldFlyer, SidRobust = (sid, live) => CurrentWorldSidRobust(sid, live),
            Destroy = (sid, flags) => DestroyWorldObject(sid, flags), Finish = fields => FlyerBody.Finish(fields),
            OtherFrame = fields => BinaryPrimitives.ReadUInt32LittleEndian(fields.Bytes) switch { 0x509f24 => WorldSunFlyerFrame.Animation(fields), 0x509f98 => storage.WindFlyer().Animation(fields), _ => throw new InvalidOperationException("다른 실제 비행 outer8 미복원") },
            SunInitialize = fields => WorldSunFlyerFrame.Initialize(fields), SunNotify = (fields, message, first, second) => WorldSunFlyerFrame.Notify(fields, message, first, second),
            Offset = WorldFlyerOffset, Scatter = (target, flyer) => WorldFlyerTarget.Scatter(target, flyer), RefreshTime = SetWorldGunTime, Hit = HitWorldGun,
            RemoveSound = (sid, type) => { int form = new RawContainedLookup(Pool, DestroyWorldObject).Find(sid, type); if (form != 0 && (Gameplay.Authority.Server || form > 4 && form < Pool.ServerFirstValue)) DestroyWorldObject(form, 0); },
            Unpop = (sid, flags) => UnpopWorldObject(sid, flags), Pop = (sid, x, y, flags) => PopWorldObject(sid, x, y, flags), Repop = (sid, flags) => RepopWorldObject(sid, flags),
            MovedCell = sid => { uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)); if (table is not (0x50a388 or 0x50a1e8 or 0x50a050)) throw new InvalidOperationException("다른 비행체 d4 미복원"); },
            CheckForms = sid => WorldFlyerFrame.CheckForms(sid), MayTarget = (sid, target) => MayTargetWorldGun(sid, target), CloserCount = (target, flyer) => WorldFlyerTarget.CloserCount(target, flyer), Capacity = target => WorldFlyerTarget.Capacity(target), FindTarget = fields => WorldFlyerTarget.Find(fields),
            AddDepend = (target, form) => { _ = WorldDependencies.Create(target, form); }, RemoveDepend = (form, target) => WorldDependencies.Remove(form, target, 0), RefreshForm = fields => PlayerProcesses.RefreshForm(CurrentWorldFlyer(fields)),
            ReturnDelay = RawFlyerProcess.ReturnDelay, Command = BroadcastWorldFlyerCommand,
            SunProcess = (sid, type) => { int form = new RawContainedLookup(Pool, DestroyWorldObject).Find(sid, type); return (PlayerProcesses.FromForm(form) as SunAviaryProcess ?? throw new InvalidOperationException("착륙 실제 훨리베이스 프로세스 미연결")).Fields; },
            RefreshSun = fields => PlayerProcesses.RefreshForm(CurrentSunAviary(fields)), HomeNotice = NotifyWorldFlyerHome, RunCount = WorldFlyerRunCount,
            Launch = (sid, target, file) => { if (file != 0) throw new InvalidOperationException("맨 오 워 빔 비영 파일명 미복원"); _ = AddWorldLightning(sid, target, null); }, Sound = sound,
        };
        _worldFlyerFrame = new(Pool, types, frames, soundState.TypeFrames.AsMemory(0, types.Count), new()
        {
            Server = () => Gameplay.Authority.Server, Boss = () => Gameplay.Authority.Boss, Checking = new(() => AiChecking.Read()), Now = () => PlayerProcessClock.Now, Frame = () => soundState.Frame,
            SunType = GameAux.SunFlyerTypeBox, WindType = GameAux.WindFlyerTypeBox, RainType = GameAux.RainFlyerTypeBox, SunAviaryProcess = GameAux.SunAviaryProcessTypeBox, SoundProcess = GameAux.SoundProcessTypeBox,
        }, hooks);
        _worldSunFlyerFrame = new(Pool, FixedPacketNeed(_terrainPopShapes), bombs, new() { Boss = () => Gameplay.Authority.Boss, Paused = paused, Now = () => PlayerProcessClock.Now, BombType = WorldSunBombType }, new()
        {
            Assertion = hooks.Assertion, Robust = hooks.SidRobust, Destroy = hooks.Destroy, Unpop = hooks.Unpop, Pop = hooks.Pop, Repop = hooks.Repop, MayTarget = hooks.MayTarget, Sound = sound, RunCount = WorldFlyerRunCount,
            Create = (type, flags) => checked((ushort)BuildPlayerWorldHooks().Create!(type, flags)), BaseFrame = fields => WorldFlyerFrame.BaseFrame(fields), BaseNotify = (fields, message, first, second) => WorldFlyerFrame.BaseNotify(fields, message, first, second), BaseParentDying = fields => WorldFlyerFrame.ParentDying(fields),
        });
        _worldFlyerTarget = new(Pool, types, ranges, new() { Server = () => Gameplay.Authority.Server, Checking = new(() => AiChecking.Read()), Now = () => PlayerProcessClock.Now, SunType = GameAux.SunFlyerTypeBox, ProcessEnd = GameAux.ProcessTypeEndBox, DependType = _worldFlyerDependType }, new()
        {
            Assertion = hooks.Assertion, CheckForms = hooks.CheckForms, Offset = sid => WorldFlyerOffset(sid, false), Begin = (area, flags) => { _worldFlyerFinder = new(Pool, FixedPacketNeed(_terrainHash), types); return (ushort)_worldFlyerFinder.Begin(area, flags); }, Next = () => (ushort)FixedPacketNeed(_worldFlyerFinder).Next(),
            MayTarget = hooks.MayTarget, Watcher = form => checked((ushort)WorldDependencies.Watcher(form)), ProcessParent = form => checked((ushort)(PlayerProcesses.FromForm(form) ?? throw new InvalidOperationException("비행 경쟁 현재 Host 미연결")).Parent()), ReturnDelay = hooks.ReturnDelay, Command = hooks.Command,
        });
        // 기존 수신/전송과 같은 공통 본체·Host만 사용하며 아직 Pop/생성은 실행하지 않는다.
        BindFlyerProcessDevices();
    }
    /// <summary>현재 같은 source의 양자화 시각을 쓰고 실제 표면 통지를 실행한다.</summary>
    public void SetWorldGunTime(ushort source) { RequireFlyerWorld(); _worldGunHit!.SetTime(source, PlayerProcessClock.Now); }
    /// <summary>현재 단일 게임시각과 같은 실제 피해/후행 갱신을 실행한다.</summary>
    public void HitWorldGun(ushort source, ushort target) { RequireFlyerWorld(); _worldGunHit!.Hit(source, target, PlayerProcessClock.Now); }
    /// <summary>실제 Frame 가상표로 Sun/Wind/일반·Rain을 선택한다.</summary>
    private void RunWorldFlyerFrame(FlyerProcessFields fields)
    {
        RequireFlyerWorld(); uint table = BinaryPrimitives.ReadUInt32LittleEndian(fields.Bytes);
        if (table == 0x509f24) { _worldSunFlyerFrame!.Frame(fields); return; }
        if (table == 0x509f98) { if (BinaryPrimitives.ReadUInt32LittleEndian(fields.Bytes.AsSpan(84)) == 0) _surfaceStorage!.WindFlyer().Initialize(fields); _worldFlyerFrame!.BaseFrame(fields); return; }
        _worldFlyerFrame!.Frame(fields);
    }
    /// <summary>Rain의 가상c0는 현재 반환값·후행dead/권한 뒤에만 기한/방송을 실행한다.</summary>
    private bool ApplyWorldFlyerHit(ushort source, ushort target, int amount)
    {
        RequireFlyerWorld(); if (Pool.Edition != OriginalEdition.Patch1078 || BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(source)) != 0x50a388) return false;
        if (DamageWorldResult(target, amount, source) != 0) return true;
        if ((Pool.Slot(target)[11] & 2) == 0 || (Pool.Slot(source)[11] & 3) != 0 || !Gameplay.Authority.Server) return true;
        FlyerProcessFields fields = CurrentFlyerProcess(source, 0x11e); FlyerBody.Command(fields, 1); BroadcastWorldFlyerCommand(source, 1); return true;
    }
    /// <summary>현재 실제 힙의 미작성+8/+16을 보존하고 원격 전용 mutable 방송에20BYTE를 전달한다.</summary>
    private void BroadcastWorldFlyerCommand(ushort parent, uint command)
    {
        RequireFlyerWorld(); byte[] packet = new byte[20]; ClientAllocationBytes.ReadCurrent(packet); BattlePacketWriter.WriteFlyerCommandPacket(packet, parent, command); _surfaceStorage!.BroadcastAssetPacket(packet);
    }
    /// <summary>현재 Native 가상34를 먼저 선택하며 다른 두 홈의 실제 본체만 후행으로 사용한다.</summary>
    private void NotifyWorldFlyerHome(ushort home, uint first, uint second)
    {
        RequireFlyerWorld(); if (_surfaceStorage!.NotifyAssetDependency(home, unchecked((ushort)first), second)) return; if (!Gameplay.Authority.Server) return;
        uint table = BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(home)); if (table == 0x509930) { SunAviaryBody.FlyerDied(home); return; }
        if (table != 0x5099e8) throw new InvalidOperationException("다른 실제 비행 홈 가상34 미복원");
        int form = new RawContainedLookup(Pool, DestroyWorldObject).Find(home, GameAux.RainAviaryProcessTypeBox.Value); RainAviaryProcess process = PlayerProcesses.FromForm(form) as RainAviaryProcess ?? throw new InvalidOperationException("Rain 홈 현재 프로세스 NULL 원문 경계");
        RainAviaryBody.FlyerDied(process.Fields, Game, fields => { if (PlayerProcesses.FromForm(fields.Form()) is not RainAviaryProcess current || !ReferenceEquals(current.Fields, fields)) throw new InvalidOperationException("Rain 홈 현재 Host/raw 이미지 불일치"); PlayerProcesses.RefreshForm(current); });
    }
    /// <summary>Host 자식 정리 뒤 비행 장치의 비소유 참조만 지운다.</summary>
    private void ReleaseFlyerWorld() { _worldFlyerFinder = null; _worldFlyerTarget = null; _worldSunFlyerFrame = null; _worldFlyerFrame = null; _worldGunHit = null; _worldGunHitTypes = null; _worldFlyerSoundNames = null; }
}
