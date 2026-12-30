// 실제 CPP 좌석 진입·자유 항해의 패킷·현재 참가자·효과 순서를 관측한다.
#include "client/NativeMetaSail.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <stdexcept>
#include <vector>
using namespace netstorm::client;
// 지정 DWORD를 낮은 바이트부터 기록한다.
void Put(std::span<std::uint8_t> b,unsigned at,unsigned v){for(unsigned i=0;i<4;++i)b[at+i]=static_cast<std::uint8_t>(v>>(8*i));}
// 전체 실제 물리를 바이트 순서로 표기한다.
std::string Hex(std::span<const std::uint8_t> b){std::ostringstream out;for(auto v:b)out<<std::hex<<std::setfill('0')<<std::setw(2)<<unsigned(v);return out.str();}
// 좌석/자유, 송신 실패와 송신 뒤 현재 subscriber 교체를 관측한다.
void Run(const char* name,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});auto a=cs.Participant(1),b=cs.Participant(2);Put(a,4,123);Put(b,4,456);std::uint32_t subscriber=mode==4?999:123;std::string trace,error,wire="-";NativeMetaSailHooks h;
 h.subscriber=[&]{trace+="subscriber;";return subscriber;};h.seat=[&](auto,auto battle,auto seat){trace+="seat:"+std::to_string(battle)+":"+std::to_string(seat)+";";return std::array<float,2>{1.25f,-2.5f};};h.send=[&](auto p){trace+="send;";wire=Hex(p);if(mode==2)throw std::runtime_error("stop");if(mode==3)subscriber=456;};h.animate=[&](auto p){trace+="animate:"+std::to_string(p[0])+";";};try{if(mode==0||mode==2||mode==4)JoinNativeMetaBattle(cs,0x205,h);else SailNativeMetaParticipant(cs,{0x40400000,0x40800000},h);}catch(const std::runtime_error&){error="stop";}catch(const std::logic_error&){error="missing";}std::cout<<name<<'\t'<<(error.empty()?"-":error)<<'\t'<<trace<<'\t'<<wire<<'\t'<<Hex(a)<<'\t'<<Hex(b)<<'\n';}
// 입력 경고 단락·좌표·억제 명령의 선택 순서를 관측한다.
void RunInput(const char* name,unsigned code,int y,int mode){std::string trace;NativeMetaSailInputHooks h;h.passedDiags=[&]{trace+="passed;";return mode==1?1:0;};h.noShowWarn=[&]{trace+="noshow;";return mode==2?1:0;};h.serverSelection=[&]{trace+="server;";return mode==3?-1:0;};h.freeSlots=[&](auto id){trace+="free:"+std::to_string(id)+";";return mode==4?7U:8U;};h.tell=[&](auto text){trace+="tell:"+std::string(text)+";";};h.join=[&](auto value){trace+="join:"+std::to_string(value)+";";};h.sail=[&](auto point){trace+="sail:"+std::to_string(point[0])+":"+std::to_string(point[1])+";";};h.suppress=[&]{trace+="suppress;";};const auto result=DispatchNativeMetaSailInput({code,0,y},h);std::cout<<name<<'\t'<<result<<'\t'<<trace<<'\n';}
// 코드, 세로 좌표, 모드를 바꿔 좌석 항해 입력 처리의 경고와 억제 명령 선택을 관측한다.
int main(){Run("join",0);Run("sail",1);Run("send-failure",2);Run("changed-subscriber",3);Run("missing",4);RunInput("other",1,0,0);RunInput("release",0x8200006bU,0,0);RunInput("sail-input",0x0200006cU,static_cast<int>(0xfffe0003U),0);RunInput("warn",0x0200006bU,0x205,0);RunInput("passed",0x0200006bU,0x205,1);RunInput("noshow",0x0200006bU,0x205,2);RunInput("server",0x0200006bU,0x205,3);RunInput("occupied",0x0200006bU,0x205,4);RunInput("direct",0x020000e3U,0x205,0);RunInput("suppress",0x020000feU,0x205,0);}
