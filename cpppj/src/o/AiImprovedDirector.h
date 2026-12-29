// 20차 개선 AI: AI 본체(token)마다 개선 전략 상태(AiImprovedPlan)를 보관하고 기존 AI의 프레임 순서에 끼워 넣는 연결 계층이다.
// 전략 계산은 AiImprovedStrategy의 순수 함수가 하고, 이 클래스는 수명(등록/삭제)·평가 주기·기존 다리 경로 상태의 전환만 맡는다.
// 사용법: Session이 AI 생성 직후 Register, 소멸 직전 Forget을 호출한다. 프레임마다 준비 단계 뒤 Update, 다리 단계에서 Bridges를 호출하고
//         Bridges가 참이면 기존 다리 전략(RawAiBridgeStrategies::Update)을 건너뛴다. 기존 전략으로 등록된 AI에는 모든 호출이 아무 일도 하지 않는다.
// (2026-12-24 신규: CP-AI20)
#pragma once
#include "o/AiPriestSafety.h"
#include <functional>
#include <map>
#include <string_view>

namespace netstorm::o { // 게임 규칙 계산만 두며 UI·설정 파일에 의존하지 않는다. 월드 접근은 모두 hook으로 받는다.
// 개선 전략이 현재 월드를 읽고 기존 다리 진행을 실행하는 경계다. 모두 Session이 공급한다.
struct AiImprovedDirectorHooks {
    std::function<AiImprovedWorld(std::uint32_t)> world; // token의 AI 시점에서 본 현재 월드 스냅샷이다. 게임 상태·난수를 바꾸지 않는 읽기 전용 조회다.
    std::function<AiFootholdStatus(std::uint32_t, float, float)> advance; // 거점 좌표로 기존 다리 진행을 한 번 실행한다(RawAiBridgeStrategies::Foothold).
    std::function<void(std::uint32_t)> resetPath; // 기존 다리 경로 상태(+3cc/+3d0/+3d4/+3d8/+5f0)를 원본 목표 변경 때와 같은 값으로 초기화한다.
    std::function<bool(std::uint32_t, float&, float&)> pathPoint; // 현재 다리 끝 좌표(+3d0/+3d4)다. 지도 안의 유효한 좌표면 참이다.
    std::function<void(std::uint32_t, std::string_view)> log; // 관측용 한 줄 로그다. 비어 있으면 남기지 않는다.
};
// AI별 개선 전략 상태의 소유자다. Session 하나에 하나를 두며 Session과 함께 사라진다.
class AiImprovedDirector {
public:
    // now는 게임 논리 시각의 참조다. hooks.world/advance/resetPath/pathPoint는 개선 전략 AI가 있으면 반드시 필요하다.
    AiImprovedDirector(const double& now, AiImprovedDirectorHooks hooks, AiImprovedWeights weights = DefaultAiImprovedWeights());
    // 새 AI 본체를 등록한다. 같은 token이 이미 있으면 새 상태로 바꾼다(이전 계획이 남지 않는다).
    void Register(std::uint32_t token, std::uint32_t owner, AiPolicy policy);
    // AI 본체가 사라질 때 계획·예약·제외 목록을 모두 버린다. 없는 token은 무시한다.
    void Forget(std::uint32_t token);
    // 모든 계획을 버린다(미션 전환·정리).
    void Clear();
    // token의 전략 판본이다. 등록되지 않았으면 기존 전략이다.
    AiPolicy Policy(std::uint32_t token) const;
    // 평가 주기가 되었으면 스냅샷을 받아 전략을 다시 평가한다. 기존 AI의 준비 단계 뒤에 호출한다.
    void Update(std::uint32_t token);
    // 거점이 있으면 기존 다리 경로 상태를 거점용으로 전환해 한 번 진행하고 참을 돌려준다. 거점이 없으면 경로 상태를 원본 목표용으로 되돌리고 거짓을 돌려준다.
    bool Bridges(std::uint32_t token);
    // 배치 표적 점수 보정이다(RawAiDropTargets의 adjust hook).
    std::int32_t AdjustScore(std::uint32_t token, std::uint32_t target, std::int32_t score);
    // 반복 배치 허용 여부다(RawAiDropSelection의 allowRepeat hook).
    bool AllowRepeat(std::uint32_t token, std::uint32_t target);
    // 방금 성공한 배치의 예정 화력을 기록한다.
    void NoteDeployment(std::uint32_t token, std::uint32_t target, float dps);
    // 관측용 조회다. 등록되지 않았으면 nullptr이다.
    const AiImprovedPlan* Plan(std::uint32_t token) const;
    // token의 사제 안전 상태다. 기존 전략이거나 등록되지 않았으면 nullptr이다. (2026-12-29 CP1592에서 추가)
    AiPriestPlan* Priest(std::uint32_t token);
    // 소유자 번호로 찾는 관측용 조회다. 없으면 nullptr이다.
    const AiImprovedPlan* PlanOfOwner(std::uint32_t owner) const;
    // 소유자 번호로 찾는 사제 안전 관측이다. 기존 전략이거나 없으면 nullptr이다. (2026-12-29 CP1592에서 추가)
    const AiPriestPlan* PriestOfOwner(std::uint32_t owner) const;
    // 등록된 AI 수다(검사용).
    std::size_t Size() const;
private:
    // AI 하나의 계획과 마지막 스냅샷에서 얻은 다리 보충 정보다.
    struct Entry {
        AiImprovedPlan plan;        // 전략 상태다.
        AiPriestPlan priest;        // 자기 사제의 안전 판단 상태다.
        double bridgePeriod{};      // 마지막 평가 때의 다리 보충 주기(초)다.
        std::int32_t bridgeStock{}; // 마지막 평가 때의 다리 재고 목표다.
        AiImprovedReason logged{AiImprovedReason::None}; // 마지막으로 로그에 남긴 결론이다(같은 결론을 되풀이해 적지 않는다).
        std::uint32_t loggedGeneration{}; // 마지막으로 로그에 남긴 거점 번호다.
    };
    Entry* Find(std::uint32_t token); // 개선 전략으로 등록된 항목만 돌려준다.
    void Log(std::uint32_t token, Entry& entry); // 결론이나 거점이 바뀌었을 때만 한 줄 남긴다.
    const double& now_; // 게임 논리 시각이다.
    AiImprovedDirectorHooks hooks_; // 월드 접근 경계다.
    AiImprovedWeights weights_; // 전략 가중치다.
    std::map<std::uint32_t, Entry> entries_; // token별 상태다. 순회 순서가 고정된 컨테이너를 쓴다.
};
}
