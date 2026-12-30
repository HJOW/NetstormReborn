// 메뉴 타이틀의 RGB와 기존 8비트 UI를 분리해 보존하는 표시 전용 계층이다.
#pragma once
#include "client/Screen.h"
#include <memory>
#include <span>
#include <vector>

namespace netstorm::client { // 게임 논리/팔레트에는 고해상도 색을 기록하지 않는다.
class EnhancedPicture; // 「향상된 에셋 사용」의 RGB 그림이다(client/EnhancedAssets.h).
struct MenuTitleImage { // 배포용 비압축 24비트 BMP에서 읽은 불투명 BGRA다.
    int width{},height{}; // 원본 그림 치수다.
    std::vector<std::uint32_t> colors; // 위에서 아래로 배치한 BGRA 색이다.
    mutable std::shared_ptr<EnhancedPicture> doubled; // 두 배 표시층에 그릴 같은 그림이다. 층이 켜져 있을 때 처음 그리면서 만든다. (2026-12-30 CP1594)
};
MenuTitleImage DecodeMenuTitle(std::span<const std::uint8_t> bytes); // 손상/과대 BMP를 거부하며 파일 I/O는 호출자가 담당한다.
class MenuTitleLayer { // 실제 Screen과 같은 수명으로 부분 갱신 결과를 소유한다.
public:
    void Bind(std::span<std::uint8_t> pixels,int pitch,int height); // 현재 논리 표면을 빌리고 크기 변경 시 이전 색을 버린다.
    std::span<std::uint8_t> Mask(std::span<std::uint8_t> pixels); // 같은 실제 표면의 유효 색 마스크만 돌려준다.
    bool Matches(std::span<std::uint8_t> pixels) const; // 최초 프레임에도 실제 표면 소유자를 구별한다.
    void Paint(const MenuTitleImage& image,ScreenPoint position,int height,ScreenRect clip); // 높이/비율/중앙 배치는 기존 GIF와 같은 픽셀 중심 표본을 쓴다.
    void Clear(ScreenRect clip); // 다시 그릴 영역의 이전 타이틀만 지운다.
    bool Visible() const; // 최종 색 합성이 필요한지 조회한다.
    const std::uint32_t* Color(int y,int x) const; // 타이틀이 보이는 논리 칸이면 그 색을, 가려졌으면 nullptr을 돌려준다. 두 배 출력이 쓴다. (2026-12-30 CP1594)
    void Composite(std::span<std::uint32_t> colors,int width,int height) const; // 불투명 UI에 가려지지 않은 타이틀 픽셀만 BGRA에 합친다.
private:
    std::uint8_t* pixels_{};int pitch_{},height_{}; // 현재 빌린 8비트 표면과 행 간격이다.
    std::vector<std::uint8_t> mask_; // 뒤에서 그린 UI가 쓴 위치는0, 타이틀이 보이는 곳은255다.
    std::vector<std::uint32_t> colors_; // 마스크와 같은 pitch의 RGB 원본 색이다.
};
class MenuTitleScope { // 한 UI 스레드의 실제 Draw 동안만 계층을 공개하고 예외에도 복구한다.
public:
    explicit MenuTitleScope(MenuTitleLayer& layer); // 중첩된 독립 표면에서는 실제 포인터를 확인한다.
    ~MenuTitleScope(); // 이전 Draw 계층으로 복구한다.
    MenuTitleScope(const MenuTitleScope&)=delete;MenuTitleScope& operator=(const MenuTitleScope&)=delete; // 대여 수명 복사를 금지한다.
private:
    MenuTitleLayer* previous_{}; // 바깥 Draw의 대여다.
};
MenuTitleLayer* ActiveMenuTitle(); // 실제 Draw 범위 밖에서는 nullptr이다.
std::span<std::uint8_t> MenuTitleMask(std::span<std::uint8_t> pixels); // 다른 사본/임시 표면에는 마스크를 적용하지 않는다.
}
