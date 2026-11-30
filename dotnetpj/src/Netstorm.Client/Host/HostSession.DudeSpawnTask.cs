using Netstorm.Core.Original;

// 실제 Dude 생성/작업 부모를 같은 Session의 공장·소유자·Pop·Host 시계에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>RawCampaignSession::ConnectDamageable의 Dude 생성과 일반 task 장치 조립이다.</summary>
public sealed partial class HostSession
{
    /// <summary>현재 population과 생성 차단을 공유하는 실제 생성 상태다.</summary>
    private DudeSpawnState? _worldDudeSpawnState;
    /// <summary>같은 Pool의 현재 공장/소유자/공간을 사용하는 생성기다.</summary>
    private RawDudeSpawn? _worldDudeSpawn;
    /// <summary>같은 Host의 현재 Regular를 조회/예약하는 작업 설정기다.</summary>
    private RawDudeTask? _worldDudeTask;
    /// <summary>같은 현재 난수·생성·작업·출입구를 사용하는 두 배출 부모다.</summary>
    private RawDudeDrop? _worldDudeDrop;

    /// <summary>실제 프로세스/고정 Player 대여가 반납된 뒤 이전 Dude 장치의 재사용을 거부한다.</summary>
    private void RequireWorldEffectLifetime()
    {
        if (_playerRecordsReleased || ProcessBindingsReturned() || _playerProcessRuntime is null) throw new ObjectDisposedException(nameof(HostSession), "월드 효과의 실제 World 반납 뒤 호출");
    }
    /// <summary>실제 생성기의 현재 차단/타입과 같은 population owner를 읽는다. 조회로 생성하지 않는다.</summary>
    public DudeSpawnState WorldDudeSpawnState
    {
        get { RequireWorldEffectLifetime(); return _worldDudeSpawnState ?? throw new InvalidOperationException("Dude 생성 상태 미설치"); }
    }
    /// <summary>설치된 실제 생성기만 빌린다. 조회로 새 Pool이나 대체 생성기를 만들지 않는다.</summary>
    public RawDudeSpawn WorldDudeSpawn
    {
        get { RequireWorldEffectLifetime(); return _worldDudeSpawn ?? throw new InvalidOperationException("Dude 생성기 미설치"); }
    }
    /// <summary>설치된 실제 작업 설정기만 빌린다.</summary>
    public RawDudeTask WorldDudeTask
    {
        get { RequireWorldEffectLifetime(); return _worldDudeTask ?? throw new InvalidOperationException("Dude 작업 설정기 미설치"); }
    }

    /// <summary>현재 Session의 두 실제 배출 부모를 호출한다. 반납 뒤 이전 저장소를 변경하지 않는다.</summary>
    public void DropWorldDude(int source, int index, bool random)
    {
        RequireWorldEffectLifetime();
        (_worldDudeDrop ?? throw new InvalidOperationException("Dude 배출 부모 미설치")).Drop(source, index, random);
    }

    /// <summary>같은 실제 장치만 설치하며 생성·난수·시계·목록을 초기화하거나 진행하지 않는다.</summary>
    public void BuildDudeSpawnTaskDevices()
    {
        RequireWorldEffectLifetime();
        if (_worldDudeSpawn is not null || _worldDudeTask is not null || _worldDudeDrop is not null) throw new InvalidOperationException("Dude 생성/task 중복 설치");
        var factory = _fortFactory ?? throw new InvalidOperationException("Dude 생성 실제 공장 미연결");
        var owner = _playerOwner ?? throw new InvalidOperationException("Dude 생성 실제 소유자 미연결");
        var building = _fortBuilding ?? throw new InvalidOperationException("Dude task 실제 표면 통지 미연결");
        var types = _terrainPopTypes ?? throw new InvalidOperationException("Dude 생성 실제 TYPE 미연결");
        if (_dudePostPop is null) BuildDudePostPopDevices(types);
        var state = new DudeSpawnState { Population = SidLists.Dudes };
        var spawn = new RawDudeSpawn(Pool, factory, owner, state, (sid, x, y, flags) =>
        { RequireWorldEffectLifetime(); PopWorldObject(sid, x, y, flags); });
        bool native = _surfaceStorage?.UsesNativeTransmissionDevices() == true;
        var task = native ? _surfaceStorage!.DudeTask() : new RawDudeTask(Pool, new() { Clock = PlayerProcessClock, BridgeType = BridgeState.BridgeType, Native = native },
            RawDudeTask.MakeHostHooks(Pool, PlayerProcesses, new()
            {
                NotifySurface = building.NotifySurface,
                Assertion = () => (_surfaceStorage ?? throw new InvalidOperationException("Dude task 원문 진단 미연결"))
                    .AssertDisplay("task == taskFALL", @".\Dude.cpp", 156),
                SetWord = (sid, word) => { RequireWorldEffectLifetime(); RawSquidWord.Set(Pool, sid, unchecked((ushort)word), () => BridgeState.BridgeType, building.NotifySurface); },
            }));
        var drop = new RawDudeDrop(Pool, types, spawn, task, Game, sid =>
        { RequireWorldEffectLifetime(); return RawDudeNotice.ResidencePointCurrent(Pool, types, sid); });
        _worldDudeSpawnState = state; _worldDudeSpawn = spawn; _worldDudeTask = task; _worldDudeDrop = drop;
    }
}
