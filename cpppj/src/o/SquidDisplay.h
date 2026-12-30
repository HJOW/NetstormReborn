// 공통 update88/update8c의 raw 프레임·SHP 경계 갱신. 클라이언트 장치에는 의존하지 않는다.
#pragma once
#include "o/RiftType.h"
#include <array>
#include <cstdint>
#include <span>
#include <vector>
#include "o/RawCheckingFlag.h"
#include <stdexcept>
#include <string>
#include <string_view>
#include <functional> //World없는실제표시도현재Client카메라/viewport를조회한다.

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 SquidDisplayRect, SquidDisplayFrame, SquidDisplayShape 등 형식이 있다.
namespace netstorm::o {
// Squid 출력 요청에서 사용하는 사각형 경계이다.
struct SquidDisplayRect { /* left: 사각형의 왼쪽 경계. */ /* top: 사각형의 위쪽 경계. */ /* right: 사각형의 오른쪽 경계. */ /* bottom: 사각형의 아래쪽 경계. */ int left{},top{},right{},bottom{}; }; // right/bottom 제외.
// Squid 표시 프레임의 크기·핫스폿·부가 좌표이다.
struct SquidDisplayFrame {
    std::int16_t width{},height{},hotspotX{},hotspotY{}; // SHP 프레임 앞 12바이트의 signed short.
    float cellWidth{},cellHeight{}; // 같은 프레임 앞 36바이트의 float. 픽셀 크기와 별도로 해시 단계에 쓴다.
    float cellHotspotX{},cellHotspotY{}; // 월드 수집에서 폭/높이와 같은 float 추가 헤더의 기준점을 사용한다.
    std::int16_t muzzleX{},muzzleY{}; // SHP +0x20/+0x22의 signed short 포구다. 앞쪽 그림 기준점과 구별해 사정선에 쓴다.
    float walkStepX{},walkStepY{}; // SHP 추가 헤더+0x10/+0x14의 보행 간격이다. 표시 수집용 기준점과 구별해48bb40에 공급한다.
};
// Squid 표시용 셰이프와 프레임 치수 목록이다.
struct SquidDisplayShape {
    int frameCount{}; // 타입 +0x114의 클러스터 수. 그림자/abstract 레이어를 포함하지 않는다.
    bool loaded{}; // 원본 타입 +0xdc의 null 여부를 빈 배열과 구별한다.
    // frames: 타입별 프레임 자료.
    std::vector<SquidDisplayFrame> frames;
};
// Squid 출력 좌표를 투영할 화면 영역과 카메라이다.
struct SquidDisplayView {
    int cameraX{},cameraY{},zoom{65536}; // 원본 카메라 픽셀과 Q16 배율.
    // viewport: 월드 그림을 투영하고 자를 화면 사각형.
    SquidDisplayRect viewport;
};
//43d40의 같은 TYPE 이름/프레임 개수와 세 인자로 오류 상세를 만든다. 임의 포인터/strdup 힙은 공유하지 않는다.
std::string BuildSquidFrameAssertionDetail(std::span<const RiftTypeRecord> types,std::span<const SquidDisplayShape> shapes,std::uint32_t type,std::int32_t frame,std::uint32_t abstract);
// Squid 출력 요청을 실제 렌더러에 연결하는 인터페이스이다.
class SquidDisplaySink {
public:
    // Renderer 또는 독립 변경 표의 수명을 호출자가 관리한다.
    virtual ~SquidDisplaySink()=default;
    // 원본 전체 갱신/표시 억제 전역에 대응한다.
    virtual bool Suppressed() const=0;
    // 원본 순서대로 main·shadow 영역과 플래그를 전달한다.
    virtual void Invalidate(SquidDisplayRect rect,std::uint32_t flags)=0;
    virtual RawCheckingFlag Checking() const { return {}; } // 독립 기존 장치는 checking0이며 실제 World는 같은 Storage의 현재 뷰를 반환한다.
    virtual void FrameError(std::uint32_t,std::int32_t,std::uint32_t) { throw std::logic_error("표시 오류 상세 writer 미연결"); } // 선택된43d40만 실제 저장소를 요구한다.
    virtual void Assertion(std::string_view,std::string_view,std::uint32_t) { throw std::logic_error("표시 원문 진단 장치 미연결"); } // 진단 장치가 복귀하면 표시 부모가 현재 TYPE을 다시 조회한다.
    virtual void MetaRefresh(std::span<const std::uint8_t>) { throw std::logic_error("현재 메타 섬 파생 표시 갱신 장치 미연결"); } //004787c0은 같은 실제 Client/Pool·Gump 장치가 필요한 독립88 몸체다.
};
// 타입·프레임 자료와 카메라에서 객체 출력 요청을 만드는 처리기이다.
class SquidDisplay {
public:
    // 타입 번호와 같은 인덱스의 SHP 목록을 받는다. 두 목록과 sink는 이 객체보다 오래 살아야 한다.
    SquidDisplay(OriginalEdition edition,std::span<const RiftTypeRecord> types,
        std::span<const SquidDisplayShape> shapes,SquidDisplaySink& sink,SquidDisplayView view);
    // 카메라/viewport 변경은 호출자의 전체 갱신과 함께 사용한다.
    void SetView(SquidDisplayView view);
    void BindView(std::function<SquidDisplayView()> view); //실제장기표시는현재view를읽고독립표시는기존값형SetView계약을유지한다.
    // 프레임 연결부가 같은 판본/타입 목록을 쓰는지 구성 때 확인한다.
    void ValidateFrameBinding(OriginalEdition edition,std::span<const RiftTypeRecord> types) const;
    // 00419850의 현재 프레임 검사와 실제 SHP 칸 크기 공급이다. CD의 표 밖 메모리 접근은 예외로 거부한다.
    std::array<float,2> FrameSize(OriginalEdition edition,std::span<const std::uint8_t> bytes,int frame) const;
    // 공간 쓰기 전에 미지원 vtable·물리 프레임 범위·판본 불일치를 확인한다.
    void Validate(OriginalEdition edition,std::span<const std::uint8_t> bytes,std::uint32_t flags) const;
    // 공통 가상 메서드의 프레임/extra 비트를 읽어 변경 표에 등록한다.
    void Update(std::span<const std::uint8_t> bytes,std::uint32_t flags=0);
    // Renderer의 원본 경계 계산 함수. 표시 억제/선택 확장은 여기서 적용하지 않는다.
    SquidDisplayRect Bounds(std::size_t type,int frame,float x,float y) const;
private:
    void Mark(std::size_t type,int frame,float x,float y,std::uint32_t marker); //4990d0의 기존 공통 억제/본그림/그림자 변경 등록을 순서대로 수행한다.
    // 패치의 frameCheck(false) 경로에서 invalid frame/null/해제 흔적이면 갱신하지 않는다.
    bool PatchFrameValid(std::size_t type,int frame) const;
    // edition_: 판본별 필드 배치와 동작을 선택하는 원본 버전.
    OriginalEdition edition_;
    // types_: 타입 번호로 속성·플래그를 조회하는 타입 표.
    std::span<const RiftTypeRecord> types_;
    // shapes_: 프레임의 크기·그림 데이터를 조회하는 셰이프 자료.
    std::span<const SquidDisplayShape> shapes_;
    // sink_: 계산한 그림 요청을 실제 출력에 전달하는 대상.
    SquidDisplaySink& sink_;
    // view_: 출력 범위·원점·카메라를 공유하는 뷰.
    SquidDisplayView view_;
    std::function<SquidDisplayView()> currentView_; //현재Client/짧은World대여의조회만보관하고카메라사본을동기화하지않는다.
    SquidDisplayView CurrentView() const; //각원문투영/clip위치에서같은현재장치를재조회한다.
};
}
