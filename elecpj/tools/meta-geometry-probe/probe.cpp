// 실제 cpppj 26h 수신의 필드·오류·Renderer 호출을 독립 관측한다.
#include "client/NativeMetaGeometry.h"
#include <bit>
#include <iostream>
#include <stdexcept>
#include <vector>

// DWORD를 낮은 BYTE부터 쓰며 관측 입력의 비정렬 위치를 유지한다.
static void Put(std::vector<std::uint8_t>& bytes,std::size_t at,std::uint32_t value) { for (std::size_t i=0;i<4;++i) bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i)); }
// 길이·잘린 물리·Renderer 재진입에 따른 현재 저장 결과를 출력한다.
static void Observe(const char* name,int count,bool shortPacket,bool mutate) {
    using namespace netstorm::client;std::vector<std::uint8_t> packet(27);packet[4]=2;packet[6]=static_cast<std::uint8_t>(count);packet[7]=80;packet[8]=60;
    Put(packet,11,std::bit_cast<std::uint32_t>(1.25F));Put(packet,15,std::bit_cast<std::uint32_t>(-2.5F));Put(packet,19,std::bit_cast<std::uint32_t>(3.75F));Put(packet,23,std::bit_cast<std::uint32_t>(4.5F));
    if(shortPacket)packet.resize(17);netstorm::o::ChallengeGeometry geometry{};geometry.originX=11;geometry.originY=22;geometry.firstRadius=33;geometry.secondRadius=44;std::uint32_t mode=7,width=0,height=0;bool failed=false;
    try { ReceiveNativeMetaGeometry(packet,geometry,mode,[&](float w,float h) { width=std::bit_cast<std::uint32_t>(w);height=std::bit_cast<std::uint32_t>(h);if(mutate)packet[6]=12; }); }catch (const std::out_of_range&) { failed=true; }
    std::cout<<name<<'\t'<<failed<<'\t'<<width<<'\t'<<height<<'\t'<<mode<<'\t'<<std::bit_cast<std::uint32_t>(geometry.originX)<<'\t'<<std::bit_cast<std::uint32_t>(geometry.originY)<<'\t'<<std::bit_cast<std::uint32_t>(geometry.firstRadius)<<'\t'<<std::bit_cast<std::uint32_t>(geometry.secondRadius)<<'\t'<<static_cast<unsigned>(packet[6])<<'\n';
}
// 각각 다른 수신 경계에서 현재 물리와 선택된 필드만 관측한다.
int main() { Observe("empty",8,false,false);Observe("three",12,false,false);Observe("four",16,false,false);Observe("short",16,true,false);Observe("mutate",16,false,true); }
