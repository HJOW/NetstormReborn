// 원본 VFX 변환 커널의 회전 없는 16.16 확대·축소를 현재 8비트 표면에 복원한다.
#pragma once
#include "client/Renderer.h"
#include "client/Screen.h"
#include "client/VFXDraw.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 DrawScaledVfxImage, DrawTranslatedVfxImage 함수가 있다.
namespace netstorm::client {
// 004028cb/CD 004662ab의 angle=0, scratch 새로 작성 분기다. position은 프레임 기준점이다.
// 배율은 signed 16.16이며 음수는 축 반전이다. clip은 half-open 화면 좌표다.
// 일반 변환은 프레임/변환 끝점 signed WORD, 각 축 간격 32767 이하만 지원한다.
// 원본 고정소수점 감김으로 버퍼 밖을 읽는 극단 입력은 범위 오류로 거부한다.
void DrawScaledVfxImage(std::span<std::uint8_t> pixels,int pitch,int height,
    const IndexedImage& image,const ShapeFrame& frame,ScreenPoint position,
    std::int32_t scaleX,std::int32_t scaleY,ScreenRect clip,const ColorMap* colors=nullptr);
// 0040351d의 angle=0: 소스는255 투명 마스크로만 쓰고 현재 대상 색을 표로 변환한다.
// 일반 출력과 달리 단위 배율도 변환 꼭짓점/한 행 생략을 거치며 변환 결과255도 그대로 저장한다.
void DrawTranslatedVfxImage(std::span<std::uint8_t> pixels,int pitch,int height,
    const IndexedImage& image,const ShapeFrame& frame,ScreenPoint position,
    std::int32_t scaleX,std::int32_t scaleY,ScreenRect clip,const ColorMap& colors);
}
