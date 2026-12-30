// 건물 Pop/Unpop의 옆면 표면 단어와 원본 다리 진단을 같은 raw 공간에 적용한다.
#pragma once
#include "o/RawCheckingFlag.h" // 현재 checking DWORD를 빌리는 상태 뷰다.
#include "o/SidPool.h"
#include "o/SquidHash.h"
#include <functional>
#include <string_view>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 BuildingSpaceState, RawBuildingSpace 형식이 있다.
namespace netstorm::o {
// 원본 타입 전역과 현재 debug 전역이다. 섬 확인은 영역 번호나 소유자를 조회하지 않는다.
struct BuildingSpaceState {
    // islandType: island 자산을 타입 표에서 찾는 번호.
    // bridgeType: 다리 자산을 타입 표에서 찾는 번호.
    std::uint32_t islandType{},bridgeType{};
    // debug: 원본 assert 경계와 진단 출력을 검사할지.
    RawCheckingFlag debug{};
};
// 표면 WORD 지도는 실제 해시 0단계 배열이다. 복사 지도는 사용하지 않는다.
class RawBuildingSpace {
public:
    void BindChecking(const std::int32_t& value) { state_.debug.Bind(value); } // 현재 물리 실행기가 원문 진단 DWORD를 직접 빌린다.
    void BindCurrentIslandType(const std::uint32_t& value) { currentIslandType_=&value; } //실제Client의현재isle TYPE를HasIsland비교위치에서읽는다.
    void BindCurrentIslandType(std::uint32_t&&)=delete;void BindCurrentIslandType(const std::uint32_t&&)=delete; //임시TYPE주소를장기실행기에보관하지않는다.
    void BindCurrentBridgeType(const std::uint32_t& value) { currentBridgeType_=&value; } // 같은 World의 현재 TYPE DWORD를 빌리며 값의 owner는 처리기보다 오래 살아야 한다.
    void BindCurrentBridgeType(std::uint32_t&&)=delete;void BindCurrentBridgeType(const std::uint32_t&&)=delete; // 임시 TYPE의 주소를 보관하지 않는다.
    void BindNotifyDiagnostics(RawCheckingFlag checking,std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion); // 현재 checking 뷰와 선택된 원문 진단의 정상 복귀 장치를 함께 연결한다.
    // 사용 순서: 실제 풀/해시/타입으로 생성하고 같은 SquidPop/Unpop에 SetBuildingSpace로 등록한다.
    RawBuildingSpace(SidPool& pool,const SquidHash& hash,std::span<const RiftTypeRecord> types,BuildingSpaceState& state);
    // 0040da00/CD 004abac0: 지도 밖이면 0, 그 외 해당 칸의 WORD SID를 반환한다.
    Sid Surface(int x,int y) const;
    // 0046f680/CD 004bdd20: 지면 타입이 현재 islandType인지만 확인한다. float 경계는 0 방향 절삭이다.
    bool HasIsland(float x,float y) const;
    // Pop의 옆면 한 칸이다. 표면 플래그와 건물 자체의 현재 좌표 지면을 확인해 BYTE/WORD를 쓴다.
    void PopSide(int x,int y,float buildingX,float buildingY) const;
    // Unpop의 옆면 한 칸이다. 표면 플래그 검사 없이 유효 SID의 낮은 BYTE 비트 1/2를 지운다.
    void UnpopSide(int x,int y) const;
    // 004214a0/CD 00448c10: PATCH는 현재 TYPE/extra/checking/nibble 뒤 진단 복귀를 보존하고 CD는 버려지는 포인터 계산만 한다.
    void NotifySurface(Sid sid) const;
    // 서로 다른 풀/해시의 혼용을 구성 단계에서 거부한다.
    void ValidateSpace(const SidPool& pool,const SquidHash& hash) const;
private:
    // 원본 유효 번호 후보는 free 상태라도 쓰므로 일반 AllocatedBytes 필터를 적용하지 않는다.
    std::span<std::uint8_t> Bytes(Sid sid) const;
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // hash_: 좌표별 객체 후보를 찾는 공간 해시.
    const SquidHash& hash_;
    // types_: 타입 번호로 속성·플래그를 조회하는 타입 표.
    std::span<const RiftTypeRecord> types_;
    // state_: 원본 타입 전역과 현재 debug 전역이다. 섬 확인은 영역 번호나 소유자를 조회하지 않는다 (BuildingSpaceState).
    BuildingSpaceState& state_;
    const std::uint32_t* currentIslandType_{}; //실제Client만장기isle TYPE를공유하며독립입력은기존state.islandType을유지한다.
    const std::uint32_t* currentBridgeType_{}; // 미연결 독립 입력만 state의 기존 값 사본을 사용한다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> notifyAssertion_; // 같은 Client/독립 호출자의 실제 진단 장치다. 도달 시에만 요구한다.
};
}
