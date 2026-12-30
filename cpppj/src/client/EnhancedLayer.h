// 18차 향상된 에셋을 8비트 논리 화면과 나란히 두 배 크기로 그리는 표시 전용 층이다. 입력·판정·저장·논리 캡처는 이 층을 읽지 않는다.
// 논리 픽셀마다 두 배 층의 2×2칸과 "그 칸을 그렸을 때의 논리 색"을 함께 기억한다. 표시할 때 논리 화면의 색이 기억한 색과 다르면 이 층을 모르는
// 경로가 덮어쓴 것이므로 그 칸은 논리 색을 2×2로 키워 쓴다. 그래서 연결하지 않은 그리기도 위치가 어긋나지 않는다. dotnetpj의 EnhancedLayer와 같은 규칙이다.
// 사용: Screen이 소유하며 Use(묶음)으로 켜고 Use(nullptr)로 끈다. 그리기 함수는 EnhancedLayer::ActiveFor(표면)으로 얻어 원본 그리기 직전에 알린다.
// (2026-12-30 CP1594: CP-ENH-2에서 추가했다)
#pragma once
#include "client/EnhancedAssets.h"
#include "client/Renderer.h" // 색 변환표 형식을 함께 쓴다.
#include <cstdint>
#include <memory>
#include <span>
#include <utility>
#include <vector>

