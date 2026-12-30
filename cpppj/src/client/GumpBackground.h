// 원본 돌 버튼 배경의 화면 기준 질감 반복·2픽셀 명암 테두리 출력 계획이다.
#pragma once
#include "client/Screen.h"
#include "client/VFXDraw.h"
#include <vector>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 GumpTexturePass 형식이 있다.
namespace netstorm::client {
// 창 배경의 표시 비트를 모은 네임스페이스다. 이 파일에는 kTexture, kSolid, kChecker 등 값이 있다.
namespace GumpBackgroundFlags {
inline constexpr std::uint32_t kTexture=0x02000000; // 질감 경로 선택. PlanGumpBackground는 이 경로만 계획한다.
inline constexpr std::uint32_t kSolid=0x04000000; // 단색 fill 경로다. texture보다 우선하며 낮은 BYTE가 색 번호다.
inline constexpr std::uint32_t kChecker=0x08000000; // 체크 fill 경로다. solid/texture보다 우선한다.
inline constexpr std::uint32_t kLeft=0x01000000; // 왼쪽 2픽셀 테두리를 그린다.
inline constexpr std::uint32_t kTop=0x00800000; // 위쪽 2픽셀 테두리를 그린다.
inline constexpr std::uint32_t kRight=0x00400000; // 오른쪽 2픽셀 테두리를 그린다.
inline constexpr std::uint32_t kBottom=0x00200000; // 아래쪽 2픽셀 테두리를 그린다.
inline constexpr std::uint32_t kDark=0x00100000; // 어두운 RGB 변환표를 선택한다.
inline constexpr std::uint32_t kBright=0x00080000; // 밝은 RGB 변환표를 선택한다. 두 명암 비트가 함께 있으면 우선한다.
inline constexpr std::uint32_t kPressed=0x00040000; // 눌렸을 때 테두리 방향을 바꾼다. 바탕 전체를 어둡게 하지 않는다.
inline constexpr std::uint32_t kButton=0x03e00000; // 부모 버튼 생성자가 배경 자식에 전달하는 기본 플래그다.
}
// 하나의 실제 질감 함수 호출: 요청 영역/플래그, 일시 클립과 화면 기준 SHP 기준점 목록이다.
struct GumpTexturePass {
    // rect: 출력·적중·배치 검사에 사용할 사각형.
    // clip: 출력을 제한하는 클리핑 영역 또는 상태.
    ScreenRect rect,clip;
    // flags: 동작을 선택하는 플래그 비트.
    std::uint32_t flags{};
    unsigned shade{}; // 0 원래 색, 1 밝은 표, 2 어두운 표.
    bool validTile{}; // SHP signed short 폭/높이가 각각 2 이상일 때만 clip/map/draw 호출을 한다.
    // origins: 반복 타일을 출력할 시작 좌표 목록.
    std::vector<ScreenPoint> origins;
};
// 전체 질감 반복 함수 한 번의 계획이다. 각 호출 시 현재 자산/클립을 따로 조회하는 raw 분배기에 사용한다.
// 정상 순서 rect/clip만 받으며 타일 크기 1 이하는 출력 없는 조기 반환이다.
GumpTexturePass PlanGumpTexture(ScreenRect rect,ScreenRect clip,std::int16_t width,std::int16_t height,std::uint32_t flags);
// 00465880→00465690/CD 00494a20→00494720 질감 경로다. SHP 메타 폭/높이에서 1을 뺀 주기를 사용한다.
// rect/clip은 순서가 정상인 사각형으로 전달한다. 음수 원점·빈 영역은 허용하고 원본 나눗셈은 0 방향으로 자른다.
std::vector<GumpTexturePass> PlanGumpBackground(ScreenRect rect,ScreenRect clip,std::int16_t width,std::int16_t height,std::uint32_t flags);
// pass 순서로 원본 색/명암 색을 합성한다. frameOffset은 SHP rect의 기준점 상대 left/top이며 opacity는 유지한다.
void DrawGumpBackground(IndexedImage& canvas,const IndexedImage& texture,ScreenPoint frameOffset,
    std::span<const GumpTexturePass> passes,const GumpShadeMaps& maps);
}
