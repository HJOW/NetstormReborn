// 실제 CPP 설명 인자의 현재 CS 주소·문자 고리 수명을 관측한다.
#include "client/ClientMetaBattleDescription.h"
#include "client/ScriptCommand.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>
using namespace netstorm::client;
// 원문 문자열의 각 바이트를 순서대로 기록한다.
std::string Hex(std::string_view text){std::ostringstream out;/* 첫 NUL 전에 반환된 모든 바이트만 기록한다. */for(unsigned char c:text)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(c);return out.str();}
// NULL·고리·CS와 소비 시점 변경을 서로 독립적으로 관측한다.
void Observe(const char* name,int mode){ClientChallengeGlobals cs;cs.Prepare([]{});ScriptStringRing strings;std::uint32_t parameter=0;std::string result="-",error="-";try{
 if(mode==1||mode==2){parameter=strings.Store("Title");if(mode==2){/* 고리의 한 바퀴를 실제로 덮어쓴다. */for(int i=0;i<80;i++)strings.Store("Later");}}
 if(mode>=3&&mode<=6){auto bytes=cs.Bytes();bytes[0x100]='A';bytes[0x101]='B';bytes[0x102]=0;parameter=EncodeClientMetaDescriptionAddress(cs,mode==5?0x5350:0x100);if(mode==4)bytes[0x100]='Z';if(mode==6){/* 현재 주소 이후의 모든 바이트를 채워 NUL 부재를 만든다. */for(size_t i=0x100;i<bytes.size();i++)bytes[i]='X';}}
 if(mode==7){cs.Current()=0x7ffffff0;parameter=EncodeClientMetaDescriptionAddress(cs,32);}
 if(auto text=ResolveClientMetaDescriptionText(cs,strings,parameter))result=Hex(*text);
 }catch(const std::out_of_range&){error="range";}catch(const std::overflow_error&){error="overflow";}catch(const std::exception& e){error=e.what();}std::cout<<name<<'\t'<<error<<'\t'<<parameter<<'\t'<<result<<'\n';}
// 각 인자 형태와 오래된 토큰·범위·NUL을 관측한다.
int main(){Observe("null",0);Observe("ring",1);Observe("stale",2);Observe("cs",3);Observe("mutate",4);Observe("past-end",5);Observe("no-nul",6);Observe("overflow",7);}
