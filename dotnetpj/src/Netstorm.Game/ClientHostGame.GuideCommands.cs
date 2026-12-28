// 실제 Game 메뉴 입력의 Guide 제어 사건을 원문 순서로 현재 Guide 수명에 연결한다.
using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Input;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;
using Netstorm.Core.Simulation;

namespace Netstorm.Client.Host;

// Guide Begin의 실제 Game 분배 부모다. 2026-12-07 H-1f3b1에서 추가됐다.
public sealed partial class ClientHostGame
{
    /// <summary>실제 Game이 소유한 현재 Guide 미션 수명이다. Begin 전에는 null이다.</summary>
    private GuideMissionOwner? _nativeGuideOwner;

    /// <summary>실제 Game의 Guide가 공유하는 현재 미션 모드와 월드 토큰이다.</summary>
    private readonly GuideMissionGlobals _nativeGuideGlobals = new();

    /// <summary>실제 Game의 Guide가 소유한 지연 Fort/Zone 이미지다. Init이 만들기 전까지는 null이다.</summary>
    private MissionFortLoadRequest? _nativeGuideFortRequest;

    /// <summary>실제 Game이 매 프레임 반복하는 현재 Guide 단계 몸체다. Begin 전에는 null이다.</summary>
    private RawMissionGuide? _nativeGuideStages;

    /// <summary>원본 StartDemo 명령값이다. 근거: cpppj UberGump.cpp의 kStartDemo(0x020000c0).</summary>
    private const uint StartDemoCommand = 0x020000c0u;

