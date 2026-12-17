// 실제 CPP 메타 좌석의 결과 float 비트와 포구 조회 순서를 관측한다.
#include "client/NativeMetaSail.h"
#include <bit>
#include <cstdint>
#include <iostream>
#include <string>

using namespace netstorm::client;
// 같은 기록의 DWORD만 원문 순서로 저장한다.
static void Put(std::span<std::uint8_t> data,std::size_t at,std::uint32_t value){for(std::size_t i=0;i<4;++i)data[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 크기·줌·좌석별 결과와 실제 프레임 및 포구 조회를 기록한다.
static void Observe(std::uint32_t scenario,std::uint32_t seat){
 ClientChallengeGlobals challenge;challenge.Prepare([]{});auto participant=challenge.Participant(2),battle=challenge.Battle(3);Put(participant,0xc4,scenario==1?static_cast<std::uint32_t>(-43):41);Put(participant,0xc8,25);Put(battle,0x10,std::bit_cast<std::uint32_t>(32.5F));Put(battle,0x14,std::bit_cast<std::uint32_t>(-40.25F));
 RawCameraViewState camera{};camera.cellFloatBits={std::bit_cast<std::uint32_t>(scenario==2?7.5F:16.0F),std::bit_cast<std::uint32_t>(scenario==2?8.25F:11.0F)};camera.baseCellFloatBits={std::bit_cast<std::uint32_t>(16.0F),std::bit_cast<std::uint32_t>(11.0F)};
 std::string trace;NativeMetaSeatHooks hooks;hooks.firstFrame=[&](auto type){trace+="F"+std::to_string(type)+";";if(scenario==3)Put(participant,0xc4,900);return 30;};hooks.muzzle=[&](auto type,auto frame){trace+="M"+std::to_string(type)+":"+std::to_string(frame)+";";return std::array<float,2>{-18.0F,23.0F};};
 const auto result=NativeMetaSeatPosition(challenge,participant,3,seat,camera,hooks);std::cout<<scenario<<'\t'<<seat<<'\t'<<trace<<'\t'<<std::bit_cast<std::uint32_t>(result[0])<<'\t'<<std::bit_cast<std::uint32_t>(result[1])<<'\t'<<unsigned(participant[0xc4])<<'\n';
}
// 네 크기·배율·재진입 구성에서 8개의 좌석을 순서대로 관측한다.
int main(){for(std::uint32_t scenario=0;scenario<4;++scenario)for(std::uint32_t seat=0;seat<8;++seat)Observe(scenario,seat);}
