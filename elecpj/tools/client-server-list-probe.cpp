// 실제 CPP NSInfo 목록의 같은 행/체크섬/부분검색/출력 버퍼를 console에서 관측한다.
#include "client/ClientNsInfoGlobals.h"
#include <iomanip>
#include <iostream>
#include <sstream>
#include <bit>
namespace { // 게임/네트워크를 실행하지 않는 독립 현재 물리다.
// 실제 BYTE를 고정 소문자 hex로 기록한다.
std::string Hex(std::span<const char> bytes) { std::ostringstream out;for(auto byte:bytes)out<<std::hex<<std::setw(2)<<std::setfill('0')<<unsigned(static_cast<unsigned char>(byte));return out.str(); } // 모든 BYTE를 보존한다.
// 현재 목록/이름 버퍼/직접 조회 출력과 같은 DWORD를 그대로 쓴다.
void Snapshot(std::string_view name,const netstorm::client::ClientNsInfoGlobals& g,std::span<const char> endpoint,std::span<const char> title,std::int32_t subscriber,bool failed=false) {
    std::cout<<"client-list\t"<<name<<'\t'<<g.serverListChecksum<<'\t'<<g.servers.size()<<'\t';for(const auto& row:g.servers)std::cout<<Hex(row)<<',';std::cout<<'\t'<<Hex(g.serverName)<<'\t'<<Hex(endpoint)<<'\t'<<Hex(title)<<'\t'<<subscriber<<'\t'<<failed<<'\t'<<g.current<<','<<g.zone<<','<<g.passedDiags<<','<<g.rootServerBroadcastPort<<','<<g.leaveMenuCommand<<','<<g.kickoffCommand<<','<<g.sortOptionsCommand<<','<<g.setOptionCommand<<','<<g.excludeTypeCommand<<','<<g.restoreTypeCommand<<'\n'; // 실제 행 순서와 NUL 뒤 저장소도 보존한다.
}
}
// 각 공개 호출의 원문 입력 뒤16개 스냅샷을 기록하고 정상/부분 실패 효과를 비교한다.
int main() {
    try{netstorm::client::ClientNsInfoGlobals g;std::array<char,80> endpoint,title;endpoint.fill(std::bit_cast<char>(std::uint8_t{0xaa}));title.fill(std::bit_cast<char>(std::uint8_t{0xbb}));std::int32_t subscriber=123;const auto snapshot=[&](auto name,bool failed=false){Snapshot(name,g,endpoint,title,subscriber,failed);};snapshot("ctor");
        std::string input="AbC:1;First;9\r\nxxHOSTyy;Second;12\n\nraw";input+=char(-128);input+=";d";input+=char(-1);input+=";-3";input+=char{};input+="tail\n";g.LoadServerNames({reinterpret_cast<const std::uint8_t*>(input.data()),input.size()});snapshot("load");
        g.UpsertServer("HOST;Changed;21",true);snapshot("kept");g.UpsertServer("HOST;Changed;21",false);snapshot("changed");g.UpsertServer("New;Third;77",false);snapshot("append");g.UpsertServer("NEW;Third;77",true);snapshot("duplicate");g.SetServerValue(0,0xffffffffU);snapshot("signed");g.UpsertServer("",false);snapshot("empty");g.UpsertServer(std::string(84,'A')+';'+std::string(84,'B')+";42",false);snapshot("wide");
        g.ReadServerFields(3,endpoint,title,&subscriber);snapshot("read-valid");g.ReadServerFields(-1,endpoint,title,&subscriber);g.SetServerValue(999,1);snapshot("read-invalid");g.serverSelection=3;static_cast<void>(g.ResolveServerName({}));snapshot("name");g.serverSelection=-1;static_cast<void>(g.ResolveServerName([](auto){return std::string("LAN\0tail",8);}));snapshot("lan");bool failed=false;try{static_cast<void>(g.ResolveServerName([](auto){return std::string(80,'x');}));}catch(const std::exception&){failed=true;}snapshot("lan-wide",failed);
        const std::string bad(257,'x');failed=false;try{g.LoadServerNames({reinterpret_cast<const std::uint8_t*>(bad.data()),bad.size()});}catch(const std::exception&){failed=true;}snapshot("bad-load",failed);g.RecalculateServerChecksum();snapshot("checksum");return 0;
    }catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
}
