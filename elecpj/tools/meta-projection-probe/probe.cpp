// 실제 cpppj 카메라와 화면 상태의 원근 좌표·클리핑 float 비트를 출력한다.
#include "client/NativeMetaProjection.h"
#include <bit>
#include <cstdint>
#include <iostream>

// 선택한 입력에 대해 두 중심·분모·투영의 실제 저장 비트를 관측한다.
static void Observe(const char* name,float height,float x,float y,float z,bool overflow) {
    using namespace netstorm::client;
    RawCameraViewState renderer{};renderer.pixels={17,29};renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.0F),std::bit_cast<std::uint32_t>(11.0F)};
    ScreenRect rect=overflow?ScreenRect{2147483640,20,100,570}:ScreenRect{10,20,790,570};const std::int32_t width=1024,heightPixels=768;
    MetaProjectionView view{renderer,rect,width,heightPixels};auto camera=CreateMetaProjectionCamera();SetMetaProjectionHeight(camera,height);
    const auto viewport=MetaViewportCenter(view),screen=MetaScreenCenter(view);const auto point=ProjectMetaCoordinates(camera,view,x,y,z);
    std::cout<<name<<'\t'<<MetaProjectionDenominator(camera)<<'\t'<<std::bit_cast<std::uint32_t>(viewport[0])<<'\t'<<std::bit_cast<std::uint32_t>(viewport[1])<<'\t'<<std::bit_cast<std::uint32_t>(screen[0])<<'\t'<<std::bit_cast<std::uint32_t>(screen[1])<<'\t'<<std::bit_cast<std::uint32_t>(point.position[0])<<'\t'<<std::bit_cast<std::uint32_t>(point.position[1])<<'\t'<<point.clipped<<'\t'<<std::bit_cast<std::uint32_t>(point.scale)<<'\n';
}

// 원근·경계·클리핑·음수·signed 경계 합을 독립 제품 본문으로 실행한다.
int main() {
    Observe("flat",0,0,0,4,false);Observe("high",60,23,41,58,false);Observe("near",20,21,27,20,false);
    Observe("low",-3,-10,7,-2,false);Observe("clip",22,31,17,0,false);Observe("overflow",0,3,4,5,true);
}
