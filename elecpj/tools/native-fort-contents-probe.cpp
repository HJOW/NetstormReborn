// 공개 Native Battle의 Technology 접두와 뒤따른 Deck 생성 수명을 실제 현재 자료에서 관측한다.
#include "client/NativeFortSnapshot.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/CampaignTemplateStorage.h"
#include "client/EditorFiles.h"
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 독립 입력과 진단의 외부 변경만 설치하며 저장 결과를 계산하지 않는다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 이름공간의 짧은 별칭이다.
// 현재 지정 폭의 낮은 BYTE부터 같은 필드에 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value,unsigned width=4) { for(unsigned byte=0;byte<width;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 이웃 필드는 보존한다.
// NUL과 빈 출력도 행 형식으로 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 전체 실제 바이트를 기록한다.
// 실제 진단의 UTF-8 BYTE를 보존한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 실제 Player/Pool/TYPE와 같은 Template에 공개 Native Battle 접두를 실행한다.
void Run(const std::string& name) {
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;c::Client client(std::move(options));const auto game=client.GameplayGlobals();const auto players=client.PlayerRecords();players->Initialize([](auto,auto){});
    std::vector<o::RiftTypeRecord> types(256);std::vector<o::RiftTypeFrames> frames;for(unsigned type=0;type<256;++type)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(256);auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;storage->ownerMode.battle=true;game->player.templateOwner=1;game->player.playerKnown=name=="unknown"?0:1;game->player.battleOwner=name=="owner0"?0:name=="owner8"?8:1;game->FullDeck()=1;
    const auto parent=storage->pool.Allocate(),first=storage->pool.Allocate(),second=storage->pool.Allocate(),child=storage->pool.Allocate();const auto raw=[&](o::Sid sid){return storage->pool.AllocatedBytes(sid);};raw(parent)[10]=50;Put(raw(parent),6,name=="empty"?0:first.value,2);Put(raw(first),4,second.value,2);Put(raw(second),4,0,2);Put(raw(child),4,0,2);raw(first)[10]=raw(second)[10]=raw(child)[10]=6;raw(first)[20]=raw(second)[20]=raw(child)[20]=4;Put(raw(first),18,100,2);Put(raw(second),18,101,2);Put(raw(child),18,102,2);Put(raw(first),12,0xd2c1,2);Put(players->Records(),game->player.battleOwner*180+0x9c,name=="wide-parent"?0x10005:parent.value);
    if(name=="wide-content-type")storage->containedType=0x106;if(name=="flag-zero")raw(first)[20]=0;if(name=="qa-byte"||name=="qa-both")storage->types[100].flags1|=0x1000;if(name=="qa-word"||name=="qa-both")storage->types[100].flags1|=0x2000;if(name=="list-required")storage->types[100].contentListFlags=4;if(name=="parent-required")storage->types[50].containerListFlags=4;if(name.starts_with("list-")&&name!="list-required")storage->types[100].contentListFlags=0x104;if(name.starts_with("world-"))raw(first)[20]|=0x80;if(name.starts_with("nested")){storage->types[100].flags1|=0x20000;Put(raw(first),6,name=="nested-cycle"?first.value:child.value,2);}if(name=="content-cycle")Put(raw(second),4,first.value,2);if(name=="kind-range")Put(raw(first),18,256,2);if(name=="kind-zero")Put(raw(first),18,0,2);if(name=="kind-last")Put(raw(first),18,255,2);
    if(name.starts_with("dead")){raw(parent)[11]|=2;game->finder.checkingDead=std::uint32_t{1};game->Authority()->boss=false;}
    std::string trace,error;std::optional<std::string> detail;storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){if(line==0xbb1||line==0x116||line==0x13c)trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(name=="world-fix"&&line==0xbb1)raw(first)[20]=0;if(name=="list-fix"&&line==0x116)raw(first)[21]=1;if(name=="dead-fix"&&line==0x13c)Put(raw(parent),6,second.value,2);if((name=="world-throw"&&line==0xbb1)||(name=="list-throw"&&line==0x116)||(name=="dead-throw"&&line==0x13c))throw std::runtime_error("observer diagnostic stop");});
    auto templates=std::make_shared<c::CampaignTemplateStorage>();o::FortTemplate fort;fort.sections.resize(o::FortTemplate::SectionNames().size());templates->Install(1,std::move(fort),"contents.fort");const auto before=templates->FindSection(1,"Deck");std::array<std::uint8_t,87> settings{};std::array<std::uint32_t,256> restrictions{};o::FortMissionSaveHooks mission;c::EditorFiles files(root/"elecpj/out/e1748-files",{root/"originals",root/"originalCD"});try{c::SnapshotNativeBattle(client,templates,settings,restrictions,mission,files,1);}catch(const std::exception& ex){error=ex.what();}catch(...){error="other";}const auto after=templates->FindSection(1,"Deck");const bool completed=after.section&&(after.section!=before.section||after.generation!=before.generation);
    std::cout<<"case\t"<<name<<'\t'<<!completed<<'\t'<<Hex(trace)<<'\n';const auto names=o::FortTemplate::SectionNames();for(unsigned index=0;index<names.size();++index)if(names[index]=="Technology")std::cout<<"saved\t"<<Hex(templates->Template(1).sections[index])<<'\n';std::cout<<"outer\t"<<Hex(error)<<'\t'<<completed<<'\n'; // 전체 저장 완료가 아닌 Technology 뒤의 실제 생성 증거다.
}
}
// 게임/GUI/음향과 파일 저장을 실행하지 않고 독립 사례의 실제 CPP 결과만 출력한다.
int main() { try{for(const auto name:{"normal","unknown","owner0","owner8","wide-parent","wide-content-type","empty","flag-zero","qa-byte","qa-word","qa-both","list-required","parent-required","list-missing","list-fix","list-throw","world-flag","world-fix","world-throw","nested","nested-cycle","content-cycle","dead","dead-fix","dead-throw","kind-range","kind-zero","kind-last"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
