using System.Buffers.Binary;
using Netstorm.Client.Audio;
using Netstorm.Core.Original;

// RawCampaignSession.cpp의 ConnectFlyer 생성 예약/전용 후처리를 같은 실제 공통 Pop에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>맨 오 워/훨리기그/더스트 데빌의 실제 생성·그림자·정기·소리 후처리다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 Session의 세 실제 비행 VT 전용 전체 후처리다.</summary>
    private RawFlyerPostPop? _worldFlyerPostPop;
    /// <summary>원문 불변 TYPE의 같은 속도/물리 프레임/음향 보충표다.</summary>
    private FlyerPostPopType[]? _worldFlyerPostTypes;
    /// <summary>더스트 데빌 첫Pop에서 확보한 같은 실제 Regular46이다.</summary>
    private RegularProcess? _reservedWorldWindRegular;
    /// <summary>훨리기그 첫Pop에서 확보한 같은 실제 Sound47이다.</summary>
    private SoundProcess? _reservedWorldFlyerSound;
    /// <summary>준비/Host 반납 관문을 통과한 같은 실제 후처리만 빌린다.</summary>
    public RawFlyerPostPop WorldFlyerPostPop { get { RequireFlyerPostPopWorld(); return _worldFlyerPostPop!; } }
    /// <summary>준비 전/실제 반납 뒤 생성과 첫 raw 쓰기를 거부한다.</summary>
    private void RequireFlyerPostPopWorld() { RequireFlyerWorld(); if (_worldFlyerPostPop is null) throw new InvalidOperationException("실제 비행 전용 후처리 미설치"); }
    /// <summary>현재 호스트 힙의 실제 할당 입력을 보존하고 같은112/136/104BYTE 객체를 예약한다.</summary>
    private bool ReserveWorldFlyerProcess(int size)
    {
        byte[] allocation;
        try { allocation = new byte[size]; ClientAllocationBytes.ReadCurrent(allocation); }
        catch (OutOfMemoryException) { return false; }
        if (_reservedFlyerProcess is not null) throw new InvalidOperationException("실제 비행 생성 예약 재진입");
        try
        {
            var fields = new FlyerProcessFields(); allocation.AsSpan(0, Math.Min(size, fields.Bytes.Length)).CopyTo(fields.Bytes);
            if (size > fields.Bytes.Length) allocation.AsSpan(fields.Bytes.Length).CopyTo(fields.SunTail);
            _reservedFlyerProcess = new(FlyerBody, fields); return true;
        }
        catch (OutOfMemoryException) { return false; }
    }
    /// <summary>같은 예약을 기본 생성/Host 부착에 넘긴 뒤 실제 전용 표를 쓴다.</summary>
    private void ConstructWorldFlyer(ushort parent, ushort home, uint speed, float parameter, uint table)
    {
        FlyerProcess current = _reservedFlyerProcess ?? throw new InvalidOperationException("실제 비행 생성 예약 누락");
        try
        {
            FlyerBody.Construct(current.Fields, parent, home, speed, parameter);
            if (table == 0x509f60) RawFlyerProcess.SpecializeRain(current.Fields);
            else if (table == 0x509f24) RawFlyerProcess.SpecializeSun(current.Fields);
            else if (table == 0x509f98) RawFlyerProcess.SpecializeWind(current.Fields);
            else throw new InvalidOperationException("다른 실제 비행 생성자 미복원");
        }
        catch
        {
            // 부착에서 소유권이 넘어갔으면 Host가 보유하며 미부착 예약만 반납한다.
            if (ReferenceEquals(_reservedFlyerProcess, current)) { _reservedFlyerProcess = null; current.Dispose(); } throw;
        }
    }
    /// <summary>현재 실제104BYTE 예약·같은TYPE 속도와 기본 부착 뒤 Wind 전문화다.</summary>
    public void CreateWorldWindFlyerProcess(ushort parent, ushort home)
    {
        RequireFlyerPostPopWorld(); if (!ReserveWorldFlyerProcess(104)) return; ConstructWorldFlyer(parent, home, _worldFlyerPostTypes![Pool.Slot(parent)[10]].Speed, .5f, 0x509f98);
    }
    /// <summary>실제 같은 이름표/음향 시스템·원문 정의와 현재 공통 Pop 부모들만 결합한다.</summary>
    public void BuildFlyerPostPopWorldDevices(IRawSurfaceAttackSoundNames names, SoundProcessSystem sounds)
    {
        ArgumentNullException.ThrowIfNull(names); ArgumentNullException.ThrowIfNull(sounds); RequireFlyerWorld();
        if (_worldFlyerPostPop is not null) throw new InvalidOperationException("실제 비행 전용 후처리 중복 설치");
        if (!ReferenceEquals(names, _worldFlyerSoundNames) || !ReferenceEquals(sounds.Host, PlayerProcesses) || !ReferenceEquals(sounds.State, WorldSoundState)) throw new ArgumentException("비행 후처리의 같은 실제 이름표/음향/Host 필요");
        var storage = _surfaceStorage!; var source = storage.Source() as IRawSurfaceSpellAssetSource ?? throw new InvalidOperationException("비행 후처리 실제 정의 미연결"); var types = _terrainPopTypes!;
        var details = new FlyerPostPopType[types.Count];
        // 원문 vector의 현재 실제 자산 선언/번호만 보충하고 내장 미지정 값은0으로 둔다.
        for (int block = 0; block < source.Definitions.Count; block++)
        {
            int type = block + 70; RiftTypeDefinition definition = source.Definitions[block]; string? impact = definition.String("impactSound"), active = definition.String("activeSound");
            details[type] = new() { Speed = BitConverter.SingleToUInt32Bits((float)(definition.Number("speed") ?? 0)), Frames = WorldFrames[type].Codes.Count, ImpactSound = string.IsNullOrEmpty(impact) ? 0 : names.Lookup(impact), ActiveSound = string.IsNullOrEmpty(active) ? 0 : names.Lookup(active) };
        }
        var hooks = new FlyerPostPopHooks
        {
            FreeFlight = sid => _keepIsland?.IsEnemy(sid) == true, // 21차 캠페인의 적 비행체는 둥지가 없다. 2026-12-29 DN 2.495
            AllocateRainProcess = () => ReserveWorldFlyerProcess(112), CreateRainProcess = (parent, home, speed, parameter) => ConstructWorldFlyer(parent, home, speed, parameter, 0x509f60),
            AllocateSunProcess = () => ReserveWorldFlyerProcess(136), CreateSunProcess = (parent, home, speed, parameter) => ConstructWorldFlyer(parent, home, speed, parameter, 0x509f24),
            Create = (type, flags) => checked((ushort)BuildPlayerWorldHooks().Create!(type, flags)), Pop = (sid, x, y, flags) => PopWorldObject(sid, x, y, flags), Unpop = (sid, flags) => UnpopWorldObject(sid, flags), Repop = (sid, flags) => RepopWorldObject(sid, flags), InitializeUnit = SetWorldGunTime,
            ShadowOffset = sid => BinaryPrimitives.ReadUInt32LittleEndian(Pool.Slot(sid)) switch { 0x50a050 => (0, 0), 0x50a1e8 => (-.6f, 3.5f), 0x50a388 => (.5f, .5f), _ => throw new InvalidOperationException("다른 실제 비행 그림자 offset 미복원") },
            Damageable = (sid, flags) => FixedPacketNeed(_vortexAssetCarrier).DamageablePostPop(sid, flags), HasRegular = (sid, ev) => PlayerProcesses.FindEvent(sid, ev) is not null,
            AllocateWindRegular = () => { if (_reservedWorldWindRegular is not null) throw new InvalidOperationException("Wind 실제 Regular 중복 예약"); try { _reservedWorldWindRegular = new(0, .25f); return true; } catch (OutOfMemoryException) { return false; } },
            CreateWindRegular = (sid, ev, period) => { RegularProcess process = _reservedWorldWindRegular ?? throw new InvalidOperationException("Wind 실제 Regular 예약 누락"); if (ev != 0 || period != .25f) throw new InvalidOperationException("Wind 실제 Regular 인수 불일치"); _reservedWorldWindRegular = null; _ = PlayerProcesses.AttachRegular(process, sid, false); },
            AllocateSound = () => { if (_reservedWorldFlyerSound is not null) throw new InvalidOperationException("Sun 실제 Sound47 중복 예약"); try { _reservedWorldFlyerSound = new(sounds); return true; } catch (OutOfMemoryException) { return false; } },
            CreateSound = (sid, sound, alternate, flags) => { SoundProcess process = _reservedWorldFlyerSound ?? throw new InvalidOperationException("Sun 실제 Sound47 예약 누락"); _reservedWorldFlyerSound = null; process.InitializeReserved(sound, alternate, flags); _ = PlayerProcesses.Attach(process, sounds.State.CurrentProcessType(), sid, 0x10); },
        };
        _worldFlyerPostTypes = details; _worldFlyerPostPop = new(Pool, types, details, () => Gameplay.Authority.Server, hooks);
        // 같은 Session이 이미 만든 실제 부모들에만 등록하며 장기 Native 원본 장치는 바꾸지 않는다.
        foreach (WeakReference<RawPostPop> reference in _runtimePostPops) if (reference.TryGetTarget(out RawPostPop? body)) body.SetFlyerPostPop(_worldFlyerPostPop);
    }
    /// <summary>Host 자식 정리 뒤 미소비 예약·같은 Session 후처리 참조만 반납한다.</summary>
    private void ReleaseFlyerPostPopWorld()
    {
        if (_worldFlyerPostPop is null) return;
        // 이전 Session의 부모를 바꾸지 않고 이번 Session의 약한 장부만 순회한다.
        foreach (WeakReference<RawPostPop> reference in _runtimePostPops) if (reference.TryGetTarget(out RawPostPop? body)) body.SetFlyerPostPop(null);
        _reservedWorldWindRegular?.Dispose(); _reservedWorldWindRegular = null; _reservedWorldFlyerSound?.Dispose(); _reservedWorldFlyerSound = null; _worldFlyerPostPop = null; _worldFlyerPostTypes = null;
    }
}
