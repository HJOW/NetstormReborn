// 실제 cpppj 메타 구역 두 링의 정원·반경·중심을 독립 관측한다.
#include "client/NativeMetaScene.h"
#include <array>
#include <bit>
#include <cmath>
#include <cstdint>
#include <iostream>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 ClientChallengeGlobals 형식의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다.
namespace {
#include "layout_portion.inc"
}
// 현재 관측의 같은 장기 배치 전역이다.
netstorm::o::ChallengeGeometry geometry{};
// 현재 Client의 배치 전역을 빌린다.
netstorm::o::ChallengeGeometry& ClientChallengeGlobals::Geometry() { return geometry; }
// 현재 관측에서 사용하지 않는 카메라 최초값이다.
MetaProjectionCamera CreateMetaProjectionCamera() { return {}; }
// 원본 FTOL의 하위 DWORD를 반환한다.
std::int32_t CameraFtolLow(double x) { if(!std::isfinite(x)||x < -9223372036854775808.0||x >= 9223372036854775808.0)return 0;return std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(static_cast<std::int64_t>(x))); }
}
// 원본 조건·반경·화면과 signed 경계의 조합을 독립 관측한다.
int main() {
 using namespace netstorm::client;
 // 각 입력은 별도 장기 원본 값으로 초기화한다.
 for(int i=0;i<768;i++) {
  // 관측에 조합할 표식 크기·잔여 구역 수·원본 반경이다.
  const std::array<int,6> extents{-15,0,1,5,22,30};const std::array<int,4> remaining{-1,0,8,50};const std::array<float,4> radii{0.f,16.f,22.f,60.f};
  const int extent=extents[(i/4)%6],left=remaining[(i/24)%4];geometry.firstRadius=radii[(i/96)%4];geometry.secondRadius=radii[(i/384)%2+1];geometry.originX=55.25f;geometry.originY=-3.5f;
  RawCameraViewState renderer{};ScreenRect rect{0,0,640,480};int width=(i&4)?640:1024,height=(i&4)?480:768;MetaProjectionView view{renderer,rect,width,height};
  ClientChallengeGlobals challenge;std::uint32_t known=1,owner=1,metadata=0,flags=(i&2)?16:0,capacity=100,parent=1,own=5,normal=7,notice=1,color=2,zone=1,excluded=1,end=70,mode=(i&1)?1:0,glyph=161,black=0,white=7,green=2,pending=0;bool metamap=true,boss=false;netstorm::o::RawCheckingFlag checking(false);std::array<std::uint8_t,7344> zones{};
  NativeMetaDisplayGlobals display{challenge,known,owner,metadata,flags,capacity,parent,own,normal,notice,color,view};NativeMetaPollGlobals poll{display,zones,zone,excluded,end,checking,metamap,boss};RawCameraTargetState target{};target.limits={(i&8)?2147483600:-100,(i&16)?-2147483600:200};
  NativeMetaSceneGlobals g{poll,target,mode,glyph,black,white,green,pending};auto result=Layout(g,extent,left);
  std::cout<<"L"<<i<<"\t"<<result.count[0]<<","<<result.count[1]<<"\t"<<std::bit_cast<std::uint64_t>(result.radius[0])<<","<<std::bit_cast<std::uint64_t>(result.radius[1])<<"\t"<<std::bit_cast<std::uint32_t>(result.origin[0])<<","<<std::bit_cast<std::uint32_t>(result.origin[1])<<"\n";
 }
}
