// 실제 CPP 전투섬 표시의 조기 반환과 투영 결과를 독립 입력으로 관측한다.
#include "client/NativeMetaDisplay.h"
#include <array>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>

using namespace netstorm::client;
// 선택한 DWORD만 낮은 바이트부터 보관한다.
static void Put(std::span<std::uint8_t> data,std::size_t at,std::uint32_t value) { for (std::size_t i=0;i<4;++i) data[at+i]=static_cast<std::uint8_t>(value>>(i*8)); }
// 실제 기록의 모든 바이트를 순서대로 보존한다.
static std::string Hex(std::span<const std::uint8_t> data) { std::ostringstream out;for (auto byte:data) out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(byte);return out.str(); }
// 현재 좌표와 가상 하위 호출 및 두 물리 전체를 한 행으로 출력한다.
static void Observe(const char* name,bool active,bool suppressed,bool placed,float height,bool mutate=false) {
 ClientChallengeGlobals challenge;challenge.Prepare([]{});challenge.Projection().camera.height=height;auto record=challenge.Battle(2);record[0]=active?1:0;Put(record,0x20,7);Put(record,0x10,std::bit_cast<std::uint32_t>(32.5F));Put(record,0x14,std::bit_cast<std::uint32_t>(40.25F));
 std::array<std::uint8_t,50> raw{};raw[11]=placed?0:4;raw[0x28]=suppressed?8:0;raw[8]=71;raw[9]=72;raw[0x1a]=73;raw[0x23]=74;
 RawCameraViewState renderer{};renderer.pixels={17,29};renderer.cellFloatBits={std::bit_cast<std::uint32_t>(16.0F),std::bit_cast<std::uint32_t>(11.0F)};ScreenRect rect{10,20,790,570};std::int32_t width=1024,screenHeight=768;MetaProjectionView view{renderer,rect,width,screenHeight};
 std::uint32_t known=1,owner=1,mode=0,flags=0,capacity=100,parent=1,ownColor=1,normalColor=2,noticeColor=3,textColor=4;NativeMetaDisplayGlobals globals{challenge,known,owner,mode,flags,capacity,parent,ownColor,normalColor,noticeColor,textColor,view};
 std::string trace;NativeMetaDisplayHooks hooks;hooks.raw=[&](auto sid)->std::span<std::uint8_t>{trace+="R"+std::to_string(sid)+";";return raw;};hooks.unpop=[&](auto sid,auto value){trace+="U"+std::to_string(sid)+":"+std::to_string(value)+";";};hooks.setKind=[&](auto sid,auto kind){trace+="K"+std::to_string(sid)+":"+std::to_string(kind)+";";if(mutate){Put(record,0x10,std::bit_cast<std::uint32_t>(-12.75F));raw[0x28]|=8;}};hooks.move=[&](auto sid,float x,float y,auto flags){trace+="M"+std::to_string(sid)+":"+std::to_string(std::bit_cast<std::uint32_t>(x))+":"+std::to_string(std::bit_cast<std::uint32_t>(y))+":"+std::to_string(flags)+";";};
 UpdateMetaBattle(2,globals,hooks);std::cout<<name<<'\t'<<(trace.empty()?"-":trace)<<'\t'<<Hex(record)<<'\t'<<Hex(raw)<<'\n';
}
// 비활성·억제·배치 여부 및 클리핑을 각각 독립 장면에서 실행한다.
int main() { Observe("inactive",false,false,true,0);Observe("suppressed",true,true,true,0);Observe("placed",true,false,true,0);Observe("void",true,false,false,0);Observe("clipped",true,false,true,22);Observe("mutate",true,false,true,0,true); }
