using Netstorm.Client.Mission;

// 실제 Game의 현재 대본/Guide 필드와 장기 저장 장치를 같은 수명에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>미션 자료의 공통 소유자와 원문 snapshot의 실제 Game 호출 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Config에 등록한 실제 대본이다. World 정리만으로 닫지 않는다.</summary>
    private MissionScript? _missionScript;
    /// <summary>이름·sequence·flags·demo를 함께 소유하는 현재 공통 미션 Runtime이다.</summary>
    private GuideMissionRuntime? _missionGuide;
    /// <summary>Game 수명에서 되감지 않는 Mission 저장 수명 토큰이다.</summary>
    private uint _nextMissionSaveToken;
    /// <summary>현재 실제 대본을 읽는다. 조회로 미션을 만들거나 초기화하지 않는다.</summary>
    public MissionScript? CurrentMissionScript => _missionScript;
    /// <summary>저장과 향후 Init/Start/프레임 부모가 함께 쓸 현재 실제 필드다.</summary>
    public GuideMissionRuntime? CurrentMissionGuide => _missionGuide;

    /// <summary>기존 직접 진입의 대본을 보유하고 공통 Runtime 공장을 쓴다. 전체 Guide Begin/Init/State7은 별도 호출자에서 잇는다.</summary>
    private MissionScript CreateCurrentMissionData(string name, uint? demo)
    {
        var startup = _startup ?? throw new InvalidOperationException("현재 미션 자료의 실제 시작 설정 없음");
        if (_missionScript is not null || _missionGuide is not null)
            throw new InvalidOperationException("새 Mission 자료 생성 전 기존 대본/Runtime 반납 필요");
        _missionScript = new MissionScript(startup.Configuration, name);
        // 직접 진입의 기존 demo 선택을 같은 Runtime 필드에 보유한다. 원문 Init 연결 시 해당 소비 위치로 옮긴다.
        string? configured = _missionScript.Get("demo");
        uint scripted = string.IsNullOrEmpty(configured) ? 0u : unchecked((uint)Netstorm.Assets.ConfigNumbers.ParseLong(configured));
        _missionGuide = GuideMissionRuntime.Create(_missionScript, demo ?? scripted, 0, ref _nextMissionSaveToken);
        return _missionScript;
    }

    /// <summary>같은 현재 자료만 반납한다. World/Player/Kernel/HUD 반납을 대신 실행하지 않는다.</summary>
    private void ReleaseCurrentMissionData()
    {
        _missionGuide = null;
        MissionScript? script = _missionScript;
        _missionScript = null;
        script?.Dispose();
    }

    /// <summary>현재 장기 자료를 동기 저장 동안만 빌린다. 생성만으로 저장·난수·World 적재·파일 이관을 실행하지 않는다.</summary>
    public NativeFortSnapshot CreateNativeFortSnapshot()
    {
        var startup = _startup ?? throw new InvalidOperationException("Native 저장의 실제 시작 설정 없음");
        var editor = _editor ?? throw new InvalidOperationException("Native 저장의 실제 작업 파일 namespace 없음");
        return new(_surfaceGlobals, _stateResources.Templates,
            key => { int value = 0; startup.Configuration.ReadInt(key, ref value); return value; },
            devices: new(_stateResources, _spGlobals, editor.Workspace.Files, NativeFortMissionSave.Make(() => _missionGuide)));
    }

    /// <summary>원문 Fort 저장 한 번에 새 동기 stream 수명을 사용한다.</summary>
    public void SnapshotNativeFort(uint slot) => CreateNativeFortSnapshot().Fort(slot);
    /// <summary>원문 Battle 저장 한 번에 새 동기 stream 수명을 사용한다.</summary>
    public void SnapshotNativeBattle(uint slot) => CreateNativeFortSnapshot().Battle(slot);
    /// <summary>현재 manager 관문과 독립 Battle/Fort 조건을 같은 실제 전역에서 읽는다.</summary>
    public void SnapshotNativeCurrent(bool onlyIfPresent) => CreateNativeFortSnapshot().Current(onlyIfPresent);
    /// <summary>현재 Template의 원문 Notify만 실행하며 전체 snapshot을 앞당기지 않는다.</summary>
    public void NotifyNativeFort(uint slot) => CreateNativeFortSnapshot().Notify(slot);
}
