// CPP 장기 송신 장치의 최초 등록/같은2048BYTE/실제 writer를 창 없이 관측한다.
#include "client/RawSurfaceWorld.h"
#include "o/RawSquidTransmission.h"
#include "o/RawSquidCompressedReceive.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력/관측만 정의하고 실제 송신 본문은 제품 라이브러리를 사용한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 공개 제품 타입의 별칭이다.
// 전체 BYTE를 빈 값 구분과 함께 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes){if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 같은 클래스가 요구하는 실제 크기의 빈 TYPE 입력으로 독립 저장소를 만든다.
std::shared_ptr<c::RawSurfaceStorage> Storage(){std::vector<o::RiftTypeRecord> types(188);/* 모든 독립 TYPE에 같은 HP 입력을 준다. */ for(auto& type:types)type.maxHitPoints=100;std::vector<o::RiftTypeFrames> frames;/* 같은188칸의 실제 빈 프레임 표를 구성한다. */ for(unsigned number=0;number<188;++number)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(188);auto result=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes);result->links.bridgeType=0;return result;}
}
// 등록만으로 선택 효과가 없고 첫 writer에서 같은 mutable 버퍼가 선택되는지 관측한다.
int main(){try{
    for(const auto name:{"native","noBroadcast","noConnected","noSend","writerFirst","processesFirst","factoryFirst","replace","copyInput","borrowed"}){const std::string mode=name;const auto storage=Storage();std::string events,error;c::RawSurfaceTransmissionDevices devices{[&](auto){events+="B";},[&](auto){events+="C";return true;},[&](auto,auto){events+="S";}};
        if(mode=="noBroadcast")devices.broadcast={};if(mode=="noConnected")devices.connected={};if(mode=="noSend")devices.send={};
        try{if(mode=="writerFirst")static_cast<void>(storage->Transmission());if(mode=="processesFirst")static_cast<void>(storage->Processes());if(mode=="factoryFirst")static_cast<void>(storage->Factory());if(mode=="borrowed"){const auto use=storage->Acquire();storage->BindTransmissionDevices(devices);}else storage->BindTransmissionDevices(devices);if(mode=="replace")storage->BindTransmissionDevices(devices);if(mode=="copyInput")devices.broadcast={};}catch(const std::exception& e){error=e.what();}
        std::cout<<"bind\t"<<mode<<'\t'<<storage->UsesNativeTransmissionDevices()<<'\t'<<(events.empty()?"-":events)<<'\t'<<(error.empty()?"-":error)<<'\n'; // 공개 최초 계약의 상태와 첫 예외를 보존한다.
    }
    for(const auto name:{"plainBroadcast","compressedBroadcast","plainTarget","compressedTarget","notConnected","throwBroadcast","throwSend"}){const std::string mode=name;const auto storage=Storage();auto& state=storage->GameAux()->SquidTransmission();std::string events,error;std::vector<std::uint8_t> packet;std::fill(state.buffer.begin(),state.buffer.end(),std::uint8_t{0xa5});state.compress=mode.find("compressed")!=std::string::npos?1:0;const auto sid=storage->pool.Allocate(0);auto raw=storage->pool.AllocatedBytes(sid);std::fill(raw.begin(),raw.end(),std::uint8_t{0});raw[0]=0xa0;raw[1]=0x1e;raw[2]=0x50; // 실제 지원하는 기본 자산 VT00501ea0의 입력이다.
        storage->BindTransmissionDevices({[&](auto bytes){events+="B:"+std::to_string(bytes.size())+":"+std::to_string(bytes.data()==state.buffer.data())+";";if(mode=="throwBroadcast")throw std::runtime_error("broadcast stop");if(bytes[1]==0x7a)o::ObserveCompressedSquid(bytes,1,{});packet.assign(bytes.begin(),bytes.end());},[&](auto target){events+="C:"+std::to_string(target)+";";return mode!="notConnected";},[&](auto target,auto bytes){events+="S:"+std::to_string(target)+":"+std::to_string(bytes.size())+":"+std::to_string(bytes.data()==state.buffer.data())+";";if(mode=="throwSend")throw std::runtime_error("send stop");if(bytes[1]==0x7a)o::ObserveCompressedSquid(bytes,1,{});packet.assign(bytes.begin(),bytes.end());}}); // 실제 외부 송신 장치는 방향1 압축 관찰기 뒤의 전체 BYTE만 기록한다.
        try{const auto target=mode.find("Broadcast")!=std::string::npos?-1:3;storage->Transmission().Transmit(sid,target,-3,1,1);}catch(const std::exception& e){error=e.what();}
        std::cout<<"send\t"<<mode<<'\t'<<(events.empty()?"-":events)<<'\t'<<(error.empty()?"-":error)<<'\t'<<Hex(packet)<<'\t'<<Hex(state.buffer)<<'\n'; // writer 실패 전후의 같은 전체 버퍼를 모두 보존한다.
    }
    for(const auto native:{false,true})for(const auto length:{-1,0,1,2048,2049}){const auto storage=Storage();std::string events,error;if(native)storage->BindTransmissionDevices({[&](auto bytes){events="B:"+std::to_string(bytes.size());},[](auto){return true;},[](auto,auto){}});try{storage->BroadcastProcessForm(length);}catch(const std::out_of_range&){error="range";}catch(const std::exception& e){error=e.what();}std::cout<<"processBroadcast\t"<<native<<'\t'<<length<<'\t'<<(events.empty()?"-":events)<<'\t'<<(error.empty()?"-":error)<<'\n';} // 크기 검사→장치 검사→양수 선택 순서를 관측한다.
    return 0;
}catch(const std::exception& e){std::cerr<<e.what()<<'\n';return 1;}}