namespace netstorm::client { // 게임 상태를 바꾸지 않는 표시 계산이다.
class MenuTitleLayer; // 메뉴 타이틀의 기존 RGB 계층이다. 두 배 그림이 없는 칸에 쓴다.

// 배율·뒤집기 그림의 두 배 표본 위치다.
struct EnhancedMap {
    const EnhancedShape* shape{}; // 두 배 그림이며 없으면 nullptr이다.
    int left{},top{}; // 표시 사각형의 왼쪽 위다.
    std::vector<int> columns,rows; // 두 배 출력 열·행마다의 표본 번호다.
    const ColorMap* colors{};bool translated{}; // 색 변환표와, 화면 색을 변환하는지다.
};

// 8비트 화면과 나란히 두 배 크기 그림을 그려 합성하는 표시 전용 층이다.
class EnhancedLayer {
public:
    void Use(std::shared_ptr<EnhancedAssets> assets); // 묶음을 켜거나(nullptr이면) 끈다. 이전 그림은 버리고 다음 그리기부터 채운다.
    EnhancedAssets* Assets() const; // 현재 묶음이다. 꺼져 있으면 nullptr이다.
    bool Enabled() const; // 층이 켜져 있는지다.
    // 화면을 잠글 때 논리 메모리를 빌리고 이 스레드의 활성 층으로 만든다. 돌려준 이전 층을 잠금을 풀 때 Exit에 넘긴다.
    EnhancedLayer* Enter(std::span<std::uint8_t> pixels,int pitch,int height);
    static void Exit(EnhancedLayer* previous); // 바깥 활성 층으로 돌아간다.
    static EnhancedLayer* ActiveFor(std::span<const std::uint8_t> destination); // 그리기 대상이 잠긴 실제 화면일 때만 켜진 층을 돌려준다. 독립 버퍼면 nullptr이다.
    void Cover(ScreenRect rect); // 불투명하게 한 번에 덮는 영역을 논리 색 그대로 쓰게 한다.
    void Forget(ScreenRect rect); // 곧 배경부터 다시 그릴 영역의 이전 그림을 버린다.
    // 확대하지 않는 그림 한 장을 그린다. 논리 화면에 같은 그림을 그리기 직전에 부른다. visible은 화면 안으로 자른 출력 영역이고 shadow면 화면 색을 변환한다.
    void DrawImage(std::span<const std::uint8_t> destination,const IndexedImage& image,int left,int top,ScreenRect visible,const ColorMap* colors,bool shadow);
    // 배율·뒤집기 그림의 표본 위치를 만든다. width·height는 양 끝을 포함한 표시 크기다.
    EnhancedMap Map(const IndexedImage& image,int left,int top,int width,int height,bool mirrorX,bool mirrorY,const ColorMap* colors,bool translated);
    // 배율·뒤집기 그림의 한 논리 픽셀을 그린다. opaque는 논리 화면에 실제로 썼는지, old·ink는 쓰기 전과 뒤의 논리 색이다.
    void DrawMapped(const EnhancedMap& map,int x,int y,bool opaque,std::uint8_t old,std::uint8_t ink);
    // 논리 화면에 방금 그린 그림을 RGB 두 배 그림으로 바꿔 표시한다. width·height는 논리 화면에서의 크기, visible은 실제로 그린 영역이다.
    void DrawPicture(std::span<const std::uint8_t> destination,EnhancedPicture& picture,int left,int top,int width,int height,ScreenRect visible);
    // 논리 화면에 방금 복사한 색 번호 원본의 두 배 그림을 그린다. cells는 처음 원본 칸마다의 2×2 번호, origin은 현재 원본 칸이 처음에 있던 위치, first는 영역 왼쪽 위의 원본 위치다.
    void DrawCells(std::span<const std::uint8_t> destination,std::span<const std::uint32_t> cells,std::span<const std::int32_t> origin,std::int64_t first,int sourcePitch,ScreenRect target);
    void Scroll(int width,int height,int x,int y,int regionWidth,int regionHeight,int dx,int dy); // 논리 화면의 행 이동과 같은 이동을 한다.
    // 논리 화면과 두 배 층을 합쳐 (폭×2)×(높이×2)의 BGRA 화면을 만든다. palette는 현재 256색(BGRX), title은 두 배 그림이 없는 타이틀 칸에 쓸 RGB 계층이다.
    void Compose(std::span<const std::uint8_t> pixels,int pitch,int width,int height,std::span<const std::uint32_t,256> palette,const MenuTitleLayer* title,std::vector<std::uint32_t>& output) const;
    // 합성을 마친 두 배 화면에 표시용 커서를 덮는다. 두 배 커서가 없으면 원본 커서를 키워 쓴다. left·top은 논리 좌표다.
    void DrawCursor(const IndexedImage& image,int left,int top,std::span<const std::uint32_t,256> palette,int width,int height,std::vector<std::uint32_t>& output) const;
private:
    void Mark(ScreenRect rect,std::uint16_t state); // 화면 안의 영역 상태를 한 값으로 바꾼다.
    // 논리 픽셀 하나의 2×2칸을 갱신한다. input은 왼쪽 위 칸의 두 배 그림 위치, stepX·stepY는 옆·아래 칸까지의 간격, keyed면 변환 출력의 255를 투명으로 본다.
    void Block(const EnhancedShape& shape,std::ptrdiff_t input,std::ptrdiff_t stepX,std::ptrdiff_t stepY,std::size_t at,int y,int x,bool opaque,std::uint8_t old,std::uint8_t ink,const ColorMap* colors,bool shadow,bool keyed);
    void Paint(const EnhancedShape& shape,std::ptrdiff_t input,std::size_t target,std::uint8_t ink,const ColorMap* colors,bool shadow,bool keyed); // 두 배 층의 한 칸을 그린다.
    std::shared_ptr<EnhancedAssets> assets_; // 켜진 묶음이다.
    std::span<std::uint8_t> pixels_;int pitch_{},height_{}; // 빌린 논리 화면과 행 간격·행 수다.
    std::vector<std::uint32_t> colors_; // 두 배 층이다. 최상위 바이트가 0이면 색 번호, 아니면 확정 색(BGR)이다.
    std::vector<std::uint16_t> known_; // 칸을 마지막으로 그렸을 때의 논리 색이거나 특별 상태다.
    std::vector<std::uint32_t> bound_; // 마지막으로 그린 팔레트 종속 그림의 팔레트다.
};

// 두 배 화면을 그보다 작은 출력 크기(1920×1080 등)로 넓이 평균해 줄인다. 같은 크기로 계속 줄일 때 한 인스턴스를 재사용한다.
class EnhancedResample {
public:
    std::span<const std::uint32_t> Reduce(std::span<const std::uint32_t> source,int sourceWidth,int sourceHeight,int width,int height); // 결과는 다음 호출까지 유효하다.
private:
    using Weights=std::vector<std::pair<int,std::vector<std::uint32_t>>>; // 출력 칸마다의 첫 입력 칸과 칸별 가중치(합 256)다.
    static Weights Axis(int source,int target); // 한 축의 넓이 가중치를 만든다.
    int sourceWidth_{},sourceHeight_{},width_{},height_{};Weights columns_,rows_;std::vector<std::uint32_t> output_; // 현재 크기의 표와 결과다.
};
}
