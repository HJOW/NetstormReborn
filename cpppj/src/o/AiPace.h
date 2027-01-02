// 11차 난이도의 행동 속도를 인공지능마다 따로 보관하고 계산한다. 배율이 1(보통·어려움)이면 모든 값이 원본과 같다.
// 설정 세 값(다리·재생산·행동 간격)은 AiDifficulty가 곱하고, 여기서는 원본이 상수로 둔 대기와 유닛 명령의 간격을 맡는다.
#pragma once
#include <cstdint>
#include <map>

namespace netstorm::o { // 게임 규칙 계산만 두며 화면·설정 파일·Session에 의존하지 않는다.
// 인공지능 하나의 행동 속도다. 본체 저장소(RawAiBrainMemory)가 본체마다 하나씩 갖는다(2027-01-02 CP1615 추가).
class AiPace {
public:
    // 새 인공지능의 배율을 정하고 이전 기록을 지운다. 2면 두 배 느리고 0.5면 두 배 빠르다. 0 이하나 비유한 값은 1로 둔다.
    void Reset(double factor);
    // 현재 배율이다.
    double Factor() const;
    // 원본의 고정 대기(초)에 배율을 곱한다.
    double Wait(double seconds) const;
    // 한 프레임에 살펴볼 칸 수를 배율로 나눈다. 최소 1이다.
    std::int32_t Budget(std::int32_t cells) const;
    // 신전·워크샾을 배치한 시각을 적는다.
    void PlaceBuilding(double now);
    // 에너지 시설을 배치한 시각을 적는다.
    void PlaceSupply(double now);
    // 신전·워크샾이 완공된 뒤 다음 건설이 가능한 시각이다. 원본은 바로(0) 풀린다. 배율이 1보다 크면 짓는 데 걸린 시간의 (배율-1)배를 더 쉰다.
    double FinishBuilding(double now);
    // 신전·워크샾을 짓고 나서 쉬는 중인지 답한다. 새 워크샾의 생산 준비가 휴식과 겹치지 않게 미루는 데 쓴다. 배율이 1 이하면 늘 거짓이다.
    bool Resting(double now) const;
    // 에너지 시설이 완공된 뒤 다음 에너지 시설이 가능한 시각이다. 계산은 FinishBuilding과 같다.
    double FinishSupply(double now);
    // 사제나 채취 유닛에 새 명령을 내려도 되는지 답한다. moving은 지금 이동 중인지다. 배율이 1보다 크면 이동을 마친 뒤 이동한 시간의 (배율-1)배를 쉰다.
    bool UnitReady(std::uint32_t unit, bool moving, double now);
private:
    // 유닛 하나의 마지막 이동 기록이다.
    struct Walk {
        bool moving{};       // 마지막으로 보았을 때 이동 중이었는지다.
        double started{};    // 그 이동을 처음 본 시각이다.
        double seen{};       // 이동 중인 것을 마지막으로 본 시각이다.
        double ready{};      // 다음 명령이 가능한 시각이다.
    };
    // 배치 시각에서 쉴 시간을 구하고 기록을 비운다.
    double Finish(double& placed, double now) const;
    double factor_{1.0};             // 배율이다.
    double building_{-1.0};          // 짓고 있는 신전·워크샾의 배치 시각이며 음수면 없다.
    double supply_{-1.0};            // 짓고 있는 에너지 시설의 배치 시각이며 음수면 없다.
    double rested_{};                // 신전·워크샾을 짓고 난 휴식이 끝나는 시각이다.
    std::map<std::uint32_t, Walk> walks_; // 유닛 번호별 이동 기록이다. 배율이 1 이하면 쓰지 않는다.
};
}
