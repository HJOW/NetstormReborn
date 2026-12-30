// 원본 State.cpp 004b88c0의 다음 루프 상태 전환 자리. 현재는 단일 플레이 UI 전환만 연결한다.
#pragma once
#include "client/DialogScript.h"
#include <deque>
#include <functional>
#include <cstdint>
#include <optional>
#include <string_view>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ClientPhase, State 형식이 있다.
namespace netstorm::client {
// 클라이언트가 지금 어느 화면 단계(메인 메뉴, 대화상자, 로딩, 브리핑, 미션)에 있는지 나타낸다.
enum class ClientPhase { MainMenu, Dialog, LoadingMission, Briefing, Mission };
// 메뉴·미션 전환에 사용하는 상태와 현재 월드이다.
class State {
public:
    // 입력 중에는 현재 화면을 삭제하지 않고 다음 루프에 명령을 보낸다.
    void Post(DialogAction action);
    // 루프 시작 시 하나 꺼낸다. 빈 큐는 아무 전환도 만들지 않는다.
    std::optional<DialogAction> Take();
    std::optional<DialogAction> TakeAfterPoll(const std::function<void()>& poll); // Poll 진입 전의 같은 대기 요청만 꺼낸다. 새 요청/취소 뒤 교체 요청은 다음 Tick까지 보존한다.
    // 원본 Guide의 pending 관문에 현재 다음 루프 전환 유무를 공급한다. 별도 완료 표식을 만들지 않는다.
    bool Pending() const;
    bool Cancel(std::string_view command); // 해당 소유자의 정확한 내부 명령만 취소한다. 다른 대기 요청은 보존한다.
    // 현재 UI/미션 단계.
    ClientPhase phase{ClientPhase::MainMenu};
private:
    // pending_: 후속 처리 전까지 보류하는 요청이나 상태.
    std::deque<DialogAction> pending_;
    std::uint64_t pendingSequence_{}; // 호스트 큐 항목의 수명만 구별한다. Native State 번호·phase·완료 표식과 별개이며 새 항목을 받을 때만 증가한다.
};
}
