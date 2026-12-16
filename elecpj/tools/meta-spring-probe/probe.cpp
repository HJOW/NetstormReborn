// 실제 cpppj spring 초기화와 목표 설정의 92바이트를 독립 관측한다.
#include "client/NativeSpring3d.h"
#include <cstdio>
#include <iostream>
#include <vector>

// 원문 호출 전후의 같은 필드 전체와 패딩을 그대로 출력한다.
static void Observe(const char* name,std::uint32_t flags,bool fast,bool target) {
    std::vector<std::uint8_t> fields(0x5c,0xa5);double now=12.25;std::uint32_t fastValue=fast?1:0;float cameraHeight=7;
    netstorm::client::NativeSpring3d spring(fields,{now,fastValue,cameraHeight});spring.Initialize();
    if(target){now=42.5;spring.Target(3.25F,-4.5F,-6.75F,flags);}std::cout<<name<<'\t';
    for(auto byte:fields)std::printf("%02x",static_cast<unsigned>(byte));std::cout<<'\n'; // 선택하지 않은 필드와 패딩도 같이 보존한다.
}
// 초기화·선택 축·빠른 높이와 비선택 플래그를 각각 관측한다.
int main(){Observe("init",0,false,false);Observe("none",0,false,true);Observe("xy",4,false,true);Observe("height",8,false,true);Observe("fast",12,true,true);Observe("lock",16,false,true);}
