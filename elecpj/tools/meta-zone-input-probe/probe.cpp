// CPP 메타 존 메뉴와 하강 확인 입력을 독립 관측한다.
#include "client/NativeMetaObjectInput.h"
#include <array>
#include <iostream>
#include <optional>
#include <string>
using namespace netstorm::client;
// 지정된 폭만 원문 순서로 쓴다.
void Put(std::span<std::uint8_t> bytes,size_t at,std::uint32_t value,size_t width=4){/* 낮은 바이트부터 선택한 폭만 기록한다. */for(size_t i=0;i<width;i++)bytes[at+i]=static_cast<std::uint8_t>(value>>(8*i));}
// 같은 존 기록과 메뉴 효과를 각 입력마다 분리해 관측한다.
void Observe(const char* name,int mode){std::array<std::uint8_t,7344> zones{};std::array<std::uint8_t,50> object{};Put(zones,288,123);object[10]=161;Put(object,0xc,mode==2?51:2,2);if(mode==1)Put(object,8,2,2);std::string trace,error="-";int help=0;NativeMetaObjectInputHooks h;
 h.begin=[&]{trace+="B;";};h.translate=[&](auto source){std::string translated(source);/* 번역 키의 개행도 같은 TSV 항목으로 기록한다. */for(auto& c:translated)if(c=='\n')c='|';trace+="X"+translated+";";if(source=="Challenge Area (id %d)\n"){if(mode==5)return std::string("Area %04d!\n");if(mode==6)return std::string("%300d");}return std::string(source);};h.title=[&](auto value){std::string s(value);/* 제목의 실제 개행은 표 안에서 보존 가능한 기호로 바꾼다. */for(auto& c:s)if(c=='\n')c='|';trace+="T"+s+";";if(mode==4)Put(zones,288,99);};h.command=[&](auto address){trace+="C"+std::to_string(address)+";";return MetaObjectInputCommandValue(address).value_or(0);};h.item=[&](auto text,auto command,auto parameter){trace+="I"+std::string(text)+":"+std::to_string(command)+":"+std::to_string(parameter)+";";};h.helpWord=[&]()->std::optional<std::string>{trace+="H;";help++;if((mode==3&&help==1)||mode==7)return {};return "Help";};h.assertion=[&](auto expression,auto,auto line){trace+="A"+std::to_string(line)+":"+std::string(expression)+";";};h.reference=[&](auto id,auto point){trace+="R"+std::to_string(id)+":"+std::to_string(point.x)+":"+std::to_string(point.y)+";";};bool result=false;
 try{result=InputNativeMetaZoneObject(7,object,{0x10000U,7,8},zones,h);}catch(const std::out_of_range&){error="range";}catch(const std::length_error&){error="length";}catch(const std::exception& e){error=e.what();}std::cout<<name<<'\t'<<error<<'\t'<<result<<'\t'<<(trace.empty()?"-":trace)<<'\t'<<unsigned(zones[288])<<'\n';}
// 입력 release와 signed 영역 번호의 실제 확인 요청을 관측한다.
void Request(const char* name,std::uint32_t code,int y){std::string trace;const auto result=DispatchNativeMetaZoneRequest({code,0,y},[&](auto text){trace+="Q"+std::string(text)+";";});std::cout<<name<<"\t-\t"<<result<<'\t'<<(trace.empty()?"-":trace)<<"\t-\n";}
// 배율·범위·번역·도움말·지연 확인을 각기 실행한다.
int main(){Observe("normal",0);Observe("scale",1);Observe("range",2);Observe("help-recover",3);Observe("mutate",4);Observe("format",5);Observe("too-long",6);Observe("help-null",7);Request("request",0x020000e8U,-3);Request("release",0x820000e8U,-3);Request("other",0x020000e9U,2);}
