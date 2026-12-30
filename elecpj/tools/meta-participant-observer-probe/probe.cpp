// 실제 20h 송신 관측의 오류·진단·패킷 전체를 기록한다.
#include "client/NativeMetaParticipantCreate.h"
#include <iomanip>
#include <iostream>
#include <vector>
// 선택한 입력마다 현재 패킷과 진단 복귀 뒤 쓰기를 관측한다.
void Run(const char* name,bool sending,unsigned length,std::size_t size,bool mutate){std::vector<std::uint8_t> packet(size,0x77);if(size>0x12)packet[0x12]=static_cast<std::uint8_t>(length);std::string error,trace;try{netstorm::client::ObserveNativeMetaParticipantAdd(packet,sending,[&](auto expression,auto line){trace=std::string(expression)+"|"+std::to_string(line);if(mutate)packet[0x12]=7;});}catch(const std::out_of_range&){error="range";}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<(trace.empty()?"-":trace)<<'\t';for(auto byte:packet)std::cout<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);std::cout<<std::dec<<'\n';}
// 송신 여부, 길이, 패킷 크기를 바꿔 참가자 추가 송신 관측의 진단과 패킷을 기록한다.
int main(){Run("send",true,6,25,false);Run("receive",false,255,25,false);Run("change",true,255,25,true);Run("short",true,0,18,false);}
