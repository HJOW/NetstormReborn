// 실제 Native FortDescend 준비와 전체 Fort snapshot/파일을 연결한 공개 호출의 전체 섹션·현재값·부분 실패를 관측한다.
#include "client/NativeFortSnapshot.h"
#include "client/NativeFortPreparation.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/RawButtonControls.h"
#include "client/ClientTimeSource.h"
#include "client/ClientMain.h"
#include "client/ClientDiagnostics.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientCoreDataGlobals.h"
#include "client/ClientRandomGlobals.h"
#include "client/CampaignTemplateStorage.h"
#include "client/EditorFiles.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawFortBadgesGlobals.h"
#include <chrono>
#include <fstream>
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 실제 공개 부모를 실행하고 외부 입력과 진단 callback만 제어한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 이름공간의 별칭이다.
// 지정 폭의 낮은 BYTE부터 같은 물리에 입력한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,unsigned width=4) { for(unsigned byte=0;byte<width;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 주변 필드는 보존한다.
// 현재 실제 DWORD만 읽는다.
std::uint32_t Get(std::span<const std::uint8_t> bytes,std::size_t at) { return std::uint32_t(bytes[at])|(std::uint32_t(bytes[at+1])<<8)|(std::uint32_t(bytes[at+2])<<16)|(std::uint32_t(bytes[at+3])<<24); }
// 빈 결과와 NUL도 전체 BYTE로 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 지정 물리 전체를 출력한다.
// 문자열의 원문 UTF-8 BYTE를 보존한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 두 실제 manager에 정의된35섹션/State/Territory를 준비한다.
void Install(c::CampaignTemplateStorage& templates,unsigned slot,bool names,bool suppress) { o::FortTemplate fort;const auto sections=o::FortTemplate::SectionNames();fort.sections.resize(sections.size());for(unsigned index=0;index<sections.size();++index){fort.sections[index]={static_cast<std::uint8_t>(slot*16+index)};if(sections[index]=="State"){fort.sections[index].assign(28,0);fort.sections[index][17]=names?1:0;}if(sections[index]=="Territory")fort.sections[index].assign(120,0);}templates.Install(slot,std::move(fort),slot==1?"one.fort":"two.fort");Put(templates.Headers(),slot*20+16,suppress?1:0); }
// 새 사용자 작업 namespace 안에서 실제 Client를 실행 없이 구성하고 공개 저장만 호출한다.
void Run(const std::string& name,const std::filesystem::path& work) {
    c::DisableFixedClientTimeForTests();c::EnableFixedClientTime({25,1000000,946684800});std::filesystem::create_directories(work);const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;c::Client client(std::move(options));const auto game=client.GameplayGlobals();const auto players=client.PlayerRecords();players->Initialize([](auto,auto){});game->player.templateOwner=1;game->player.battleOwner=1;game->player.playerKnown=0;game->FullDeck()=1;
    std::vector<o::RiftTypeRecord> types(256);std::vector<o::RiftTypeFrames> frames;for(unsigned type=0;type<256;++type){types[type].name="T"+std::to_string(type);frames.emplace_back(std::vector<o::FrameCode>(160,{'A',0,0,0}));}std::vector<o::SquidDisplayShape> shapes(256);auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;storage->chunks=o::ChunkMap(3,2);storage->ownerMode.fort=true;storage->ownerMode.battle=name=="battle"||name=="both"||name=="current-owner"||name=="current-mode"||name=="present-owner"||name=="core";if(storage->ownerMode.battle&&name!="both")storage->ownerMode.fort=false;if(name=="none"||name=="none-missing"||name=="present-none"||name=="none-owner9"||name=="present-owner9")storage->ownerMode.fort=storage->ownerMode.battle=false;if(name=="wrong-mode"||name=="mode-fix")storage->ownerMode.fort=false;if(name=="wrong-owner"||name=="owner-fix")game->player.templateOwner=2;if(name=="none-owner9"||name=="present-owner9")game->player.templateOwner=9;
    const auto core=client.CoreDataGlobals();core->Players()=players->Records();if(name=="core"){core->Select(game->player,0,1,1);game->world.missionPost=false;client.RandomGlobals()->FortCoreSeed()=0x12345678;}
    const auto badges=client.FortBadges()->Records();for(unsigned index=0;index<28;++index){Put(badges,index*220,1000+index);Put(badges,index*220+216,0);}Put(badges,0,2);Put(badges,216,3);
    auto templates=std::make_shared<c::CampaignTemplateStorage>();Install(*templates,1,true,false);Install(*templates,2,true,false);if(name=="missing"||name=="present-missing"||name=="none-missing"||name=="missing-fix")templates->Clear(1);if(name=="mine")Put(templates->Headers(),20+8,1);if(name=="mission")storage->links.mission=true;
    auto local=client.LocalStateGlobals();local->BattleTerritory()=0x12345678;std::fill(storage->islands.records.begin(),storage->islands.records.end(),std::uint8_t{});Put(storage->islands.records,0,1);Put(storage->islands.records,12,1); // 실제 중립 섬0 하나와 현재 Territory0이다.
    for(unsigned index=0;index<6;++index){auto& chunk=storage->chunks.At(index%3,index/3);chunk.island=index%3==0?0:127;for(unsigned byte=0;byte<6;++byte)chunk.record[byte]=static_cast<std::uint8_t>(20+index*6+byte);} // 선택 밖의 현재 지도 BYTE도 유지한다.
    for(unsigned slot=1;slot<=2;++slot){std::vector<std::uint8_t> records(name=="read-short"&&slot==1?119:120);for(unsigned index=0;index<records.size();++index)records[index]=static_cast<std::uint8_t>((slot==1?0x80:0x40)+index);templates->WriteSection(templates->CreateSection(slot,"Territory"),records);} // 두 Template의 서로 다른 실제 입력이다.
    const std::int32_t territory=name=="last"?19:name=="negative"?-1:name=="twenty"?20:name=="invalid"?127:0; // 원문 signed 지역 인자를 절삭하지 않는다.
    if(name=="last")storage->islands.records[16]=19;if(name=="read-only")Put(templates->Headers(),28,1);if(name=="owner-nine")game->player.templateOwner=9;if(name=="read-end-switch")templates->Territory(1).end=1;if(name=="no-island")Put(storage->islands.records,0,0);if(name=="not-fort")storage->ownerMode.fort=false;
    if(name=="disk-dir")std::filesystem::create_directories(work/"one.fort");c::RawButtonControls controls(o::OriginalEdition::Patch1078);std::array<std::uint8_t,6> returned{};bool hasResult=false; // 실제 빈 Gump 등록표와 반환값의 존재를 구분한다.
    std::string trace,error;std::optional<std::string> detail;storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(name=="read-end-switch"&&line==0x2e)game->player.templateOwner=2;if(name=="mode-fix"&&line==0x531)storage->ownerMode.fort=true;if(name=="owner-fix"&&line==0x532)game->player.templateOwner=1;if(name=="missing-fix"&&line==0x530)templates->Borrow(1,2);if(name=="diagnostic-throw"&&line==0x24b)throw std::runtime_error("observer diagnostic stop");});
    std::uint32_t calls{};o::FortMissionSaveHooks mission;mission.current=[&]{++calls;if(name=="mission-throw"||(name=="retry"&&calls==1))throw std::runtime_error("observer mission stop");if(name=="current-owner"||name=="present-owner")game->player.templateOwner=2;if(name=="current-mode")storage->ownerMode.fort=true;return 0U;};if(name=="diagnostic-throw")game->player.templateOwner=2;std::array<std::uint8_t,87> settings{};std::array<std::uint32_t,256> restrictions{};c::EditorFiles files(work,{root/"originals",root/"originalCD"});
    const auto execute=[&]{hasResult=false;returned=c::PrepareNativeFortDescend(client,*templates,controls,territory,[&](auto slot){trace+="S"+std::to_string(slot)+";";c::SnapshotNativeFort(client,templates,settings,restrictions,mission,files,slot);});hasResult=true;}; // 실제 UberGump 준비→SnapshotNativeFortSlot의 같은 공개 본문을 조합한다.
    for(unsigned pass=0;pass<(name=="retry"||name=="twice"?2U:1U);++pass){bool failed=false;error.clear();try{execute();}catch(const std::exception& ex){failed=true;error=ex.what();}catch(...){failed=true;error="other";}std::cout<<"case\t"<<name<<'\t'<<pass<<'\t'<<failed<<'\t'<<Hex(trace)<<'\n';for(unsigned slot=1;slot<=2;++slot){const auto header=templates->Headers().subspan(slot*20,20);std::cout<<"header\t"<<slot<<'\t'<<bool(Get(header,0))<<'\t'<<Get(header,4)<<'\t'<<Get(header,8)<<'\t'<<Get(header,12)<<'\t'<<Get(header,16);if(Get(header,0))std::cout<<'\t'<<Hex(templates->CurrentSection(slot));else std::cout<<"\t-";std::cout<<'\n';if(Get(header,0)){const auto sections=o::FortTemplate::SectionNames();for(unsigned index=0;index<sections.size();++index)std::cout<<"section\t"<<slot<<'\t'<<sections[index]<<'\t'<<Hex(templates->Template(slot).sections[index])<<'\n';}} // 모든35섹션을 부분 실패 뒤에도 그대로 출력한다.
        std::cout<<"globals\t"<<game->player.templateOwner<<'\t'<<game->player.battleOwner<<'\t'<<game->player.playerKnown<<'\t'<<storage->ownerMode.fort<<'\t'<<storage->ownerMode.battle<<'\t'<<calls<<'\t'<<templates->SerializationVersion()<<'\t'<<templates->SerializationGlobalsOwner()->scope<<'\n'<<"random\t"<<client.RandomGlobals()->FortCoreSeed()<<'\t'<<client.RandomGlobals()->Game().State()<<'\t'<<client.RandomGlobals()->CrtState()<<'\t'<<client.RandomGlobals()->GameMode()<<'\n';
        std::cout<<"result\t"<<(hasResult?Hex(returned):"-")<<"\nwarning\t"<<Hex(std::string_view(client.DiagnosticGlobals().log.buffer.data()))<<"\nlocal\t"<<local->BattleTerritory()<<"\nislands\t"<<Hex(storage->islands.records)<<'\n';
        for(unsigned index=0;index<6;++index){const auto& chunk=storage->chunks.At(index%3,index/3);std::cout<<"chunk\t"<<index<<'\t'<<unsigned(chunk.island)<<'\t'<<Hex(chunk.record)<<'\n';} // 같은 현재 지도 전체의 실제 갱신 결과다.
        for(const auto filename:{"one.fort","two.fort"}){const auto path=work/filename;const bool exists=std::filesystem::is_regular_file(path);std::vector<std::uint8_t> bytes;if(exists){std::ifstream stream(path,std::ios::binary);bytes.assign(std::istreambuf_iterator<char>(stream),{});}std::cout<<"file\t"<<filename<<'\t'<<exists<<'\t'<<Hex(bytes)<<'\n';} // 실제 사용자 작업 파일 전체를 기록한다.
    }

}
}
// 실제 게임/GUI/음향 없이 공개 API의 독립 사례만 콘솔에서 관측한다.
int main() { try{const auto base=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"elecpj/out/e1775-files"/std::to_string(std::chrono::steady_clock::now().time_since_epoch().count());for(const auto name:{"normal","last","read-only","negative","twenty","invalid","read-short","owner-nine","read-end-switch","mission-throw","retry","disk-dir","twice","no-island","not-fort"})Run(name,base/name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
