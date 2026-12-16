// 실제 cpppj spring의 엄격한 시간 경계와 전체 필드를 관측한다.
#include "client/NativeSpring3d.h"
#include <cmath>
#include <cstdio>
#include <iostream>
#include <vector>

// 같은 초기 물리와 선택 목표에 시각만 달리 전달한다.
static void Observe(const char* name,double elapsed,std::uint32_t flags,bool fast,float x,float y,float z) {
    std::vector<std::uint8_t> fields(0x5c,0xa5);double now=0;std::uint32_t fastValue=fast?1:0;float cameraHeight=7;
    netstorm::client::NativeSpring3d spring(fields,{now,fastValue,cameraHeight});spring.Initialize();spring.Target(x,y,z,flags);now=elapsed;const bool advanced=spring.Advance();
    std::cout<<name<<'\t'<<advanced<<'\t';for(auto byte:fields)std::printf("%02x",static_cast<unsigned>(byte));std::cout<<'\n'; // 반환값과 패딩을 포함한 전체 물리다.
}
// 시간 경계·복수 반복·완료·높이 고정 및 빠른 이동을 관측한다.
int main(){constexpr double step=1.0/30.0;Observe("zero",0,12,false,3.25F,-4.5F,2);Observe("exact",step,12,false,3.25F,-4.5F,2);Observe("above",std::nextafter(step,1.0),12,false,3.25F,-4.5F,2);Observe("moving",0.5,12,false,3.25F,-4.5F,2);Observe("fast",2,12,true,3.25F,-4.5F,-6);Observe("near",0.2,12,false,0.1F,0.1F,0);Observe("lock",0.2,16,false,0,0,0);}
