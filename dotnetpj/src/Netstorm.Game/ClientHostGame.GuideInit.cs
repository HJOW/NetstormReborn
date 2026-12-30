// 실제 Game의 Tutorial Init을 원문 순서로 현재 Guide에 연결한다.
using System.Text;
using Netstorm.Client;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 ClientHostGame 형식이 있다.
namespace Netstorm.Client.Host;

// Guide Init의 실제 Game 분배 부모다. 2026-12-07 H-1f3b2에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>Guide Fort 요청의 실제 로컬 9BYTE 주소다. 원문 `{'z','l','o','c','a','l',',','*',0}`과 같다.</summary>
    private readonly byte[] _nativeGuideAddress = Encoding.ASCII.GetBytes("zlocal,*\0");

    /// <summary>같은 메뉴 입력 분배 뒤 Tutorial Init을 원문 순서로 실행하고 Fort 요청을 보관한다.</summary>
    /// <remarks>
    /// 사용법은 Begin 뒤 `RunNativeGuideStage(1)`에서 호출한다. 원문 `UberGump::InitializeMission`
    /// (cpppj `UberGump.cpp` 1068~1079행: 계약 판정→가격 공개→clearTemplates→resetOptions→get/set→
    /// RequestFort→Header) 순서를 `HostTutorialInitialization`으로 잇는다. 가격 공개는 자산 적재 때
    /// 이미 연결했고(`HostAssetTables`), get/set은 `GuideMissionOwner`가 소유하므로 여기서는 실제
    /// 저장소·옵션·제한·Fort 이름·요청·기술 표 장치만 공급한다. `RequestFort`는 실제 다음 State에 7을
    /// 예약하고 지연 Fort/Zone 이미지를 보관한다.
    /// </remarks>
    public void InitializeNativeGuideMission()
    {
        var owner = _nativeGuideOwner ?? throw new InvalidOperationException("Guide Init의 실제 owner 미연결");
        var requestGlobals = new MissionFortRequestGlobals(_localState.State, _localState.ZonePending, _nativeGuideAddress, () => _gameplay.GameServerPort.Value);
        var init = new HostTutorialInitialization(owner, requestGlobals, _gameplay.BattleOptions, _gameplay.ProductionRestrictions,
            () => _stateResources.Templates.ClearAll(),
            SelectNativeGuideFortName,
            name => AssetTables.TypeTable.Find(name),
            () => _nativeTransitions.Pending || _nativeGuideFortRequest is not null,
            fort => _nativeTransitions.Post(new ClientDialogAction { Command = "LoadMissionFort", Argument = fort }));
        init.Initialize();
        _nativeGuideFortRequest = init.Request ?? throw new InvalidOperationException("Guide Init의 실제 Fort 요청 누락");
    }

    /// <summary>실제 Game 소유 Guide의 가상 단계를 원문 순서로 실행한다. Init(1)·TellGlobal(2)·Start(3)을 처리한다.</summary>
    /// <param name="sequence">실행할 가상 단계 번호다. 0~3을 받는다.</param>
    /// <remarks>
    /// 사용법은 Begin 뒤 호출한다. 원문 `RawMissionGuide`의 단계 분배(`MissionLifecycle.RunTutorialStage`)를
    /// 같은 순서로 잇는다. TellGlobal은 실제 메뉴 Tell("init" 섹션)로 알리고 Start는 `StartOwnedNativeMission`
    /// (설치된 월드의 개시·로딩 공개·순번 전진)으로 잇는다(H-3a2).
    /// </remarks>
    public void RunNativeGuideStage(uint sequence)
    {
        var runtime = (_nativeGuideOwner ?? throw new InvalidOperationException("Guide 단계의 실제 owner 미연결")).Runtime
            ?? throw new InvalidOperationException("Guide 단계의 실제 미션 없음");
        var menuInput = _menuInput ?? throw new InvalidOperationException("Guide 단계의 실제 메뉴 입력 없음");
        MissionLifecycle.RunTutorialStage(runtime.State, sequence, new TutorialMissionStageHooks
        {
            Initialize = InitializeNativeGuideMission,
            TellGlobal = (name, mode) =>
            {
                if (mode != 1) throw new InvalidOperationException("Guide Tell의 원문 인자 위반");
                // 원문 mode 1은 창 없이 실행한다. 미션의 [Init] 명령(시작 화면 지정 등)이 여기서 처리된다. 2026-12-20 2.328
                _ = menuInput.RunSilentTell(name);
            },
            Start = StartOwnedNativeMission,
            Frame = () => (CurrentNativeTutorialFrame() ?? throw new InvalidOperationException("Guide의 실제 튜토리얼 프레임 없음")).Frame(),
            ShowStage = () => ShowNativeGuideStage(runtime, _nativeGuideOwner?.Mission),
            TellMission = section => ShowNativeMissionSection(_nativeGuideOwner?.Mission, section),
            CloseTransient = CloseNativeGuidePopups,
            Pause = () => GuideStagePresentation.PauseForDialog(runtime.Gate, () => _clientClock.Clock.IsPaused(), PushNativeGamePause),
        });
    }

    /// <summary>Init의 Fort 요청을 실제 현재 Fort 이름 부모로 선택하고 디코딩한 현재 이름을 돌려준다.</summary>
    /// <param name="name">미션 대본의 loadFort 이름이다.</param>
    /// <remarks>
    /// 사용법은 `HostTutorialInitialization`의 RequestFort에서 호출한다. 원문 `RequestMissionFort`의
    /// 선택 효과(cpppj `UberGump.cpp` 1081~1090행: `SelectCurrentFortName` 뒤 현재 이름 보유)와 같은 장치다.
    /// 세션 없이 현재 이름·Template 저장소·설정·작업 namespace를 빌리며, 미연결 경로는 원문 위치에서 명시 실패한다.
    /// </remarks>
    private string SelectNativeGuideFortName(string name)
    {
        var startup = _startup ?? throw new InvalidOperationException("Guide Fort 이름의 실제 Config 없음");
        var names = _stateResources.FortNames;
        EditorFiles? work = null;
        Func<string, string>? resolve = null;
        if (_editor is { } editor)
        {
            if (_gameplay.World.Editor != 0) work = editor.Workspace.Files;
            resolve = editor.Workspace.Resolve;
        }
        var devices = new FortCurrentNameDevices(names, _stateResources.Templates, startup.Configuration, new()
        {
            Owner = () => _gameplay.Player.TemplateOwner, Fort = () => _surfaceGlobals.Storage.OwnerMode.Fort ? 1u : 0u,
            Editor = () => _gameplay.World.Editor, Mission = () => _nativeGuideOwner?.Mission is not null ? 1u : 0u,
            Dirty = () => names.Catalog.Dirty, SetDirty = value => names.Catalog.Dirty = value,
        }, new()
        {
            Snapshot = () => SnapshotNativeCurrent(false), Notify = NotifyNativeFort,
            State = slot => (_missionSession ?? throw new InvalidOperationException("Guide Init Fort State의 실제 Session 없음")).CurrentPlayerTemplateState(slot).Span,
            RefreshTitle = RefreshNativeWindowTitle,
            Assertion = line => ErrorLog.RecordAssertion("Fort 현재 이름 원문 진단", @"\Ns\O\Fortspec.cpp", line),
        }, work, resolve);
        int end = name.IndexOf('\0');
        devices.Set(Encoding.UTF8.GetBytes((end < 0 ? name : name[..end]) + '\0'));
        return names.Current();
    }
}
