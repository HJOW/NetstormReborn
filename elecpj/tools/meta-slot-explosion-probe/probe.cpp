// 실제 C++ 좌석 폭발의 포구 선택·단정도 좌표·효과 순서를 관측한다.
#include "client/NativeMetaParticipantMove.h"
#include "client/ClientChallengeGlobals.h"
#include <array>
#include <bit>
#include <iostream>
#include <stdexcept>
#include <string>
using namespace netstorm::client;
// 비정렬 DWORD를 낮은 바이트부터 쓴다.
void Put(std::span<std::uint8_t> b,unsigned at,unsigned v){for(unsigned i=0;i<4;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 독립 전투와 포구 장치에서 실제 단정도 결과를 관측한다.
void Run(const char* name,int slot,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto battle=cs.Battle(1);battle[0]=mode==1||mode==2?0:1;Put(battle,0x20,42);std::array<std::uint8_t,50> raw{};raw[10]=109;Put(raw,0xe,std::bit_cast<unsigned>(12.25f));Put(raw,0x12,std::bit_cast<unsigned>(-3.5f));RawCameraViewState camera;camera.baseCellFloatBits={std::bit_cast<unsigned>(16.0f),std::bit_cast<unsigned>(11.0f)};std::string trace,error;NativeMetaBattleSlotHooks h;
 h.assertion=[&](auto expression,auto,auto line){trace+="A:"+std::string(expression)+":"+std::to_string(line)+";";if(mode==2)battle[0]=1;};h.raw=[&](auto id)->std::span<const std::uint8_t>{trace+="raw:"+std::to_string(id)+";";return raw;};h.shape.firstFrame=[&](auto type){trace+="first:"+std::to_string(type)+";";return 100;};h.shape.muzzle=[&](auto type,auto frame){trace+="muzzle:"+std::to_string(type)+":"+std::to_string(frame)+";";return std::array<float,2>{7.0f,-9.0f};};h.ground=[&](auto x,auto y){trace+="ground:"+std::to_string(std::bit_cast<unsigned>(x))+":"+std::to_string(std::bit_cast<unsigned>(y))+";";if(mode==3)throw std::runtime_error("stop");};h.sound=[&](auto x,auto y){trace+="sound:"+std::to_string(std::bit_cast<unsigned>(x))+":"+std::to_string(std::bit_cast<unsigned>(y))+";";};try{ExplodeNativeMetaBattleSlot(cs,1,slot,camera,h);}catch(const std::out_of_range&){error="range";}catch(const std::runtime_error&){error="stop";}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\n';}
// 좌석 번호와 상태 모드별로 좌석 폭발을 실행해 포구 선택과 효과 순서를 관측한다.
int main(){for(int i=0;i<8;++i)Run(("slot"+std::to_string(i)).c_str(),i,0);Run("inactive",0,1);Run("reactivate",0,2);Run("bad",8,0);Run("ground-failure",0,3);}
