// 공개 Native Battle의 전체 CoreData와 같은 seed/게임·CRT 난수의 실제 최종 상태를 관측한다.
#include "client/NativeFortSnapshot.h"
#include "client/ClientTimeSource.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientCoreDataGlobals.h"
#include "client/ClientRandomGlobals.h"
#include "client/CampaignTemplateStorage.h"
#include "client/EditorFiles.h"
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 외곽 입력/진단 변경만 설치하고 모든 갱신과 직렬화는 실제 CPP에 맡긴다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 이름공간의 별칭이다.
// 현재 지정 폭의 낮은 BYTE부터 같은 필드에 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,unsigned width=4) { for(unsigned byte=0;byte<width;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 이웃 필드는 유지한다.
// 빈 결과와 NUL도 전체 BYTE로 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 지정 물리 전체를 출력한다.
// 진단/예외 문자열의 실제 UTF-8 BYTE를 보존한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 모든 선행 섹션이 유효한 입력에서 공개 Battle을 실행하고 Notify의 파일 억제 입력을 사용한다.
void Run(const std::string& name) {
    c::DisableFixedClientTimeForTests();c::EnableFixedClientTime({25,1000000,name=="seed-retry"?946773314:name=="seed-clock-second"?946684801:946684800}); // 각 독립 입력의 실제 Client 시각을 고정한다.
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;c::Client client(std::move(options));const auto game=client.GameplayGlobals();const auto players=client.PlayerRecords();players->Initialize([](auto,auto){});const auto core=client.CoreDataGlobals();core->Players()=players->Records();core->Select(game->player,0,1,1);
    std::vector<o::RiftTypeRecord> types(256);types[100].techBitIndex=3;types[101].techBitIndex=7;std::vector<o::RiftTypeFrames> frames;for(unsigned type=0;type<256;++type)frames.emplace_back(std::vector<o::FrameCode>(160,{'A',0,0,0}));std::vector<o::SquidDisplayShape> shapes(256);auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;storage->ownerMode.battle=true;game->world.missionPost=false;game->FullDeck()=1;game->GameAux()->DaisType()=70;client.RandomGlobals()->FortCoreSeed()=name=="seed-keep"||name=="seed-keep-game0"?0x12345678:name=="seed-lowffff"?0xbeefffff:name=="seed-upper"||name=="seed-mode-high"?0xbeef0000:0;if(name=="seed-mode-high")client.RandomGlobals()->GameMode()=0x80000001U;if(name.ends_with("game0"))client.RandomGlobals()->Game().SetState(0);
    const auto parent=storage->pool.Allocate(),first=storage->pool.Allocate(),second=storage->pool.Allocate(),dais=storage->pool.Allocate();const auto raw=[&](o::Sid sid){return storage->pool.AllocatedBytes(sid);};raw(parent)[10]=50;Put(raw(parent),6,first.value,2);Put(raw(first),4,second.value,2);Put(raw(second),4,0,2);raw(first)[10]=raw(second)[10]=6;raw(first)[20]=raw(second)[20]=4;Put(raw(first),18,100,2);Put(raw(second),18,101,2);Put(players->Records(),180+0x9c,parent.value);Put(raw(dais),0,0x507950);raw(dais)[10]=70;raw(dais)[34]=1;Put(raw(dais),36,120);
    const std::array<std::uint8_t,10> initial{0x11,0x22,0x33,0x44,0x55,0,0xaa,0xbb,0xcc,0xdd};std::copy(initial.begin(),initial.end(),players->Records().begin()+180+0x6c);std::fill(core->Cached().begin(),core->Cached().end(),std::uint8_t{0x5a});
    if(name=="bit0")storage->types[100].techBitIndex=0;if(name=="bit31")storage->types[100].techBitIndex=31;if(name=="bit32"||name=="bit-pointer"||name=="bit-throw")storage->types[100].techBitIndex=32;if(name=="bit-minus1")storage->types[100].techBitIndex=-1;if(name=="bit-minus2")storage->types[100].techBitIndex=-2;if(name=="duplicate")Put(raw(second),18,100,2);if(name=="flag-zero")raw(first)[20]=0;if(name=="old-lower")players->Records()[180+0x6c+5]=8;if(name=="dais1")Put(raw(dais),36,63);if(name=="dais2")Put(raw(dais),36,64);if(name=="dais-dead")raw(dais)[11]|=2;if(name=="dais-free")raw(dais)[11]|=1;if(name=="dais-void")raw(dais)[11]|=4;if(name=="dais-other")raw(dais)[34]=2;if(name=="dais-bad-vt")Put(raw(dais),0,0);if(name=="cached")core->Current()=core->Cached();if(name.starts_with("core-"))storage->ownerMode.challenge=true;if(name=="unknown")game->player.playerKnown=0;
    std::string trace,error;std::optional<std::string> detail;storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){if(file=="\\Ns\\O\\Ch.cpp"||file=="\\Ns\\O\\Player.cpp")trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(name=="core-fix"&&line==0x55)core->Current()=core->Cached();if(name=="bit-pointer"&&line==0x15a)core->Current()=core->Cached();if((name=="core-throw"&&line==0x55)||(name=="bit-throw"&&line==0x15a))throw std::runtime_error("observer diagnostic stop");});
    auto templates=std::make_shared<c::CampaignTemplateStorage>();o::FortTemplate fort;const auto names=o::FortTemplate::SectionNames();fort.sections.resize(names.size());for(unsigned index=0;index<names.size();++index)if(names[index]=="Territory")fort.sections[index].resize(120);templates->Install(1,std::move(fort),"core.fort");Put(templates->Headers(),20+16,1);std::array<std::uint8_t,87> settings{};std::array<std::uint32_t,256> restrictions{};o::FortMissionSaveHooks mission;mission.current=[] { return 0U; };c::EditorFiles files(root/"elecpj/out/e1750-files",{root/"originals",root/"originalCD"});try{c::SnapshotNativeBattle(client,templates,settings,restrictions,mission,files,1);}catch(const std::exception& ex){error=ex.what();}catch(...){error="other";}
    std::cout<<"case\t"<<name<<'\t'<<Hex(trace)<<'\n'<<"player\t"<<Hex(players->Records().subspan(180+0x6c,10))<<'\n'<<"cache\t"<<Hex(core->Cached())<<'\n'<<"current\t"<<Hex(core->Current())<<'\n';for(unsigned index=0;index<names.size();++index)if(names[index]=="CoreData")std::cout<<"saved\t"<<Hex(templates->Template(1).sections[index])<<'\n';std::cout<<"random\t"<<client.RandomGlobals()->FortCoreSeed()<<'\t'<<client.RandomGlobals()->Game().State()<<'\t'<<client.RandomGlobals()->CrtState()<<'\t'<<client.RandomGlobals()->GameMode()<<'\n';std::cout<<"outer\t"<<Hex(error)<<'\n'; // 공개 전체 반환/예외와 실제 CoreData 쓰기 도달을 구별한다.
}
}
// 게임/GUI/음향·파일 저장 없이 실제 공개 부모의 결과를 출력한다.
int main() { try{for(const auto name:{"seed-zero","seed-upper","seed-mode-high","seed-clock-second","seed-keep","seed-lowffff","seed-keep-game0","seed-zero-game0","seed-retry"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
