using Netstorm.Client.Gump;
using Netstorm.Client.Mission;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host; // 실제 Guide의 튜토리얼 프레임과 화면 수명을 연결한다.

/// <summary>현재 게임 화면에 튜토리얼 공통 프레임을 설치한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>실제 미션 수명에 속한 공통 프레임이다.</summary>
    private MissionTutorialFrame? _nativeTutorialFrame;
    /// <summary>프레임이 빌린 현재 Guide의 정체성이다.</summary>
    private GuideMissionRuntime? _nativeTutorialRuntime;
    /// <summary>프레임이 빌린 현재 월드 세션의 정체성이다.</summary>
    private HostSession? _nativeTutorialSession;

    /// <summary>Guide가 교체되거나 월드가 반납됐으면 이전 프레임을 사용하지 않는다.</summary>
    private MissionTutorialFrame? CurrentNativeTutorialFrame()
    {
        if (_nativeTutorialRuntime is null || _nativeTutorialSession is null || !ReferenceEquals(_missionSession, _nativeTutorialSession) ||
            !ReferenceEquals(_nativeGuideOwner?.Runtime, _nativeTutorialRuntime)) return null;
        return _nativeTutorialFrame;
    }

    /// <summary>Guide 또는 World 반납에서 빌린 프레임과 두 수명 참조를 끊는다.</summary>
    private void ReleaseNativeTutorialFrame() { _nativeTutorialFrame = null; _nativeTutorialRuntime = null; _nativeTutorialSession = null; }

    /// <summary>현재 루트의 직계 자식에서 원본 팝업 플래그를 검사한다.</summary>
    private bool NativeBlockingGumpOpen()
    {
        var tree = (_mainMenu ?? throw new InvalidOperationException("튜토리얼의 실제 Gump 트리 없음")).Tree;
        uint root = tree.Create.Entries[0];
        uint child = (tree.Node(root) ?? throw new InvalidOperationException("튜토리얼의 실제 Gump 루트 없음")).Child;
        var visited = new HashSet<uint>();
        // 원본은 삭제·가시 상태를 여과하지 않고 현재 직계 형제만 확인한다.
        while (child != 0)
        {
            if (!visited.Add(child)) throw new InvalidOperationException("튜토리얼 Gump 형제 순환");
            GumpCreateNode node = tree.Node(child) ?? throw new InvalidOperationException("튜토리얼 Gump 형제 없음");
            if ((node.Flags & 0x4000u) != 0) return true;
            child = node.Next;
        }
        return false;
    }

    /// <summary>원문이 화면 위치를 얻으려고 매 프레임 폴링하는 Alt 키 요청(0x120000)이다.</summary>
    private const uint TutorialPointerPoll = 0x00120000u;

    /// <summary>매 프레임의 포인터 폴링 사건을 현재 안내 프레임에 한 번 넘긴다. 반환값은 원문처럼 검사하지 않는다.</summary>
    /// <remarks>
    /// 원문 004d65a7(cpppj UberGump::Input)은 안내 단계 프레임과 별개로 이 호출을 하므로 안내 잠금 10프레임과 재개 7프레임이
    /// 화면 프레임마다 두 번씩 진행한다. 이 호출이 없어 브리핑을 닫은 뒤 게임이 3프레임 늦게 재개되던 것을 고쳤다. 2026-12-25 2.468
    /// </remarks>
    private void PollNativeTutorialPointer()
    {
        if (CurrentNativeTutorialFrame() is { } frame) _ = frame.Event(Poll(TutorialPointerPoll));
    }

    /// <summary>설치된 현재 세션·대본에 실제 안내와 시계 장치를 묶는다.</summary>
    private void BindNativeTutorialFrame(GuideMissionRuntime runtime, MissionScript script)
    {
        var session = _missionSession ?? throw new InvalidOperationException("튜토리얼의 실제 세션 없음");
        if (CurrentNativeTutorialFrame() is not null) throw new InvalidOperationException("튜토리얼 프레임 중복 설치");
        // 새 미션은 이전 미션의 최종 엔딩 무장과 그림을 이어받지 않는다. 2.284 DN-END-01이다.
        ResetNativeFinalEnding();
        var frame = session.MakeTutorialFrame(runtime, script, new()
        {
            Frame = new MissionFrameGateHooks
            {
                GameSeconds = () => _clientClock.Frame.Value.Game, Paused = () => _clientClock.Clock.IsPaused(),
                DialogsClear = () => (_mainMenu ?? throw new InvalidOperationException("튜토리얼 모달 트리 없음")).Tree.LifeState.DialogCount == 0,
                KnowledgeOpen = () => _gameplay.Cursor.LockDepth == 0,
                GuideOpen = () => (_htmlWindows ?? throw new InvalidOperationException("튜토리얼 HTML 창 없음")).State.Instances != 0,
                BlockingGumpOpen = NativeBlockingGumpOpen,
                EndDemo = () => _driver.Input.PushCommand(GuideMissionTransitions.ReloadCommand, 0, 0),
                Pause = PushNativeGamePause, Resume = PopNativeGamePause
            },
            GuideTell = name => ShowNativeBriefingSection(script, name) != 0,
            OutcomeTell = name =>
            {
                if (ShowNativeBriefingSection(script, name) == 0) return false;
                // 실제 결과 창이 표시된 공식 캠페인만 플레이 당시 난이도로 해금을 갱신한다. (2026-12-22 CPP1493)
                bool official = _gameplay.World.MissionPost && runtime.Gate.Demo == 0 && runtime.Mode == 0
                    && _gameplay.World.Editor == 0 && script.FileSource() is null
                    && !string.Equals(script.Name, SkirmishSetup.MissionName, StringComparison.OrdinalIgnoreCase);
                if (_startup is not null)
                    DifficultyRules.RecordMissionResult(_startup.Configuration, script.Name, runtime.StartingDifficulty, name, true, official);
                // 실제 성공 안내가 만들어진 뒤에만 최종 미션 엔딩을 무장한다. 2.284 DN-END-01이다.
                ArmNativeFinalEnding(runtime, script, name);
                return true;
            },
            OutcomeBlocked = () => (_mainMenu ?? throw new InvalidOperationException("미션 사건 모달 트리 없음")).Tree.LifeState.CurrentDialog != 0 ? 1u : 0u,
            CloseTransient = CloseNativeGuidePopups,
            Selected = () => _gameplay.Selection.Selected.Value,
            ResetSelection = () =>
            {
                if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, _surfaceGlobals.Storage.Types, _surfaceGlobals.Storage);
                _ = session.SelectViaActiveSelection(0, 0, 0); _menuDirty = true;
            },
            ClearSelection = () =>
            {
                if (!session.HasActiveSelection) _ = EnsureNativeUserSelection(session, _surfaceGlobals.Storage.Types, _surfaceGlobals.Storage);
                NativeUserSelection.Clear(); _menuDirty = true;
            }
        });
        _nativeTutorialSession = session; _nativeTutorialRuntime = runtime; _nativeTutorialFrame = frame;
    }
}