    /// <summary>같은 메뉴 입력의 Guide 제어 사건을 실제 Game 소유 Guide 분배에 연결한다.</summary>
    /// <remarks>
    /// 사용법은 제품 시작에서 <c>_menuInput</c> 조립 뒤 한 번 부른다. 원문 <c>UberGump::Event</c>의 Guide 제어 분배
    /// (cpppj <c>UberGump.cpp</c> 1585~1604행: 전이→Abort→First)를 <c>HostMenuInput.GuideCommand</c> 자리에서 같은 순서로 잇는다.
    /// 전이의 생성(<c>CreateMission</c> 1039~1048행: 기존 잔존 거부·대본 적재 확인·형식 판정·토큰 소진) 순서는
    /// <c>GuideMissionOwner</c>가 이미 고정하므로 여기서는 실제 장치만 공급한다.
    /// 메뉴 토큰 Kill(<c>BeginMission</c> 1032~1037행)은 DN 대응이 없다. DN 메인 메뉴는 미션 세션 동안
    /// <c>IsMissionActive</c>로 숨으며(R5-4c1) 대화창은 Gump가 아닌 HTML 창이라 원문의 dialogsClear 차단 사유가 해당하지 않는다.
    /// 토큰 Kill이 필요해지면 메뉴 UI(H-1g)에서 잇는다. 비튜토리얼 즉시 개시(Compose/PresentScene/Post)는 Start(H-1f3b3b)에서 잇는다.
    /// </remarks>
    public void BindNativeGuideCommands()
    {
        var startup = _startup ?? throw new InvalidOperationException("Guide 명령의 실제 시작 설정 없음");
        var menuInput = _menuInput ?? throw new InvalidOperationException("Guide 명령의 실제 메뉴 입력 없음");
        var start = new MissionStartGlobals { SharedDenySalvage = _gameplay.DenySalvageBox, SharedDenyAscend = _gameplay.DenyAscendBox, Aux = new() { Shared = _gameplay.GameAux } };
        // 실제 AI brains 반납은 현재 detach된 미션 범위 참여자를 쓴다. R6 live 틱이 연결되면 같은 세션의 실제 brains로 교체한다.
        var players = new PlayerParticipation(new byte[9 * PlayerParticipation.PlayerStride], new uint[9 * PlayerParticipation.PlayerCount], new byte[9], new(), new());
        _nativeGuideOwner = new GuideMissionOwner(startup.Configuration, _driver.Input, _scriptStrings, players, start,
            _stateResources.Tutorial, _nativeGuideGlobals, new GuideMissionOwnerHooks
            {
                ReleaseFortRequest = () => { EndMods("leave"); ReleaseNativeTutorialFrame(); MissionFortRequest.ReleaseLoad(_nativeTransitions, ref _nativeGuideFortRequest); },
                SetAllowAll = allow => TotalMade.SetAllowAll(_gameplay.ProductionRestrictions, unchecked((int)allow)),
                Tell = target => menuInput.ShowTell(target),
                ShowStage = () => ShowNativeGuideStage(_nativeGuideOwner?.Runtime, _nativeGuideOwner?.Mission),
                // <c>CreateMission</c>의 이식 가능한 효과다. 일시 정지만 풀고 장면·표시·개시는 Start에서 잇는다.
                // 비튜토리얼 미션은 단계 반복을 타지 않으므로 전환을 여기서 예고한다. 설치는 다음 루프의 같은 부모가 수행한다(H-3a3).
                // 원문은 대본의 Fort 이름을 읽는다(`mission_->FortName()`).
                Created = runtime =>
                {
                    // cpppj CreateMission의 ClearPage처럼 앞 미션에서 열려 있던 안내 창을 모두 닫는다. 남겨 두면 Guide의 대화창 관문이
                    // 플레이어가 그 창을 닫을 때까지 다음 미션을 시작하지 않는다. (2026-12-25 DN 2.465)
                    _htmlWindows?.RequestCloseAll();
                    PauseNativeGame(false);
                    if (!runtime.Guided) _nativeTransitions.Post(new ClientDialogAction { Command = "LoadMissionWorld", Argument = _nativeGuideOwner?.Mission?.FortName() ?? runtime.Init.Name });
                },
            });
        // Tell 명령과 미션 안내 버튼은 현재 Guide 대본을 같은 조회 경로에서 읽는다.
        menuInput.MissionSection = name => (_nativeGuideOwner?.Mission ?? CurrentMissionScript)?.Section(name);
        menuInput.GuideCommand = input =>
        {
            var owner = _nativeGuideOwner ?? throw new InvalidOperationException("Guide 명령의 실제 owner 미연결");
            // 직접 진입이 소유한 Guide도 First를 실제 같은 미션 상태에서 소비한다.
            if (owner.Runtime is null && CurrentMissionGuide is { Guided: true } direct &&
                MissionGuideInput.DispatchFirst(input, () => MissionGuideInput.MissionFirst(direct.State, () => ShowNativeGuideStage(direct, CurrentMissionScript)))) return true;
            if (ShowNativeMissingFort(input)) return true;
            // 14차: 새 미션과 다시 하기는 이전 미션의 모드를 먼저 끝낸다. 2026-12-25 MOD-4a
            if (owner.Runtime is not null && (input.Code & InputCode.Release) == 0)
            {
                if ((input.Code & 0x03ffffff) == GuideMissionTransitions.ReloadCommand) EndMods("restart");
                else if ((input.Code & 0x03ffffff) is GuideMissionTransitions.BeginCommand or StartDemoCommand) EndMods("replace");
            }
            if (BeginNativeKeepIsland(input)) return true; // 21차 캠페인은 대본과 월드를 만들어 시작한다. 2026-12-29 DN 2.495
            if (owner.Dispatch(input)) return true;
            // 메인 메뉴 Demo 목록의 StartDemo는 MissionBegin과 같은 Guide 공장에 demo=1로 시작한다. (cpppj UberGump.cpp 1854행, 2026-12-19 2.286)
            if ((input.Code & 0x03ffffff) == StartDemoCommand)
            {
                if ((input.Code & InputCode.Release) == 0) owner.Begin(_scriptStrings.Resolve(unchecked((uint)input.Y)), 1);
                return true;
            }
            // 현재 Guide의 원본 튜토리얼 사건은 일반 Gump보다 먼저 같은 입력을 받는다.
            return (CurrentNativeTutorialFrame()?.Event(input) ?? 0) != 0;
        };
        // 원문 매 프레임의 Guide 현재 조회·대기 관문·단계 반복을 같은 순서로 잇는다.
        // 근거: cpppj `UberGump.cpp` 523~547행의 guideHooks(current·pending·dialogsClear·stage·postpone·release·invalidStage)와
        // `RawMissionGuide.Run`의 진행(현재→Flags&8 반납→대기 관문→Flags&1 전진→단계→6 종료) 순서다.
        // 월드 접속 중 대기는 월드 설치(H-3)와 토큰 귀속을 함께 잇는다. 비튜토리얼 즉시 개시와 Start 몸체는 H-1f3b3b에서 잇는다.
        _nativeGuideStages = new RawMissionGuide(OriginalEdition.Patch1078, new MissionGuideHooks
        {
            Current = () =>
            {
                var runtime = _nativeGuideOwner?.Runtime;
                return runtime is { Guided: true } ? runtime.State : null;
            },
            Pending = () =>
            {
                uint next = BinaryPrimitives.ReadUInt32LittleEndian(_localState.State.Next.Span);
                return (uint)((_nativeTransitions.Pending || next != 0) ? 1 : 0);
            },
            DialogsClear = () => _mainMenu is null || _mainMenu.Tree.LifeState.DialogCount == 0,
            Stage = (state, sequence) => RunNativeGuideStage(sequence),
            Postpone = _ =>
            {
                var gate = (_nativeGuideOwner?.Runtime ?? throw new InvalidOperationException("Guide 재지연의 실제 미션 없음")).Gate;
                if (gate.NextStageSeconds != 0.0) gate.NextStageSeconds = (double)gate.DelaySeconds + _clientClock.GameTime.Value;
            },
            Release = () => (_nativeGuideOwner ?? throw new InvalidOperationException("Guide 단계 반복의 실제 owner 미연결")).Release(),
            InvalidStage = () => throw new InvalidOperationException("Guide 현재 미션 순번0..6 위반"),
        });
    }

