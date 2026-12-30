// Graph.cpp의 정수 표면 연결·flood·병합과 기존 그래프 표 관리 경로다.
#pragma once
#include "o/SquidFinder.h"
#include "o/RawCheckingFlag.h"
#include <functional>
#include <string_view>
#include <map>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 GraphRecovery, GraphRecord, GraphDiagnostics 등 형식이 있다.
namespace netstorm::o {
// 전역 재구성은 전체 표면/풀 계약을 보장한 입력에서만 선택한다.
enum class GraphRecovery { Reject,FullPool };
// 원본 그래프 레코드의 6바이트 WORD 세 개다. 전체 초기화만 0번 reserved의 low byte를 바꾼다.
struct GraphRecord { /* surfaces: 표면 객체의 공간·연결·수명 처리 자료. */ /* inUse: 내부 사용. */ /* reserved: 예약영역. */ std::int16_t surfaces{},inUse{},reserved{}; };
// 현재 checking과 원문 식/파일/행의 실제 진단 서비스를 빌리는 Graph 공통 입력이다.
struct GraphDiagnostics {
    RawCheckingFlag checking{}; //005e4794의 전체 현재 DWORD이며 진단 복귀 뒤 다시 읽는다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; // 선택한 원문 진단이 복귀하면 현재 기록 쓰기를 계속한다.
};
//00462a50/CD0045b530의 현재6BYTE 행을 처리한다. 진단이 고친 같은 행을 다시 읽고 reserved는 보존한다.
void RemoveGraphSurface(GraphRecord& record,OriginalEdition edition,const GraphDiagnostics& diagnostics={});
// 00462ac0/CD0045b560의 현재 sentinel 두 WORD를 검사한다. 진단 복귀 뒤 checking과 두 번째 WORD를 다시 읽으며 CD는 아무것도 읽지 않는다.
void CheckGraphSentinel(const GraphRecord& sentinel,OriginalEdition edition,const GraphDiagnostics& diagnostics={});
// 실제 raw 슬롯의 그래프 byte와 state를 표면 스냅샷 번호에 연결한 입력이다.
struct GraphMembership { /* id: 대상을 구별하는 식별 번호. */ std::uint16_t id{}; /* graph: 서로 연결된 표면의 Graph 소속을 관리하는 처리기. */ /* state: 처리 중 조회·갱신하는 상태 (std::uint8_t graph{254},). */ std::uint8_t graph{254},state{}; };
// 서로 연결된 표면의 Graph 번호와 소속 목록을 관리하는 처리기이다.
class Graph {
public:
    // 원본 정상 그래프 수·무효 번호·전체 표 폭·flood 스택 크기다.
    static constexpr std::size_t kCount=251,kTableSize=255,kFloodSize=4096;
    // kInvalid: 기준 무효.
    static constexpr std::uint8_t kInvalid=254;
    // 표면 탐색기 수명은 Graph보다 길어야 한다. 기존 표/스택을 이어 받고 생략한 표는 빈 표와 sentinel로 만든다.
    Graph(const SurfaceFinder& surfaces,std::span<const GraphMembership> members,std::span<const GraphRecord> records={},
        std::span<const std::uint32_t> stack={});
    // 첫 미사용 번호만 확보한다. 지역 스냅샷의 자동 전역 재구성은 허용하지 않는다.
    std::uint8_t Allocate();
    // 00463330 ↔ CD 0045c390의 소진 경로. 전체 표면 입력에서 재구성 뒤 첫 번호를 확보한다.
    std::uint8_t AllocateWithRecovery();
    // 00463110 ↔ CD/10.37 0045bd60. 전체 SID 순회·임시 번호·flood·임시 해제를 복원한다.
    // resetAll=false는 기존 표에 여유가 있을 때 무효 번호만 수집한다. 전체 표면 입력이 필요하다.
    void Rebuild(bool resetAll);
    // 00462e50 ↔ CD 0045c460. 254는 그대로 두고 유효 레코드의 앞 두 WORD만 지운다.
    void Free(std::uint8_t graph);
    // 00462a50 ↔ CD 0045b530. 활성/양수일 때 감소하고 0이 되면 미사용으로 전환한다.
    void Remove(std::uint8_t graph,const GraphDiagnostics& diagnostics={});
    // 00462f10 ↔ CD 0045bb90. 원본 LIFO 순서·중복 push·WORD 감김·변경 수를 유지한다.
    std::uint32_t Flood(std::uint16_t id,std::uint8_t graph);
    // 004633c0 ↔ CD 0045b7d0. 가장 큰 이웃 그래프에 붙이고 나머지를 flood로 병합한다.
    void Add(std::uint16_t id,GraphRecovery recovery=GraphRecovery::Reject);
    // 004637b0 ↔ CD/10.37 0045bfd0의 삭제 준비. 죽은 원천의 이웃 무리를 탐색 순서로 분리한다.
    // rebuild는 분할 정책이며 recovery와 구별한다. FullPool이면 내부 번호 소진 시 재구성한다.
    void Detach(std::uint16_t id,std::span<const std::uint16_t> connections,bool rebuild=false,std::uint8_t removedSurfaces=1,
        GraphRecovery recovery=GraphRecovery::Reject);
    // 위치 조회의 다른 SID에서 고른 번호와 삭제 원천의 타입/프레임을 구별한다.
    // sourceFlags2는 특수 위치 정보 타입의 마지막 bit 8 판단에만 사용하며 전체 풀 재구성 입력은 바꾸지 않는다.
    void DetachAt(std::uint16_t source,std::uint8_t graph,std::span<const std::uint16_t> connections,
        bool rebuild=false,std::uint8_t removedSurfaces=1,GraphRecovery recovery=GraphRecovery::Reject,
        std::optional<std::uint32_t> sourceFlags2={});
    // 레코드/전체 스택/번호는 읽기 전용으로 제공한다. 스택의 미사용 흔적도 보존한다.
    std::span<const GraphRecord> Records() const;
    // 원본 LIFO 스택의 사용 후 흔적도 검사할 수 있게 전체를 읽는다.
    std::span<const std::uint32_t> FloodStack() const;
    // 표면 객체의 현재 그래프 번호를 읽는다.
    std::uint8_t Number(std::uint16_t id) const;
    // 그래프 연산이 보존한 raw 상태 입력을 읽는다.
    std::uint8_t State(std::uint16_t id) const;
    // 앞 251개 레코드에서 inUse가 0이 아닌 개수를 센다.
    std::size_t InUse() const;
private:
    // 예외가 발생하면 공개 함수의 복사본을 버려 원래 표/번호/스택을 보존한다.
    void RebuildImpl(bool resetAll);
    // 동일 복사본 안에서 재구성하여 Add/Detach가 보관한 객체/레코드 참조를 무효화하지 않는다.
    std::uint8_t AllocateForOperation(GraphRecovery recovery);
    // 호스트 메모리 산술 대신 입력 번호를 검증한다.
    static void CheckNumber(std::uint8_t graph,bool allowInvalid);
    // 손상된 연결·과도한 스택 입력이 있으면 복사본을 버리기 위한 내부 처리다.
    std::uint32_t FloodImpl(std::uint16_t id,std::uint8_t graph);
    // 원본 연결 목록·최대 크기 선택·병합의 내부 처리다.
    void AddImpl(std::uint16_t id,GraphRecovery recovery);
    // 실패 시 기존 표/번호/스택을 보존하도록 복사본에서 삭제 준비를 처리한다.
    void DetachImpl(std::uint16_t id,std::uint8_t graph,std::span<const std::uint16_t> connections,bool rebuild,
        std::uint8_t removedSurfaces,GraphRecovery recovery,std::optional<std::uint32_t> sourceFlags2);
    // surfaces_: 표면 객체의 공간·연결·수명 처리 자료.
    const SurfaceFinder& surfaces_;
    // records_: 기록.
    std::array<GraphRecord,kTableSize> records_{};
    // stack_: 스택.
    std::array<std::uint32_t,kFloodSize> stack_{};
    // members_: 멤버.
    std::map<std::uint16_t,GraphMembership> members_;
};
}
