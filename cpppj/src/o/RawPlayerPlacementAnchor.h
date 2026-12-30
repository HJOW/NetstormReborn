// Player 배치 기준점의 현재 작업장/추가 목록·그래프·종속 조건과 거리 선택을 복원한다.
#pragma once
#include "o/RawCanonPlacementPermission.h"
#include "o/RawContainedFinder.h"
#include "o/SquidPostPop.h"
#include <string_view>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 PlayerPlacementAnchorState, PlayerAnchorSelection, RawPlayerPlacementAnchor 형식이 있다.
namespace netstorm::o {
// 플레이어 배치 앵커 처리 중 조회·갱신하는 상태 묶음이다.
struct PlayerPlacementAnchorState {
    std::uint32_t graphReady{},invalidGraph{254},ignoreRestrictions{}; // 실제 그래프 활성·무효 번호와 독립 raw용 종속 조건 우회 fallback이다.
    std::uint32_t fenceType{},windArcherType{}; // 패치 raw graph getter가 surface 이외에도 허용하는 두 현재 타입 번호다.
    const std::uint32_t* sharedFullDeck{}; // 실제0054db14 owner를 빌리며 상태 값 복사도 같은 주소의 현재 값을 소비한다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> graphAssertion; //00462bc0의 mySid 진단이 복귀하면 원문대로0을 반환한다.
    const std::uint32_t& IgnoreRestrictions() const { return sharedFullDeck ? *sharedFullDeck : ignoreRestrictions; } // 후보별 종속 조회 뒤 DWORD 전체를 정규화 없이 다시 읽는다.
};
// 플레이어 앵커 선택한 대상과 배치 기준 정보이다.
struct PlayerAnchorSelection {
    std::uint32_t sid{}; // 후보가 하나면 그대로, 여러 개면 소유자/거리 선택의 원본 반환이다.
    std::vector<std::uint32_t> candidates; // 순서·중복·40개 상한을 유지한 함수 내부 임시 목록의 관찰이다.
};
// Player 배치 기준점의 현재 작업장/추가 목록·그래프·종속 조건과 거리 선택을 복원한다.
class RawPlayerPlacementAnchor {
public:
    // 원본 별도 추가 목록을 공통 factories와 구분한다. 모든 자료는 이 객체보다 오래 살아야 한다.
    RawPlayerPlacementAnchor(const SidPool& pool,std::span<const RiftTypeRecord> types,std::span<const std::uint16_t> surfaces,
        const SquidPostPopState& bookkeeping,const SquidPostPopList& additional,const ContainedFinderState& contained,
        const PlayerPlacementAnchorState& state);
    // 0048fdb0 / CD 00406f80: 그래프→작업장→조건부 추가 목록→하나/거리 선택 순서의 DWORD 반환이다.
    std::uint32_t Locate(std::uint32_t owner,std::uint32_t type,float x,float y) const;
    // 같은 몸체의 임시 후보 목록을 함께 돌려주어 원본 순서/제한 관찰을 대조한다.
    PlayerAnchorSelection Inspect(std::uint32_t owner,std::uint32_t type,float x,float y) const;
    // 00462b80 / CD 0045b670: 0.9999를 더해 0쪽 절삭한 surface 지도에서 raw graph BYTE를 읽는다.
    std::uint32_t GraphAt(float x,float y) const;
    // 00462bc0 / CD 0045b6f0: SID 0→surface raw 번호 또는 비표면 좌표 조회다.
    std::uint32_t GraphFor(std::uint32_t sid) const;
    // 0048fd30 / CD 00406ef0: owner가 같은 후보의 거리/float 최소값(초기 9999)을 비교한다. CD는 NaN도 채택한다.
    std::uint32_t Nearest(std::span<const std::uint32_t> candidates,std::uint32_t owner,float x,float y) const;
    // 권한 함수가 같은 raw 풀만 연결하도록 참조를 제공한다.
    const SidPool& Pool() const;
private:
    // WORD SID로 좁히기 전에 실제 풀과 번호의 물리 범위를 검사한다.
    std::span<const std::uint8_t> Raw(std::uint32_t sid) const;
    // 패치의 surface/특수 타입 assert 계약을 보존하고 graph BYTE를 읽는다.
    std::uint32_t RawGraphByte(std::uint32_t sid) const;
    // 기존 실제 contained 커서의 타입·mask 0x10·요청 kind 조건을 사용한다.
    bool HasContained(std::uint32_t parent,std::uint32_t kind) const;
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    const SidPool& pool_;
    // types_: 타입 번호로 속성·플래그를 조회하는 타입 표.
    std::span<const RiftTypeRecord> types_;
    // surfaces_: 표면 객체의 공간·연결·수명 처리 자료.
    std::span<const std::uint16_t> surfaces_;
    // bookkeeping_: 객체 종류·소유자별 등록 목록과 개수를 관리하는 장부.
    const SquidPostPopState& bookkeeping_;
    // additional_: 추가.
    const SquidPostPopList& additional_;
    // contained_: 객체 내용물의 생성·검색·등록 처리 자료.
    const ContainedFinderState& contained_;
    // state_: 처리 중 조회·갱신하는 상태 (const PlayerPlacementAnchorState).
    const PlayerPlacementAnchorState& state_;
};
// 같은 풀의 실제 Player 조회를 후보 권한의 필수 경계에 연결한다.
std::function<std::uint32_t(std::uint32_t,std::uint32_t,float,float)> MakePlayerAnchorQuery(
    const SidPool& pool,const RawPlayerPlacementAnchor& anchor);
}
