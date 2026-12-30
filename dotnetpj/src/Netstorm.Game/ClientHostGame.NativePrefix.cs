using Netstorm.Client.Player;

// 실제팔레트설치와첫메뉴사이의Client초기화호출순서를유지한다.
namespace Netstorm.Client.Host;

/// <summary>같은시계/Player의Native시작prefix를제품호스트에연결한다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>같은Client의실제시계/Frame/보정owner다.</summary>
    private readonly ClientClockGlobals _clientClock;
    /// <summary>같은Frame캡처/음향프레임/메뉴Tick/편집Poll을스크립트입력전에원문순서로실행한다.</summary>
    private void PrepareNativeFrameInput()
    {
        if (_clientClock.Initialized) _clientClock.CaptureFrame(_clock.Milliseconds);
        Netstorm.Client.Automation.ExperienceTrace.Frame(unchecked((ulong)_clientClock.Frame.Value.Number), _clock.Milliseconds);
        _missionAudio?.SetFrame(unchecked((uint)_clientClock.Frame.Value.Number));
        // 메뉴 Tick이 예약한 Fort State(예: Edit 목록의 next1)를 같은 프레임의 실제 분배기가 먼저 소비한다.
        // 그 뒤에 편집 선택 Poll이 남은 예약을 잘못 가로채지 않게 순서를 지킨다.
        bool callbackActive = _missionSession is { HasCampaignTransport: true } activeSession
            && activeSession.CampaignTransport.Transport.ConnectionCallbackActive();
        _menuInput?.Tick();
        // Guide가 예약한 미션 전환(LoadMissionFort)은 단계 반복보다 먼저 다음 루프에 소비한다.
        // 원문은 같은 전환 큐를 다음 루프에서 LoadMissionWorld(fort)로 설치한다(H-3a1).
        PollNativeMissionTransition();
        // 메뉴 Tick이 예약한 Guide 단계(예: Begin 뒤 가상 단계)를 같은 프레임의 실제 분배기보다 먼저 진행한다.
        // 단계가 예약한 Fort/State(예: Init의 next7)는 뒤 Poll이 같은 순서로 소비한다.
        RunNativeGuideStages();
        if (!callbackActive)
        {
            PollNativeMainMenuState();
            PollNativeGeneralBattleLoginFrame();
        }
        // 재생 중인 효과음 수는 메뉴·State 뒤, 패킷 앞의 원문 위치에서 다시 센다. (2026-12-27 DN 2.482)
        _missionAudio?.CountPlaying();
        _editor?.Poll();
        // 메뉴 Tick 이후 같은 메타 전송의 송신과 수신을 입력보다 먼저 진행한다.
        if (_nativeMetaTransport is { Released: false } meta) meta.Pump();
        // 일반 전투 Session의 송신 flush·시계 보정 폴링·수신 Poll을 원문 PollMissionPackets 위치에서 진행한다.
        if (_missionSession is { HasCampaignTransport: true, EditorWorldLoading: false } battle)
        {
            // 앞 프레임에 보낸 단일 미션 서버 요청을 먼저 처리한다. (2026-12-19 2.287)
            _ = battle.DeliverLocalMissionRequests();
            battle.CampaignTransport.Flush();
            _nativeBattleClockSynchronization?.Poll();
            _ = battle.CampaignTransport.Poll();
            PollLanModFailure();
        }
        // 편집 월드의 건설 요청도 같은 로컬 루프백(서버 9)을 지난다. 비우고 받지 않으면 놓은 다리·유닛이 확정되지 않고
        // 어두운 예측 조각으로만 남는다. 2026-12-19 2.326
        else if (_gameplay.World.Editor != 0 && _nativeEditorPacketLease is not null && _nativeEditorTransport is { Released: false } editorWire)
        {
            editorWire.Flush();
            _ = editorWire.Poll();
        }
        // 예약된 State7 전투 시작은 이번 프레임에서 실제 Source/월드를 소비한다.
        // 월드 설치가 메타 Session을 정리하므로 같은 프레임의 메타 Pump 뒤에 둔다.
        RunPendingNativeBattleStartFrame();
        // LAN 대기실 설치는 앞 프레임의 합의 뒤에 실행한다. 2026-12-23 DN 2.397.
        RunPendingNativeLanBattleFrame();
        PollNativeLanLobby();
    }
    /// <summary>팔레트뒤Clock값대입/보정연결/실제Player초기화를순서대로실행하고정상복귀뒤만완료를기록한다.</summary>
    private void InitializeNativePrefix()
    {
        _nativeClockStartup.Run(InitializeNativeFullTime);
        _nativePlayerStartup.Run(() => ClientPlayerRuntime.Initialize(_gameplay));
    }

    /// <summary>
    /// 원문00461090 앞뒤의 InitFullTime이다. epoch 기준 초와 최초 프레임 캡처를 같은 시계에 반영한다.
    /// </summary>
    /// <remarks>
    /// 사용법: 제품 시작의 팔레트 뒤 한 번만 호출한다. 고정 시각 모드가 아니면 원문처럼 UTC 초가 바뀐 뒤
    /// 밀리초 원점과 epoch 기준 초(0x32c85780)를 함께 잡고, 최초 FrameTime을 캡처해 첫 프레임 delta에 epoch 전체가 들어가지 않게 한다.
    /// 2026-12-05 1.783 DN-MP-08에서 cpppj ClientMain.cpp 402~404행의 초 경계/epoch 기준/최초 캡처 누락을 반영하려고 추가했다.
    /// </remarks>
    private void InitializeNativeFullTime()
    {
        // 원본 time32 기준 초를 계산할 때 빼는 UTC 초 원점이다.
        const uint ClockEpoch = 0x32c85780U;
        uint origin = _clock.Milliseconds, baseSeconds = 0;
        if (!_clock.FixedEnabled)
        {
            // 원본은 UTC 초가 바뀐 뒤 밀리초 원점과 time32 기준 초를 함께 잡는다. 바쁜 대기 대신 OS에 양보한다.
            int previousSecond = _clock.UnixSeconds;
            // UTC 초가 바뀌는 순간까지 1ms씩 쉬며 기다린다.
            while (_clock.UnixSeconds == previousSecond) Thread.Sleep(1);
            origin = _clock.Milliseconds; baseSeconds = unchecked((uint)_clock.UnixSeconds - ClockEpoch);
        }
        _clientClock.InitializeFullTime(origin, baseSeconds);
        // 실제 InitFullTime의 최초 캡처이며, 고정 시각 검사 모드는 기존 프레임 번호 순서를 유지한다.
        if (!_clock.FixedEnabled) _clientClock.CaptureFrame(_clock.Milliseconds);
    }
}
