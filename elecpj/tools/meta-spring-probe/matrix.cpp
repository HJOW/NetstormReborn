// 실제 cpppj spring에 재현 가능한 다양한 목표·시간을 주고 전체 필드를 관측한다.
#include "client/NativeSpring3d.h"
#include <cstdio>
#include <iostream>
#include <vector>

// 공통 입력 생성기는 게임 난수와 무관한 별도 DWORD 상태다.
static std::uint32_t Next(std::uint32_t& state) { state=state*1664525U+1013904223U;return state; }
// 목표 축·속도·시각을 다양화해 두 차례 원문 진행 결과를 각각 출력한다.
int main() {
    std::uint32_t seed=0x12345678U;
    for(int index=0;index<120;++index) { // 각 사례는 독립 초기 물리와 현재 전역을 갖는다.
        std::vector<std::uint8_t> fields(0x5c,0xa5);double now=0;const std::uint32_t fast=Next(seed)&1U;float camera=static_cast<float>(static_cast<int>(Next(seed)%81)-40)/4.0F;
        const float x=static_cast<float>(static_cast<int>(Next(seed)%801)-400)/8.0F,y=static_cast<float>(static_cast<int>(Next(seed)%801)-400)/8.0F,z=static_cast<float>(static_cast<int>(Next(seed)%321)-160)/8.0F;
        const std::uint32_t flags=(Next(seed)%4U)*4U;const double delta=static_cast<double>(Next(seed)%121U)/60.0;
        netstorm::client::NativeSpring3d spring(fields,{now,fast,camera});spring.Initialize();spring.Target(x,y,z,flags);
        for(int pass=0;pass<2;++pass) { // 동일 spring의 다음 호출에도 물리와 시각을 이어 쓴다.
            // 같은 spring을 두 번 진행시키며 시각을 더하고 전체 필드 바이트를 출력한다.
            now+=delta;const bool advanced=spring.Advance();std::cout<<index<<'\t'<<pass<<'\t'<<advanced<<'\t';for(auto byte:fields)std::printf("%02x",static_cast<unsigned>(byte));std::cout<<'\n';
        }
    }
}
