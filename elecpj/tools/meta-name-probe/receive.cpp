// 실제 cpppj CS에 이름 변경 패킷을 전달해 기록 전체와 호출 순서를 출력한다.
#include "client/NativeMetaParticipantName.h"
#include <cstdio>
#include <iostream>
#include <stdexcept>
#include <string>
#include <vector>

// 활성·송신자·절단 입력의 실제 부분 쓰기와 표시 호출을 보존한다.
static void Observe(const char* name,bool active,bool found,bool truncated) {
    netstorm::client::ClientChallengeGlobals challenge;challenge.Prepare([] {});auto record=challenge.Participant(2);
    record[0]=2;record[4]=77;record[0x26]='B';record[0x27]='o';record[0x28]='b';record[0x64]=active?1:0;record[0x58]=4;
    std::vector<std::uint8_t> packet(truncated?10:11);packet[4]=found?77:123;packet[8]='A';packet[9]='B';std::string calls;
    netstorm::client::NativeMetaParticipantNameHooks hooks;
    hooks.translate=[&](auto text) { calls+='T';return std::string(text); };hooks.weight=[&](auto) { calls+='W';return std::uint8_t{3}; };
    hooks.update=[&](auto participant,auto mask) { calls+='U';calls+=std::to_string(participant);calls+=':';calls+=std::to_string(mask); };hooks.refreshInfo=[&] { calls+='R'; };
    bool failed=false;try { netstorm::client::ReceiveNativeMetaParticipantName(challenge,packet,hooks); }catch (const std::out_of_range&) { failed=true; }
    std::cout<<name<<'\t'<<failed<<'\t'<<(calls.empty()?"-":calls)<<'\t';
    for (auto byte:record) std::printf("%02x",static_cast<unsigned>(byte)); // 기록 전체와 실패 전 복사를 그대로 남긴다.
    std::cout<<'\n';
}

// 성공, 비활성, 미발견, NUL 없는 입력을 독립 제품 코드로 실행한다.
int main() { Observe("active",true,true,false);Observe("inactive",false,true,false);Observe("missing",true,false,false);Observe("truncated",true,true,true); }
