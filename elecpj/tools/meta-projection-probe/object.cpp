// 실제 cpppj 메타 보정·객체 배율의 반환값과 원문 저장 바이트를 관측한다.
#include "client/NativeMetaProjection.h"
#include <bit>
#include <cstdio>
#include <iostream>
#include <stdexcept>
#include <vector>

// 보정 관문과 객체 원근·잘린 물리의 쓰기 순서를 선택해 출력한다.
static void Observe(const char* name,float height,float z,bool normalize,bool calibrated,bool shortRaw) {
    using namespace netstorm::client;
    RawCameraViewState renderer{};renderer.pixels={17,29};renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.0F),std::bit_cast<std::uint32_t>(11.0F)};
    ScreenRect rect{10,20,790,570};const std::int32_t width=1024,heightPixels=768;MetaProjectionView view{renderer,rect,width,heightPixels};MetaProjectionState state;
    state.camera.height=height;state.referenceScale=0.5F;state.referenceHeight=22;state.calibrated=calibrated?1:0;CalibrateMetaProjection(state,view,{});
    std::vector<std::uint8_t> raw(shortRaw?28:32,0xa5);MetaProjectedPoint point{};bool failed=false;
    try { point=ProjectMetaObject(raw,state,view,0x10,3,4,z,normalize); }catch (const std::out_of_range&) { failed=true; }
    std::cout<<name<<'\t'<<failed<<'\t'<<state.calibrated<<'\t'<<std::bit_cast<std::uint32_t>(state.referenceHeight)<<'\t'<<std::bit_cast<std::uint32_t>(state.referenceScale)<<'\t'<<std::bit_cast<std::uint32_t>(point.position[0])<<'\t'<<std::bit_cast<std::uint32_t>(point.position[1])<<'\t'<<point.clipped<<'\t'<<std::bit_cast<std::uint32_t>(point.scale)<<'\t';
    for (auto byte:raw) std::printf("%02x",static_cast<unsigned>(byte)); // 첫 저장 뒤 두 번째 저장 실패도 보존한다.
    std::cout<<'\n';
}

// 기준 보정, 원래 배율, 후행 클리핑, 정규화와 짧은 객체를 비교한다.
int main() { Observe("calibrate",0,0,false,false,false);Observe("normal",0,0,false,true,false);Observe("limit",0,1,false,true,false);Observe("clip",22,0,false,true,false);Observe("normalized",0,2,true,true,false);Observe("short",0,1,false,true,true); }
