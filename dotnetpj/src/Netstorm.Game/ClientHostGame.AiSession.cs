using Netstorm.Core.Original;

// R6-G1 AI 세션 진입점 6종의 실제 Game 장치 결선이다.
namespace Netstorm.Client.Host;

/// <summary>미션 세션의 AI 진입점 6종을 실제 Game 장치에 잇는다.
/// 근거: cpppj RawCampaignSession.cpp 2886~2965행 조립·RawCampaignRitual.inc 160행·원본 00485e40 전역 보충 부모.
/// 2026-12-13 R6-G1에서 추가했다.</summary>
public sealed partial class ClientHostGame
{
    /// <summary>AI 수집자 드롭 효과음·전략/사제 종속 통지·이동/배치 송신·희생 음악 요청기를 실제 Game 장치에 결선한다.
    /// 본체가 아직 없는 갈래(건설 요청·장면 소리·너겟 보충)는 호출 시 명시 실패를 유지한다.</summary>
    /// <param name="session">결선할 미션 세션이다.</param>
    /// <param name="audio">실제 장기 음향이다.</param>
    private void BindNativeAiSessionEntryPoints(HostSession session, HostMissionAudio audio)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(audio);
        // 수집자 드롭 효과음은 같은 장기 음향의 droppiece.wav 전역 재생에 잇는다. 근거: cpppj 2897행 collectors dropSound 조립.
        session.BindAiCollectorDropSound(() => { _ = audio.PlayAmbient("droppiece.wav", 0, 0, 0, 0, 0); });
        // 전략·사제 종속 통지는 같은 장기 건설의 실제 너겟 보충 부모에 잇는다. 근거: 원본 00485e40 인자 없는 전역 보충 부모.
        session.BindAiStrategyDependentNotice(() => _surfaceGlobals.Construction.ReplenishNuggets());
        session.BindPriestDependentNotice(() => _surfaceGlobals.Construction.ReplenishNuggets());
        // 이동 송신은 같은 실제 연결 등록표의 가상 송신에 잇는다. 상대가 없으면 버리고 R11 peer 배송은 R11에서 잇는다. 근거: cpppj 2963행 hooks send.
        session.BindAiMoveSendRequest(SendNativeAiMoveRequest);
        // 배치 송신은 같은 세션의 실제 건설 요청 본체에 잇는다. checkpoint 전에는 미설치로 명시 실패한다. 근거: cpppj 2889행 deployment request.
        session.BindAiDeploySendRequest(request => SendNativeAiDeployRequest(session, request));
        // 희생 의식 음악은 같은 장기 장면 음악 감독의 이름 요청에 잇는다. 근거: cpppj RawCampaignRitual.inc 160행 request music 조립.
        session.BindAiSacrificeMusicRequest(name => audio.RequestSceneMusic(name));
    }

    /// <summary>AI 이동 요청을 같은 실제 연결 등록표로 가상 송신한다. 상대·수송이 없으면 버리고 예외로 꾸미지 않는다.</summary>
    /// <param name="target">보낼 대상 값이다. 원본 이동 송신은 9를 쓴다.</param>
    /// <param name="packet">보낼 이동 패킷이다.</param>
    private void SendNativeAiMoveRequest(int target, byte[] packet)
    {
        ArgumentNullException.ThrowIfNull(packet);
        // 단일 미션은 로컬 서버가 다음 프레임에 받는다. (2026-12-19 2.287)
        _ = (_missionSession ?? throw new InvalidOperationException("AI 이동 요청의 실제 Session 없음")).SendMissionRequest(target, packet);
    }

    /// <summary>AI 배치 확인 요청을 같은 세션의 실제 건설 요청 본체로 보낸다. 본체 설치 전에는 명시 실패한다.</summary>
    /// <param name="session">건설 요청 본체를 빌릴 미션 세션이다.</param>
    /// <param name="request">보낼 건설 확인 요청이다.</param>
    /// <remarks>2026-12-13 R6-G3에서 배치 직전 PrepareConstruction 대응을 이었다.
    /// 근거: cpppj RawCampaignSession.cpp 2889행 deployment request 조립이다.</remarks>
    private static void SendNativeAiDeployRequest(HostSession session, ConstructionConfirmRequest request)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.PrepareWorldConstructionRequest();
        _ = session.RequestWorldConstruction(request);
    }
}
