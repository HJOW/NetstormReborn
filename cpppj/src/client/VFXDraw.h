// 원본 VFX 셰이프 형식과 8비트 그리기. 창·DirectDraw 장치 관리는 별도 복원 대상이다.
#pragma once
#include <array>
#include <cstdint>
#include <memory> // 같은 읽기전용 파일 view 또는 값형 vector의 수명을 공유한다.
#include <span>
#include <string>
#include <vector>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ShapeRect, ShapeFrame, ShapeBlock 등 형식이 있다.
namespace netstorm::client {
// 셰이프 그림의 사각형 경계이다.
struct ShapeRect {
    std::int32_t left{}, top{}, right{}, bottom{}; // 원본의 양 끝을 포함하는 좌표.
};
// 셰이프 프레임의 위치·크기와 픽셀 데이터 정보이다.
struct ShapeFrame {
    std::array<std::uint16_t, 2> bounds{}; // 원본 헤더 순서: 그림 상자 높이·폭.
    std::array<std::uint16_t, 2> origin{}; // 원본 헤더 순서: 그림 상자 안의 기준점 y·x.
    ShapeRect rect{}; // 기준점에 상대적인 실제 압축 픽셀 영역.
    std::size_t offset{}, end{}; // 파일 안의 프레임 시작과 다음 레코드 경계.
    std::uint32_t colorMapOffset{}; // 블록 상대 주소. 기본 VFX 그리기는 이 값을 사용하지 않는다.
    // 좌표 대신 메타데이터가 들어 있는 레코드인지 검사한다. 바이트는 그대로 보존한다.
    bool IsSpecial() const;
};
// 같은 셰이프에 속한 프레임과 부가 정보의 묶음이다.
struct ShapeBlock {
    std::size_t offset{}; // 프레임 주소의 기준이 되는 "1.10" 헤더 위치.
    // frames: 타입별 프레임 자료.
    std::vector<ShapeFrame> frames;
};
// 객체 발자국·출력 크기·핫스폿을 계산할 프레임 치수이다.
struct SquidFrameMetrics {
    float cellWidth{},cellHeight{}; // SHP의 VFX 앞 36바이트: Pop의 hash level 입력.
    std::int16_t width{},height{},hotspotX{},hotspotY{}; // VFX 앞 12바이트: Renderer 경계 입력.
    float cellHotspotX{},cellHotspotY{}; // VFX 앞 28/24바이트: 월드 표시 수집의 float 기준점.
    float walkStepX{},walkStepY{}; // 추가 헤더+0x10/+0x14의 보행 간격이며 수집용 기준점과 별도다.
};
// 팔레트 인덱스 픽셀로 구성한 그림이다.
struct IndexedImage {
    // width: 가로 크기.
    // height: 세로 크기.
    std::size_t width{}, height{};
    std::vector<std::uint8_t> indices; // 0과 255도 유효한 불투명 색이다.
    std::vector<std::uint8_t> opacity; // 투명 건너뛰기는 색 번호와 분리하여 0/255로 저장한다.
    // 아래 네 값은 「향상된 에셋 사용」이 같은 그림의 두 배 그림을 찾는 출처다. 픽셀 계산은 읽지 않으며 새로 합성한 그림은 비워 둔다. (2026-12-30 CP1594)
    std::uint32_t shapeSource{},shapeBlock{},shapeFrame{}; // SHP 저장소 번호(0은 출처 없음)와 블록·프레임이다. 커서는 kEnhancedCursorSource와 그림 번호를 쓴다.
    std::string picture; // GIF에서 읽었으면 게임 자료 기준 경로다.
};

// 셰이프 저장소의 원본 바이트를 빌린 것이다. owner가 살아 있는 동안만 bytes를 읽는다.
struct ShapeSourceBytes { std::shared_ptr<const void> owner;std::span<const std::uint8_t> bytes; };
// 셰이프 블록과 프레임을 읽어 그림으로 변환하는 저장소이다.
class ShapeDatabase {
public:
    // 블록 상대 오프셋과 공유 프레임을 해석하고 파일 경계를 검증한다.
    explicit ShapeDatabase(std::vector<std::uint8_t> bytes);
    ShapeDatabase(std::span<const std::uint8_t> bytes,std::shared_ptr<const void> owner); // 실제 map/view를 복사 없이 빌리며 owner를 마지막 소비까지 유지한다.
    ShapeDatabase(const ShapeDatabase&)=default; // 변경 불가능한 바이트 소유권은 공유하고 파싱된 프레임 표는 값으로 복사한다.
    ShapeDatabase& operator=(const ShapeDatabase&)=default; // 같은 읽기전용 backing과 프레임 표를 함께 대입한다.
    ShapeDatabase(ShapeDatabase&& other) noexcept; // 이동 뒤 원본의 view를 비워 반납된 backing을 가리키지 않게 한다.
    ShapeDatabase& operator=(ShapeDatabase&& other) noexcept; // 이전 backing을 반납하고 이동한 view/표를 함께 보관한다.
    // 타입 로딩 순서에 대응하는 블록 목록을 돌려준다.
    std::span<const ShapeBlock> Blocks() const;
    std::span<const std::uint8_t> Bytes() const; // 글꼴 캐시 writer에 같은 보관 블록을 읽기 전용으로 제공하며 다시 인코딩하지 않는다.
    // 일반 VFX 파일과 달리 _shapes.shp에 들어 있는 Squid의 추가 헤더를 읽는다.
    SquidFrameMetrics SquidMetrics(std::size_t block,std::size_t frame) const;
    // VFX 프레임 앞의 원본 36바이트를 복사한다. Markup의 두 추가 WORD도 정규화 없이 보존한다.
    // 추가 헤더가 없는 순수 VFX/글꼴 프레임은 기존 메타데이터 조회와 같은 범위 오류로 거부한다.
    std::array<std::uint8_t,36> SquidHeader(std::size_t block,std::size_t frame) const;
    // RLE를 풀되 투명 픽셀과 팔레트 번호를 각각 보존한다.
    IndexedImage Decode(std::size_t block, std::size_t frame) const;
    // Decode가 그림에 적은 저장소 번호의 원본 바이트를 찾는다. 이미 반납됐거나 모르는 번호면 owner가 비어 있다. 향상된 에셋이 원천 해시를 확인할 때 쓴다. (2026-12-30 CP1594)
    static ShapeSourceBytes SourceBytes(std::uint32_t source);
private:
    std::shared_ptr<const void> byteOwner_; // 값형 vector 또는 실제 파일 map/view의 마지막 수명을 보관한다.
    std::span<const std::uint8_t> bytes_; // 같은 변경 불가능한 backing을 복사 없이 조회한다.
    std::uint32_t source_{}; // 이 바이트의 저장소 번호다. 복사본은 같은 바이트이므로 같은 번호를 쓴다.
    void Parse(); // 기존 프레임/범위 검증 본문을 모든 backing 입구가 그대로 공유한다.
    // blocks_: 블록.
    std::vector<ShapeBlock> blocks_;
    std::size_t headerEnd_{}; // 추가 헤더가 블록 테이블을 읽는 일을 막는 경계다.
};

// 원본 00401d92 ↔ CD 00465772: pane 원점 이동·양 끝 포함 클리핑·투명 유지.
// 반환: 0 성공, -1 잘못된 화면 크기, -2 빈 pane, -3 화면 밖, -4 역전된 프레임 영역.
int DrawShape(std::span<std::uint8_t> destination, int width, int height,
    const ShapeDatabase& database, std::size_t block, std::size_t frame,
    int x, int y, ShapeRect pane);
}
