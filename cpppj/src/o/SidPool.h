// Squid.cpp의 SID 풀을 복원한다. 원본 번호에는 이 경로의 세대 비트가 없으며 월드 임시 번호와 별개다.
#pragma once
#include "o/RiftType.h"
#include <array>
#include <cstdint>
#include <functional>
#include <span>
#include <string_view>
#include <vector>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 Sid, SidLayout, SidDeletion 등 형식이 있다.
namespace netstorm::o {
class SquidFactory;
class SquidUnpop;
class SquidForms;
// 암묵적인 런타임 SquidId 변환을 막는 원본 슬롯 번호다.
struct Sid {
    // value: 읽기·쓰기·통지에 전달하는 값.
    std::uint16_t value{};
    // 원본 슬롯 번호끼리만 비교한다.
    bool operator==(const Sid&) const = default;
};
// 판본별 raw 슬롯 크기와 서버/예측 영역의 시작 번호다.
struct SidLayout { /* stride: 원본 객체 슬롯 하나의 바이트 크기. */ /* serverFirst: 서버 슬롯 영역의 첫 번호. */ /* predictableFirst: 예측 슬롯 영역의 첫 번호. */ std::uint32_t stride{},serverFirst{},predictableFirst{}; };
// 원본이 반납 직전에 보존하는 최근 삭제 기록 한 항목이다.
struct SidDeletion { /* sid: 원본 풀에서 객체를 찾는 SID 번호. */ /* type: 타입 표에서 객체 종류를 찾는 번호. */ std::uint32_t sid{},type{}; };

// 긴 Pool이 현재 권한/종류/진단만 빌리고 실제 삭제는 짧은 World 대여에서 선택하게 한다.
struct SidAllocationBindings {
    const std::uint32_t* disallow{}; //005c8458의현재금지DWORD이며독립미연결은원문BSS0이다.
    const bool* boss{}; //00540bc4의현재권한이며소진복구를선택할때만필요하다.
    const std::uint32_t* bridgeType{}; //005411a0의현재전체DWORD로BYTE TYPE와비교한다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; //원문단언정상복귀뒤같은위치에서계속하며실행중장치교체를허용한다.
    std::function<void(Sid)> reclaim; //현재가상+10을flags0으로호출하는실제World삭제경계다.
    std::function<void()> dump; //CD 소진의0041f3e0 객체 덤프만 실행하며 프로세스 요약을 덧붙이지 않는다.
    std::function<void(std::string_view)> detail; //CD004875b0의 상세를 현재 Client owner에 복사한다.
    std::function<void(std::string_view)> tell; //CD 회수 뒤004c3dc0의 현재 Tell 부모에 이름을 전달한다.
};

// 원본 SID 영역별 자유 슬롯과 예측 슬롯을 할당·반납하는 저장소이다.
class SidPool {
public:
    // 기존에 확보한 풀의 초기화 경로를 복원한다. sharedServer는 Pool보다 오래 살아야 하며 없으면 기존 server 입력을 보유한다.
    // CRT malloc의 포인터/실패 처리 자체는 복제하지 않는다.
    SidPool(OriginalEdition edition,std::uint32_t capacity,bool server=true,const bool* sharedServer=nullptr);
    // 004abb10 ↔ CD 004aaad0: capacity>0이면 풀 크기를 다시 확보하고, 0/음수면 기존 풀을 초기화한다.
    // 삭제 기록은 유지한다. 호출자는 기존 프로세스/UI를 먼저 정리해야 하며 양수 재확보 뒤 빌린 span은 무효다.
    void Reset(std::int32_t capacity=0);
    // 004952d0/CD004cff20: 같은 두20항목 기록을 other→client 순서로 지운다. 하위 Reset 자체는 기존처럼 기록을 보존한다.
    void ClearDeletionHistory();
    // 004af1d0 ↔ CD 004aae40. bit 1=예측, bit 2=클라이언트이며 예측이 우선한다.
    Sid Allocate(std::uint32_t flags=0);
    void BindAllocation(SidAllocationBindings bindings); //실제장기전역/현재World삭제장치를연결한다.할당이나값초기화는수행하지않는다.
    // 004abf60 ↔ CD 004ab250. void 객체만 반납하며 raw 슬롯을 지운 뒤 이전 타입 번호를 남긴다.
    void Release(Sid sid);
    // 004abe00 ↔ CD 004aad30. free 서버 슬롯을 번호순으로 다시 잇고 기존 freeCount에 더한다.
    void RebuildServer();
    // 파생 생성자의 후속 연결 지점이다. 이미 할당한 슬롯에만 raw 필드를 쓸 수 있다.
    std::span<std::uint8_t> AllocatedBytes(Sid sid);
    // 슬롯·풀·삭제 기록을 읽기 전용으로 제공한다. 32비트 원본 포인터를 호스트 포인터로 해석하지 않는다.
    std::span<const std::uint8_t> Slot(Sid sid) const;
    // 풀 전체의 raw 바이트를 읽기 전용으로 돌려준다.
    std::span<const std::uint8_t> Bytes() const;
    // 클라이언트 또는 서버 구역의 삭제 기록을 돌려준다.
    std::span<const SidDeletion> Deletions(bool client) const;
    // 검증과 후속 어댑터에 필요한 판본별 경계·카운터·머리/꼬리를 반환한다.
    SidLayout Layout() const;
    // base 생성 시 서버 전용 owner/HP 초기화 여부를 반환한다.
    bool IsServer() const;
    // 타입 표와 같은 판본의 생성자/가상 배치를 사용하도록 판본을 반환한다.
    OriginalEdition Edition() const;
    // 풀의 SID 용량을 돌려준다.
    std::uint32_t Capacity() const;
    const std::uint32_t& CapacityValue() const; //005c847c의 같은 현재 DWORD를 빌린다. Reset 뒤에도 값 사본을 유지하지 않는 진단용이다.
    // 풀의 남은 빈 슬롯 수를 돌려준다.
    std::uint32_t FreeCount() const;
    // 예측 할당에 쓰는 커서 위치를 돌려준다.
    std::uint32_t PredictableCursor() const;
    std::uint32_t& PredictableCursorValue(); //005424b0의 같은 현재 카운터를 Login/metadata에 빌린다. 별도 동기화 사본을 만들지 않는다.
    // 클라이언트 또는 서버 구역의 첫 빈 SID를 돌려준다.
    Sid FirstFree(bool client) const;
    // 클라이언트 또는 서버 구역 빈 목록의 꼬리 SID를 돌려준다.
    Sid Tail(bool client) const;
private:
    // Take는 free 슬롯도 받되 풀 목록/카운터를 고치지 않으므로 전용 어댑터만 raw 접근을 허용한다.
    friend class SquidFactory;
    // 지정 내장 Form의 Take는 슬롯 일부만 쓰고 목록/카운터를 유지한다.
    friend class SquidForms;
    // 공간 해제는 raw next와 void만 갱신하고 풀 목록/반납은 별도로 유지한다.
    friend class SquidUnpop;
    // 원본 건물 옆면은 유효 번호이면 free/비자산 후보의 WORD도 갱신한다.
    friend class RawBuildingSpace;
    // 원본 선택 가상+7c는 물리 범위 안 free/dead 슬롯의 extra에도 한 비트를 쓴다.
    friend class RawSquidSelection;
    // 운반 후보 평가는 물리 범위 안 free/dead 후보의 임시 거리 WORD+8도 갱신한다.
    friend class RawCarrierChoice;
    // 포획수신은생성효과뒤free가바뀌어도현재물리BYTE의dead만고친다.
    friend class RawCarrierPickup;
    // Cast/Drop은 내용물의 free 상태에 새 관문을 추가하지 않고 물리 상태 BYTE+22를 쓴다.
    friend class RawCarrierDrop;
    friend class RawBridgeEditor; //원문 전체 품질 순회는 예약/free 여부를 다시 검사하지 않고 같은 물리 슬롯에 WORD/프레임을 직접 쓴다.
    friend class RawBridgeDecay; //붕괴의 WORD/프레임 직접 쓰기는 칸 효과 뒤 새 free/예약 관문을 추가하지 않는다.
    friend class RawGraph; // 원문 Graph setter는 진단 복귀 뒤 현재 물리 슬롯의 graph BYTE를 쓰며 새 free 관문을 추가하지 않는다.
    friend class RawSquidLevel; // 원문 base+84는 예약/free 슬롯과 진단 뒤 반납된 슬롯에도 현재 상태 BYTE만 쓰며 풀 목록은 갱신하지 않는다.
    friend class RawConstructionPlace; //실제442c80은 isVoid 진단 복귀 뒤 예약/free 여부를 추가하지 않고 물리 슬롯에 배치 필드를 쓴다.
    friend class RawSquidDestroy; // 실제 PATCH 공통 삭제는 free 진단보다 먼저 같은 물리 슬롯의 dead 비트를 쓴다.
    // 원본 short next 필드를 little endian으로 읽거나 쓴다. serverHead는 0번 슬롯+14의 겹친 객체다.
    std::uint16_t ReadNext(std::size_t offset) const;
    // 원본 short next 필드를 offset에 little endian으로 써넣는다.
    void WriteNext(std::size_t offset,std::uint16_t next);
    // 슬롯 주소 산술을 수행하기 전에 번호 범위를 검사한다.
    std::size_t Offset(Sid sid) const;
    Sid AllocateCd(std::uint32_t flags); //CD004aae40의 진단·고정 후보 회수·현재 목록 선택을 복원한다.
    void AssertAllocation(std::string_view expression,std::uint32_t line,std::string_view file={}) const; //판본별 할당의 선택된 단언만 현재 장치로 보낸다.
    // 반납 기록의 20항목 이동을 복원하며 마지막 항목은 버린다.
    void Record(Sid sid,std::uint8_t type);
    // layout_: 좌표 배치 계산 또는 판본별 필드 위치 정보.
    SidLayout layout_;
    SidAllocationBindings allocation_; //Pool보다긴전역주소와같은Storage의현재대여조회만보관한다.
    // capacity_: 확보한 저장소의 최대 항목 수.
    // freeCount_: 반납 상태인 슬롯의 개수.
    // predictableCursor_: 다음 예측 슬롯 할당을 시작할 번호.
    std::uint32_t capacity_{},freeCount_{},predictableCursor_{};
    // server_: 서버 전용 초기화와 동작을 적용할지.
    bool server_{};
    const bool* sharedServer_{}; // Pool보다 오래 사는 실제 서버 bool이다. 미연결 독립 풀만 기존 server_ 입력을 읽는다.
    // bytes_: 필드 접근이나 파일 읽기에 사용하는 원시 바이트.
    std::vector<std::uint8_t> bytes_;
    // tails_: 할당 영역별 자유 슬롯 연결 목록의 꼬리 번호.
    std::array<std::uint16_t,2> tails_{};
    // deletions_: 최근 삭제한 객체의 번호·타입 기록.
    std::array<std::array<SidDeletion,20>,2> deletions_{};
};
}
