using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 일반 전투 로그인 상태기계와 클라이언트 큰 효과를 같은 Game 장치에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>
/// 원문 CampaignClientServices/StateHooks의 로그인8~18 상태와 28h/2b/67 수신 효과를 실제 Game 소유자에 결선한다.
/// 사용법: 일반 전투 준비 뒤 <see cref="PrepareNativeBattleLoginState"/>로 같은 720BYTE 분배기를 만들고
/// <see cref="CreateNativeGeneralBattleLoginClientEffects"/>를 <see cref="HostGeneralBattleLoginServices.Client"/>로 넘긴 뒤
/// <see cref="HostSession.PrepareGeneralBattleLogin"/>을 호출한다. 자연 State7→8 프레임 소비는 b3f가 이 RunState를 부른다.
/// 2026-12-05 1.785 H-1f3a3b3d에서 로그인9~14 상태 소비와 나머지 큰 효과의 Game 결선을 시작하려고 추가했다.
/// </summary>
public sealed partial class ClientHostGame
{
    /// <summary>이번 일반 전투가 소유하는 로그인 상태 분배기다. 준비 전 조회는 명시 실패한다.</summary>
    private RawLocalMissionState? _nativeBattleLoginState;

    /// <summary>
    /// 같은 720BYTE 블록과 HTML 배경으로 로그인 상태8~18 분배기를 실제 Game 장치에 결선한다.
    /// </summary>
    /// <param name="session">같은 준비된 일반 전투 Session이다.</param>
    /// <remarks>
    /// 이 단계에서 실제로 연결하는 것은 상태 로그/진단, 벽시각, 17/18 결과 로그, 로그인 타이머, 진행 창 정리다.
    /// 연결/송신/이미지 같은 나머지 갈래는 b3f에서 같은 분배기에 추가하며, 누락은 해당 상태에 도달할 때 명시 실패한다.
    /// </remarks>
    public void PrepareNativeBattleLoginState(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        if (_nativeBattleLoginState is not null) throw new InvalidOperationException("일반 전투 로그인 상태 분배기 중복 준비");
        Memory<byte> background = (_htmlWindows?.Parser ?? throw new InvalidOperationException("일반 전투 로그인 상태의 실제 HTML 배경 없음")).Globals.Background;
        _nativeBattleLoginState = new RawLocalMissionState(OriginalEdition.Patch1078, _localState.State,
            CampaignMissionStarting.BindGlobals(_surfaceGlobals, background), new()
            {
                LogState = value => WriteNativeDiagnosticLog(29, "로컬 미션 상태 " + value + "\n"),
                Assertion = () => throw new InvalidOperationException("로그인 Native 즉시 요청의 기존 첫DWORD 비영"),
                InvalidState = value => throw new InvalidOperationException("로그인 Native 상태 미연결:" + value),
                WallSeconds = _surfaceGlobals.WallSeconds,
                // 원문 State17/18과 같은 레벨1d 결과 로그를 현재 진단 장치에 남긴다.
                ReconnectResult = accepted => WriteNativeDiagnosticLog(29, accepted ? "Reconnection accepted\n" : "Reconnection denied\n"),
                // State13의 실제 로그인 타이머 시작은 같은 장기 Login이 소유한다.
                LoginTimer = start => session.GeneralBattleLogin.Timer.Run(start),
                CloseProgress = CloseNativeMissionLoading,
            });
    }

    /// <summary>현재 로그인 상태 분배기의 공통144BYTE 실행이다. 28h 응답·2b·67 등이 같은 RunState로 부른다.</summary>
    public void RunNativeBattleLoginState() =>
        (_nativeBattleLoginState ?? throw new InvalidOperationException("일반 전투 로그인 상태 분배기 미준비")).Run();

    /// <summary>
    /// 같은 Session의 로그인 클라이언트 큰 효과를 실제 Game 장치로 만든다.
    /// </summary>
    /// <param name="session">같은 준비된 일반 전투 Session이다.</param>
    /// <returns>고정 수신 2b/67/81 등이 사용할 효과 묶음이다. 아직 결선하지 않은 갈래는 null로 남겨 도달 시 명시 실패한다.</returns>
    /// <remarks>2026-12-05 1.785에서 H-1f3a3b3d의 나머지 클라이언트 효과 중 실제 장치가 있는 항목만 연결했다.</remarks>
    public MissionClientPacketHooks CreateNativeGeneralBattleLoginClientEffects(HostSession session)
    {
        RequireNativeGeneralBattleFortSession(session);
        HostStartupScene startup = _startup ?? throw new InvalidOperationException("일반 전투 로그인 효과의 실제 설정 없음");
        return new()
        {
            Assertion = WriteNativeGeneralBattleLoginAssertion,
            ConfigInt = key => { int value = 0; startup.Configuration.ReadInt(key, ref value); return value; },
            WallSeconds = _surfaceGlobals.WallSeconds,
            Clock = WindowsCrtClock.Read,
            ResetCamera = () => ResetNativeGeneralBattleCamera(session),
            RefreshSp = RefreshNativeGeneralBattleLogin,
            LocalFort = owner => LoadNativeGeneralBattleLocalFort(session, owner),
            OpenFortImage = owner => OpenNativeGeneralBattleRemoteFort(session, owner),
            ReadFortImage = (owner, image) => ReadNativeGeneralBattleRemoteFort(session, owner, image.Span),
            PeerAddress = owner => session.CampaignTransport.PeerAddress(unchecked((int)owner)),
            SaveReconnect = () => WriteNativeSavedState(session),
            PlayerNotice = (kind, owner, parameter) => NativeWarnings.BattleStatus(unchecked((int)kind), unchecked((int)owner), unchecked((int)parameter)),
            AddChat = (subscriber, name, channel) => _ = _chatGlobals.Channels.AddToChannel(subscriber, name, channel),
            ObserverAssertion = (expression, file, line) => _surfaceGlobals.Storage.AssertDisplay(expression, file, line),
            RunState = RunNativeBattleLoginState,
        };
    }
}
