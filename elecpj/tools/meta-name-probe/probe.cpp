// 실제 cpppj 이름표 생성 결과의 목적지 전체 바이트와 호출 순서를 출력한다.
#include "client/NativeMetaParticipantName.h"
#include <algorithm>
#include <cstdio>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>

// 지정한 목적지 크기와 길드로 실제 C++ 본문을 호출하고 잘린 결과도 보존한다.
static void Observe(const char* name,std::size_t capacity,const std::string& guild,bool warning) {
    std::vector<std::uint8_t> record(0xd8+capacity,0);record[0x26]='B';record[0x27]='o';record[0x28]='b';record[0x58]=4;
    if (warning) record[0x65]=8;
    std::fill(record.begin()+0xd8,record.end(),0xa5);std::string calls;
    netstorm::client::NativeMetaParticipantNameHooks hooks;
    hooks.translate=[&](auto text) { calls+='T';return std::string(text); };
    hooks.weight=[&](auto) { calls+='W';return std::uint8_t{3}; };
    bool failed=false;try { netstorm::client::WriteNativeMetaParticipantLabel(record,guild,hooks); }catch (const std::out_of_range&) { failed=true; }
    std::cout<<name<<'\t'<<failed<<'\t'<<calls<<'\t';
    for (auto byte:std::span(record).subspan(0xd8)) std::printf("%02x",static_cast<unsigned>(byte)); // 잘린 쓰기와 미작성 꼬리도 대조한다.
    std::cout<<'\n';
}

// 정상·긴 길드·경고 및 실패 경계를 같은 제품 라이브러리에서 관측한다.
int main() {
    Observe("normal",80,"~aABC:",false);Observe("long",80,"~a"+std::string(200,'T')+":",false);
    Observe("warning",100,"",true);Observe("short",20,"",false);
}
