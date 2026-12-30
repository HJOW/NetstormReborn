// 실제 두 창 LAN 전투의 Factory·내용물 입력을 C++ 생산 재계산에 전달한다.
#include "client/RawCampaignProductionBindings.h"
#include <algorithm>
#include <array>
#include <cstdint>
#include <iomanip>
#include <iostream>
#include <span>
#include <stdexcept>
#include <string>
#include <vector>

// 원본 복원 함수의 짧은 이름이다.
namespace o = netstorm::o;
namespace client = netstorm::client;
// 현재 입력에서 선택되지 않은 생성·삭제 효과는 즉시 실패한다.
[[noreturn]] void unexpected() { throw std::logic_error("Factory 시험의 미선택 경계"); }
// 한 16진수 글자를 바이트 값으로 바꾼다.
unsigned digit(char value) {
    if (value >= '0' && value <= '9') return static_cast<unsigned>(value - '0');
    if (value >= 'a' && value <= 'f') return static_cast<unsigned>(value - 'a' + 10);
    throw std::runtime_error("Factory 16진수 입력 오류");
}
// 관측 바이트열을 정확한 물리 폭으로 복원한다.
std::vector<std::uint8_t> decode(const std::string& text, std::size_t length) {
    if (text.size()!=length*2) throw std::runtime_error("Factory 입력 바이트 폭 오류"); std::vector<std::uint8_t> out(length);
    // 두 글자마다 한 바이트를 복원한다.
    for (std::size_t index=0;index<length;++index) out[index]=static_cast<std::uint8_t>(digit(text[index*2])*16+digit(text[index*2+1])); return out;
}
// 실제 Client가 사용한 SID와 50바이트다.
struct Row { unsigned sid{}; std::vector<std::uint8_t> bytes; };
// 관측한 Factory의 TYPE 플래그·SID·내용물이다.
struct Factory { Row row; std::uint32_t flags1{},flags2{}; std::vector<Row> contents; };
// 관측 대상과 무관한 공간 생성은 시험에서 호출하지 않는다.
o::BridgeConnectState links() { o::BridgeConnectState value; value.bridgeType=82; value.islandType=94; value.stalagType=95; value.connectorType=155; value.noIslandType=157; value.battle=true; return value; }
// 실제 입력과 동일 SID·연결·TYPE 플래그로 같은 C++ 생산 부모를 실행한다.
int main() {
    try {
        std::string sample,stage,encoded; unsigned owner{},config{},fullDeck{},factoryCount{};
        // 단계마다 별도 Pool과 Deck을 만들며 이전 결과를 입력으로 사용하지 않는다.
        while (std::cin >> sample >> stage >> owner >> config >> fullDeck >> encoded >> factoryCount) {
            if(owner<1||owner>8||config>1||fullDeck!=0||factoryCount==0||factoryCount>64)throw std::runtime_error("Factory 공통 입력 범위"); const auto before=decode(encoded,o::kProductionDeckBytes); std::vector<Factory> factories;
            // 관측된 목록과 종속을 순서대로 읽는다.
            for(unsigned i=0;i<factoryCount;++i){Factory f;unsigned count{};if(!(std::cin>>f.row.sid>>encoded>>f.flags1>>f.flags2>>count)||count>512)throw std::runtime_error("Factory 입력 누락");f.row.bytes=decode(encoded,50);
                // 표준 입력에서 공장 행과 그 내용물 종속 행을 차례로 읽는다.
                for(unsigned j=0;j<count;++j){Row row;if(!(std::cin>>row.sid>>encoded))throw std::runtime_error("종속 입력 누락");row.bytes=decode(encoded,50);f.contents.push_back(std::move(row));} factories.push_back(std::move(f));}
            unsigned allowedCount{};if(!(std::cin>>allowedCount)||allowedCount>188)throw std::runtime_error("허용 입력 누락");std::array<std::uint32_t,256> restrictions{};
            // 실제 조회한 TYPE의 금지값만 입력하고 다른 미사용 칸은 0으로 둔다.
            for(unsigned i=0;i<allowedCount;++i){unsigned type{},allowed{};if(!(std::cin>>type>>allowed)||type>=188||allowed>1)throw std::runtime_error("허용 입력 범위");restrictions[type]=allowed?0:1;}
            std::array<o::RiftTypeRecord,188> types{};
            // Factory가 실제 재계산에서 읽는 각 현재 TYPE 플래그를 설치한다.
            for(const auto& f:factories){const auto kind=f.row.bytes.at(10);if(kind>=types.size())throw std::runtime_error("Factory TYPE 범위");types[kind].flags1=f.flags1;types[kind].flags2=f.flags2;}
            std::vector<o::RiftTypeFrames> frames(types.size(),o::RiftTypeFrames({}));std::vector<o::SquidDisplayShape> shapes(types.size());client::RawSurfaceWorld world(o::OriginalEdition::Patch1078,types,frames,shapes,links(),97);auto core=world.Core();core.ownerMode.battle=true;core.ownerMode.fort=false;
            std::vector<Row> rows;
            // Factory와 종속은 공통 Pool의 같은 원래 SID를 사용한다.
            for(const auto& f:factories){rows.push_back(f.row);rows.insert(rows.end(),f.contents.begin(),f.contents.end());}
            std::sort(rows.begin(),rows.end(),[](const Row& a,const Row& b){return a.sid<b.sid;});rows.erase(std::unique(rows.begin(),rows.end(),[](const Row& a,const Row& b){if(a.sid==b.sid&&a.bytes!=b.bytes)throw std::runtime_error("중복 SID 입력 불일치");return a.sid==b.sid;}),rows.end());
            const auto layout=core.pool.Layout();unsigned maxClient=0,maxServer=0;
            // 실제 client/server SID 양쪽의 필요한 마지막 번호만 찾는다.
            for(const auto& row:rows){if(row.sid<5||row.sid>=layout.predictableFirst)throw std::runtime_error("관측 SID 영역 오류");if(row.sid<layout.serverFirst)maxClient=std::max(maxClient,row.sid);else maxServer=std::max(maxServer,row.sid);}
            // 같은 실제 영역 할당기를 전진시켜 관측 번호를 확보한다.
            for(unsigned current=0;current<maxClient;){const auto sid=core.pool.Allocate(2).value;if(sid<=current)throw std::runtime_error("client SID 순서");current=sid;}
            for(unsigned current=0;current<maxServer;){const auto sid=core.pool.Allocate(0).value;if(sid<=current)throw std::runtime_error("server SID 순서");current=sid;}
            // 모든 할당 이후 실제 슬롯과 연결 바이트만 복사한다.
            for(const auto& row:rows){auto raw=core.pool.AllocatedBytes(o::Sid{static_cast<std::uint16_t>(row.sid)});std::copy(row.bytes.begin(),row.bytes.end(),raw.begin());}
            // 공장 목록을 비우고 입력 공장 SID로 다시 만든다.
            auto& list=core.bookkeeping.Factories();list.entries.clear();for(const auto& f:factories)list.entries.push_back(f.row.sid);list.count=static_cast<std::uint32_t>(list.entries.size());
            std::array<std::uint8_t,9*180> records{};o::PlayerWorldState playerState;playerState.templateOwner=owner;playerState.battleOwner=owner;playerState.playerKnown=1;o::RawPlayerWorld player(core.pool,core.postPop,records,playerState,{});
            o::CarrierPreDestroyState carrierState;o::RawCarrierPreDestroy carrier(core.pool,carrierState,{[](o::Sid,std::uint32_t){unexpected();},[](o::Sid,std::uint32_t){unexpected();},[]{unexpected();}});
            o::ContainedCreateState createState;o::RawContainedCreate create(core.pool,createState,{[](std::uint32_t,std::uint32_t)->o::Sid{unexpected();},[](o::Sid){unexpected();},[](o::Sid,o::Sid,std::uint32_t){unexpected();}});
            o::RawProductionDeck deck(player,[](std::span<std::uint8_t> bytes){std::fill(bytes.begin(),bytes.end(),std::uint8_t{0});},[](o::ProductionDeckAssertion){unexpected();});const auto token=deck.Get(owner);std::copy(before.begin(),before.end(),deck.Bytes(token).begin());
            o::RawTotalMade allowed(o::OriginalEdition::Patch1078,types,core.bookkeeping,restrictions,[](o::TotalMadeAssertion){unexpected();});const bool mission=false;const std::uint32_t full=fullDeck,freeTechnology=153,templeProduct=133;
            client::CampaignProductionEffects effects;effects.configInt=[config](std::string_view key){if(key!="getTeleportTechFree")unexpected();return static_cast<std::int32_t>(config);};effects.modeAssertion=[]{unexpected();};
            client::RawCampaignProductionBindings production(core,player,carrier,create,deck,allowed,carrierState,{mission,full,freeTechnology,templeProduct},effects);if(production.Refresh(owner)!=token)throw std::runtime_error("Deck 주소 변경");
            std::cout<<sample<<'\t'<<stage<<'\t'<<owner<<'\t';
            // 원본과 같은 생산 Deck의 전체 352바이트를 출력한다.
            for(auto byte:deck.Bytes(token))std::cout<<std::hex<<std::setw(2)<<std::setfill('0')<<static_cast<unsigned>(byte);std::cout<<std::dec<<'\n';
        }
        if(!std::cin.eof())throw std::runtime_error("Factory 관측 입력 오류");return 0;
    }catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;}
}
