// 실제 cpppj 26h 송신 관측의 진단·길이·부분 바이트를 기록한다.
#include "client/NativeMetaGeometry.h"
#include <cstdio>
#include <iostream>
#include <string>
#include <vector>

// 선택된 입력과 진단 복귀 시 패킷 변경을 원문 관측기에 전달한다.
static void Observe(const char* name,bool sending,bool mutate,bool noAssertion,bool shortPacket) {
    std::vector<std::uint8_t> packet(shortPacket?5:12,0);packet[0]=1;packet[1]=0x26;packet[2]=42;packet[3]=43;packet[4]=mutate||noAssertion?255:3;
    if(!shortPacket){packet[5]=mutate||noAssertion?255:0;packet[6]=mutate?255:4;}std::string trace;bool failed=false;
    std::function<void(std::string_view,std::uint32_t)> assertion;
    if(!noAssertion)assertion=[&](auto,std::uint32_t line) { trace+=std::to_string(line)+",";if(mutate&&line==0x5eb){packet[4]=3;packet[5]=0;}if(mutate&&line==0x5ec)packet[6]=4; };
    try { netstorm::client::ObserveNativeMetaGeometry(packet,sending,assertion); }catch(const std::exception&) { failed=true; }
    std::cout<<name<<'\t'<<failed<<'\t'<<(trace.empty()?"-":trace)<<'\t';for(auto byte:packet)std::printf("%02x",static_cast<unsigned>(byte));std::cout<<'\n'; // 입력과 실패 전 쓰기를 그대로 출력한다.
}
// 송수신 분기·정상·진단 복귀·장치 누락·물리 부족을 각각 관측한다.
int main() { Observe("normal",true,false,false,false);Observe("receive",false,false,false,false);Observe("mutate",true,true,false,false);Observe("missing",true,false,true,false);Observe("short",true,false,false,true); }
