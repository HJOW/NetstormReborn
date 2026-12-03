#include "client/NativeMetaProjection.h"
#include <array>
#include <bit>
#include <cmath>
#include <cstdint>
#include <iostream>
#include <limits>
// 독립 계산 진단에서 원문의 FTOL 하위 DWORD만 제공한다.
namespace netstorm::client {
// 현재 실수의 원본 FTOL 결과 하위 DWORD를 돌려준다.
std::int32_t CameraFtolLow(double x) {
 if(!std::isfinite(x)||x < -9223372036854775808.0||x >= 9223372036854775808.0) return 0;
 return std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(static_cast<std::int64_t>(x)));
}
}
// 1024개 서로 다른 좌표·카메라·클립 입력의 실제 CPP 계산 결과다.
int main() {
 using namespace netstorm::client;
 // 각 입력에 별도 실제 Renderer·카메라·객체를 생성한다.
 for(int i=0;i<1024;i++) {
  RawCameraViewState renderer{};renderer.pixels={i%401-200,i%301-150};
  renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.0f),std::bit_cast<std::uint32_t>(11.0f)};
  ScreenRect viewport{int(i%31)-15,int(i%27)-13,640+int(i%51),480+int(i%43)};
  int width=1024+i%3*256,height=768+i%2*32;
  MetaProjectionView view{renderer,viewport,width,height}; MetaProjectionState state{};
  state.camera.height=float(i%41-20)*0.5f;state.referenceScale=float(i%13+1)*0.125f;
  std::uint32_t flags=(i%2)?0x10u:0; bool normalize=(i%3)==0;
  float x=float(i%71-35)*0.25f,y=float(i%67-33)*0.5f,z=float(i%61-30)*0.25f;
  std::array<std::uint8_t,50> raw;raw.fill(0xa5);
  auto result=ProjectMetaObject(raw,state,view,flags,x,y,z,normalize);
  std::uint32_t frac=std::uint32_t(raw[8])|(std::uint32_t(raw[9])<<8);
  std::uint32_t field=std::uint32_t(raw[26])|(std::uint32_t(raw[27])<<8)|(std::uint32_t(raw[28])<<16)|(std::uint32_t(raw[29])<<24);
  std::cout<<"P"<<i<<"\t"<<std::bit_cast<std::uint32_t>(result.position[0])<<","<<std::bit_cast<std::uint32_t>(result.position[1])<<","<<std::bit_cast<std::uint32_t>(result.scale)<<","<<result.clipped<<","<<frac<<","<<field<<","<<MetaProjectionDenominator(state.camera)<<"\n";
 }
}