    /// <summary>맵 파일이 없는 미션의 시작 명령을 안내 창으로 바꾼다.</summary>
    /// <param name="input">MissionBegin·StartDemo인지 확인할 입력 사건이다.</param>
    /// <returns>안내를 열고 시작 명령을 소비했으면 참이다.</returns>
    /// <remarks>진행 중인 미션이 있으면 그대로 둔다. 2026-12-25 DN 2.451에서 R7-03 사용자 결정으로 추가했다.</remarks>
    private bool ShowNativeMissingFort(InputEvent input)
    {
        uint command = input.Code & 0x03ffffff;
        if (command is not (GuideMissionTransitions.BeginCommand or StartDemoCommand) || (input.Code & InputCode.Release) != 0 || input.Y <= 100) return false;
        if (_startup is not { } startup || _menuInput is not { } menu || _scriptStrings.Resolve(unchecked((uint)input.Y)) is not { Length: > 0 } mission || KeepIslandStages.IsMission(mission)) return false;
        if (MissingFortNotice.Find(startup.Configuration, mission) is not { } fort) return false;
        ErrorLog.Note("맵 파일이 없어 미션을 시작하지 않음: " + mission + " (" + fort + ".fort)");
        menu.ShowNotice(MissingFortNotice.Body(ClientSurfaceGlobals.RootLanguageNumber(startup.Configuration.Configuration.Get("currentLanguage")), fort));
        return true;
    }

    /// <summary>같은 프레임의 실제 Guide 단계 반복을 메뉴 Tick 뒤·Fort/Meta Poll 앞에서 실행한다.</summary>
    /// <remarks>
    /// 사용법은 제품 프레임 입력에서 메뉴 Tick 다음에 한 번 부른다. 미션이 없으면 아무 것도 하지 않으며,
    /// Init 뒤(LoadMissionFort·next7 예약)에는 대기 관문이 다음 단계 전진을 막고 재지연만 수행한다.
    /// </remarks>
    public void RunNativeGuideStages() => _nativeGuideStages?.Run();
}
