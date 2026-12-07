// 메뉴 경로 미션 시작을 원문 State7 부모 아래로 옮긴다 (H-3a).
using System.Buffers.Binary;
using Netstorm.Client;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

namespace Netstorm.Client.Host;

// 메뉴 경로 미션 진입의 실제 Game 전환 소비·State7 부모다. 2026-12-07 H-3a1에서 추가했다.
public sealed partial class ClientHostGame
{
    /// <summary>같은 프레임에 Guide가 예약한 미션 전환을 실제 State7 미션 부모로 소비한다.</summary>
    /// <remarks>
    /// 사용법은 제품 프레임 입력에서 메뉴 Tick 뒤·Guide 단계 반복 앞에 한 번 부른다. 예약이 없으면
    /// 아무 것도 하지 않는다. 원문은 같은 전환 큐를 다음 루프에서 `LoadMissionWorld(fort)`로 설치한다
    /// (cpppj `UberGump.cpp`의 loadmissionfort 분기: "같은 전환 큐의 다음 루프에서만 설치한다").
    /// Init이 예약한 다음7·Zone 순번·지연 요청을 같은 순서로 넘긴다.
    /// </remarks>
    public void PollNativeMissionTransition()
    {
        ClientDialogAction? action = _nativeTransitions.Take();
        if (action is null) return;
        if (action.Command == "LoadMissionFort") LoadOwnedNativeMissionWorld(action.Argument);
        else throw new InvalidOperationException("미션 전환의 원문 명령 위반:" + action.Command);
    }

    /// <summary>같은 State7의 정리·캡처·CD·전투 prefix 뒤 이전 Session 참조 제거를 확인하고 월드 본체 설치로 넘긴다.</summary>
    /// <param name="fortName">전환 큐가 다음 루프까지 소유한 요새 이름이다.</param>
    /// <remarks>
    /// 사용법은 `PollNativeMissionTransition`에서 `LoadMissionFort` 전환마다 한 번 부른다. 원문
    /// `UberGump::LoadMissionWorld`의 10.78 분기(요청 확인→`RunCampaignMissionStarting`→본체) 중 요청 확인과
    /// State7 앞부분을 잇는다. 앞부분(캡처→정리→CD→명령 숨김→복원→전투 모드→장면 시작)은 전투 경로와 같은
    /// `PrepareOwnedNativeBattleStarting`(H-2)을 공유한다. 정리는 이전 미션 Runtime/Session을 반납하므로
    /// 그 뒤 이전 참조가 남아 있으면 원문과 같이 실패한다 (`if (world_) throw`). 월드 본체 설치(개발용 직접
    /// `StartMission` 본체의 이전)는 H-3a2에서 잇는다. H-1f3b3b의 Start도 그때 함께 닫는다.
    /// </remarks>
    public void LoadOwnedNativeMissionWorld(string fortName)
    {
        ArgumentException.ThrowIfNullOrEmpty(fortName);
        GuideMissionOwner owner = _nativeGuideOwner ?? throw new InvalidOperationException("미션 부모의 실제 Guide owner 없음");
        if (owner.Mission is null || owner.Runtime is null)
            throw new InvalidOperationException("미션 부모의 현재 Script/Runtime 계약 위반");
        LocalMissionStateStorage state = _localState.State;
        if (BinaryPrimitives.ReadUInt32LittleEndian(state.Next.Span) != 7)
            throw new InvalidOperationException("미션 State7 월드의 실제 다음7 예약 필요");
        // 원문 공통부는 부모 몸체 전에 next7을 current로 복사하고 다음 첫DWORD를 지운다.
        // 전투 경로(`LoadOwnedNativeBattleWorld`)와 같은 순서이며 H-1f3b3b의 next7 소비·committed다.
        state.Next.Span.CopyTo(state.Current.Span);
        BinaryPrimitives.WriteUInt32LittleEndian(state.Next.Span, 0);
        var request = new ClientNativeBattleStartingRequest { Reconnect = false, TextAddress = false };
        PrepareOwnedNativeBattleStarting(request, BeginNativeLoading);
        // 원문은 정리의 실제 반납을 확인한 뒤에만 새 Session을 만든다.
        if (_missionSession is not null || _missionRuntime is not null)
            throw new InvalidOperationException("미션 State cleanup 뒤 이전 World 대여가 남아 있음");
        // 월드 본체 설치는 H-3a2에서 잇는다.
        throw new InvalidOperationException("미션 월드 본체 설치 미연결(H-3a2)");
    }
}
