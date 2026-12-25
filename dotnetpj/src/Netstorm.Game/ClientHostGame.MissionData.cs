using Netstorm.Client.Mission;

// 실제 Game의 현재 대본/Guide 필드와 장기 저장 장치를 같은 수명에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>미션 자료의 공통 소유자와 원문 snapshot의 실제 Game 호출 입구다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>현재 Config/Guide/요청의 실제 소유 슬롯이다. World 정리만으로 닫지 않는다.</summary>
    private readonly CampaignGuideMissionStorage _nativeGuide = new();
    /// <summary>현재 Guide 전환도 사용할 실제 호스트 지연 큐다. Native 다섯 상태 블록과 구별한다.</summary>
    private readonly ClientStateTransitionQueue _nativeTransitions = new();
    /// <summary>비튜토리얼 메뉴 미션이 월드를 공개해 원문 단계 Start 없이도 AI 프레임을 실행할 수 있는 표식이다. 직접 개발 진입과 구별한다. (2026-12-18 2.277)</summary>
    private bool _nativeBattleMissionRunning;
    /// <summary>다음 루프용 실제 전환 큐를 공개하며 조회로 소비하지 않는다.</summary>
    public ClientStateTransitionQueue NativeTransitions => _nativeTransitions;
    /// <summary>현재 실제 대본을 읽는다. 메뉴로 시작한 미션은 Guide owner가, 개발용 직접 진입은 별도 보유분이 가진다. 조회로 미션을 만들거나 초기화하지 않는다.</summary>
    /// <remarks>cpppj UberGump의 mission_에 해당한다. 2026-12-25 2.472까지 직접 진입 보유분만 읽어, 메뉴로 시작한 미션이
    /// "미션 아님"으로 판정되고 난이도별 간헐천 기본량(아주 쉬움 4000·어려움 이상 2000)이 적용되지 않았다. 2.473에서 고쳤다.</remarks>
    public MissionScript? CurrentMissionScript => _nativeGuideOwner?.Mission ?? _nativeGuide.Script;
    /// <summary>현재 미션의 Guide Runtime이다. 메뉴·편집 시험으로 시작한 미션은 Guide owner가, 개발용 직접 진입은 별도 보유분이 가진다.</summary>
    /// <remarks>2026-12-19 2.296까지 직접 진입 보유분만 읽어, 메뉴로 시작한 미션의 데모 값(아군 AI)·편집 시험 표식이 0으로 보였다.</remarks>
    public GuideMissionRuntime? CurrentMissionGuide => _nativeGuideOwner?.Runtime ?? _nativeGuide.Runtime;

    /// <summary>기존 직접 진입의 대본을 보유하고 공통 Runtime 공장을 쓴다. 전체 Guide Begin/Init/State7은 별도 호출자에서 잇는다.</summary>
    private MissionScript CreateCurrentMissionData(string name, uint? demo)
    {
        var startup = _startup ?? throw new InvalidOperationException("현재 미션 자료의 실제 시작 설정 없음");
        if (_nativeGuide.Script is not null || _nativeGuide.Runtime is not null)
            throw new InvalidOperationException("새 Mission 자료 생성 전 기존 대본/Runtime 반납 필요");
        _nativeGuide.Script = GuideMissionScriptLifetime.CreateWithMode(startup.Configuration, name, value => _surfaceGlobals.Storage.Links.Mission = value);
        // 직접 진입의 기존 demo 선택을 같은 Runtime 필드에 보유한다. 원문 Init 연결 시 해당 소비 위치로 옮긴다.
        string? configured = _nativeGuide.Script.Get("demo");
        uint scripted = string.IsNullOrEmpty(configured) ? 0u : unchecked((uint)Netstorm.Assets.ConfigNumbers.ParseLong(configured));
        _nativeGuide.Runtime = GuideMissionRuntime.Create(_nativeGuide.Script, demo ?? scripted, 0, ref _nativeGuide.LastSaveToken);
        _nativeGuide.Runtime.StartingDifficulty = DifficultyRules.CurrentDifficultyValue(startup.Configuration);
        startup.Configuration.Set("skirmishRun", string.Equals(name, SkirmishSetup.MissionName, StringComparison.OrdinalIgnoreCase) ? "1" : "0");
        return _nativeGuide.Script;
    }

    /// <summary>같은 현재 자료만 반납한다. World/Player/Kernel/HUD 반납을 대신 실행하지 않는다.</summary>
    private void ReleaseCurrentMissionData()
    {
        if (_startup is null && _nativeGuide.Script is null && _nativeGuide.Runtime is null && _nativeGuide.Request is null) return;
        ReleaseNativeGuideMissionData();
    }

    /// <summary>공통 Guide 데이터/AI/Config 부모를 같은 실제 Client에 실행한다. 선택된 로딩 UI의 반납은 호출자가 앞에서 수행한다.</summary>
    public void ReleaseNativeGuideMissionData()
    {
        var startup = _startup ?? throw new InvalidOperationException("Guide 반납의 실제 시작 설정 없음");
        CampaignGuideRelease.Release(_surfaceGlobals, _nativeTransitions, startup.Configuration, _nativeGuide, _gameplay.ProductionRestrictions, _stateResources.Tutorial);
    }

    /// <summary>현재 장기 자료를 동기 저장 동안만 빌린다. 생성만으로 저장·난수·World 적재·파일 이관을 실행하지 않는다.</summary>
    public NativeFortSnapshot CreateNativeFortSnapshot()
    {
        var startup = _startup ?? throw new InvalidOperationException("Native 저장의 실제 시작 설정 없음");
        var editor = _editor ?? throw new InvalidOperationException("Native 저장의 실제 작업 파일 namespace 없음");
        return new(_surfaceGlobals, _stateResources.Templates,
            key => { int value = 0; startup.Configuration.ReadInt(key, ref value); return value; },
            devices: new(_stateResources, _spGlobals, editor.Workspace.Files, NativeFortMissionSave.Make(() => _nativeGuide.Runtime)));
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
