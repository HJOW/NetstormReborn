// 공개 Native Fort의 실제 Money/Mission/Badges와 현재 외부 getter 순서를 관측한다.
#include "client/NativeFortSnapshot.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientRandomGlobals.h"
#include "client/CampaignTemplateStorage.h"
#include "client/EditorFiles.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawFortBadgesGlobals.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 입력과 외부 getter의 명시 변경만 설치하며 저장은 실제 CPP가 수행한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 실제 제품 이름공간의 짧은 별칭이다.
// 지정 DWORD의 낮은 BYTE부터 같은 필드에 입력한다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 다른 필드는 보존한다.
// 빈 결과와 NUL도 전체 BYTE로 보존한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // 같은 실제 바이트 전체를 출력한다.
// 진단/예외 문자열을 UTF-8 BYTE로 보존한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// 현재 실제 Client/Template와 명시 Mission 읽기 callback에서 공개 Fort 전체 부모를 실행한다.
void Run(const std::string& name) {
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;c::Client client(std::move(options));const auto game=client.GameplayGlobals();client.PlayerRecords()->Initialize([](auto,auto){});game->player.templateOwner=1;game->player.battleOwner=1;game->player.playerKnown=0;game->FullDeck()=1;
    std::vector<o::RiftTypeRecord> types(256);std::vector<o::RiftTypeFrames> frames;for(unsigned type=0;type<256;++type)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(256);auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;storage->ownerMode.fort=true;storage->chunks=o::ChunkMap(1,1);
    const auto badges=client.FortBadges()->Records();for(unsigned index=0;index<28;++index){Put(badges,index*220,1000+index);Put(badges,index*220+216,0);} // 장부의 나머지 CRT/ASCII/padding은 그대로 둔다.
    Put(badges,0,2);Put(badges,216,3);Put(badges,220,200);Put(badges,220+216,257);Put(badges,440,255);Put(badges,440+216,8);Put(badges,660,2);Put(badges,660+216,99);
    if(name=="badges-empty")for(unsigned index=0;index<28;++index)Put(badges,index*220+216,0); // 실제 현재 count만 비운다.
    if(name=="badges-wrap")Put(badges,216,256);if(name=="badges-wide-type")Put(badges,0,0x10000002);if(name=="badges-duplicate-zero")Put(badges,216,0);if(name=="badges-type-zero"){Put(badges,0,0);Put(badges,216,4);}if(name=="badges-negative")Put(badges,216,0xffffffffU);if(name=="badges-last"){for(unsigned index=0;index<28;++index)Put(badges,index*220+216,0);Put(badges,0,254);Put(badges,216,8);Put(badges,220,255);Put(badges,220+216,9);}if(name=="badges-all")for(unsigned index=0;index<28;++index){Put(badges,index*220,index);Put(badges,index*220+216,index+1);} // type0..27의 현재 장부를 순서대로 제공한다.
    std::array<std::vector<std::uint8_t>,3> names{{{0},{'A','l','p','h','a',0},{'B','e','t','a',0}}};if(name=="empty-name")names[1]={0};if(name=="nul-name")names[1]={'A',0,'T','a','i','l',0};if(name=="high-name")names[1]={0x80,0xff,0};if(name=="missing-nul")names[1]={'A','l','p','h','a'};if(name=="capacity-fit"||name=="capacity-last"||name=="long-name"){names[1].assign(name=="capacity-fit"?16374:name=="capacity-last"?16375:65536,std::uint8_t{'X'});names[1].push_back(0);}
    std::uint32_t current=name=="no-mission"?0:1,calls{};std::array<std::uint32_t,3> flags{0,0xabcd0001U,0xabcd0002U};std::string trace,error;std::optional<std::string> detail;storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){if(line==0x9b){trace+="A"+std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(name=="null-throw")throw std::runtime_error("observer diagnostic stop");}});
    o::FortMissionSaveHooks mission;mission.current=[&]{const auto selected=current;trace+="C"+std::to_string(selected)+";";if(name=="current-mutation"&&!calls)current=2;++calls;return selected;};mission.name=[&]()->std::optional<std::span<const std::uint8_t>>{trace+="N"+std::to_string(current)+";";if(!current||current>2)throw std::out_of_range("observer name physical");if(name=="null-name"||name=="null-throw")return std::nullopt;const auto value=std::span<const std::uint8_t>(names[current]);if(name=="name-reselect")current=2;if(name=="name-removes")current=0;return value;};mission.field=[&](auto token,auto offset){trace+="F"+std::to_string(token)+":"+std::to_string(offset)+";";if(!token||token>2)throw std::out_of_range("observer field physical");if(offset==0x58){if(name=="field-reselect")current=2;if(name=="sequence-mutation")flags[token]=0x76543210;return token*0x11111111U;}if(offset==0x54)return flags[token];throw std::out_of_range("observer field offset");};
    auto templates=std::make_shared<c::CampaignTemplateStorage>();o::FortTemplate fort;const auto sections=o::FortTemplate::SectionNames();fort.sections.resize(sections.size());for(unsigned index=0;index<sections.size();++index){if(sections[index]=="State")fort.sections[index].resize(28);if(sections[index]=="Territory")fort.sections[index].resize(120);} // State+17=0로 TypeNames 본문을 선택하지 않는다.
    templates->Install(1,std::move(fort),"tail.fort");Put(templates->Headers(),20+16,1);const auto before=templates->FindSection(1,"Badges");std::array<std::uint8_t,87> settings{};std::array<std::uint32_t,256> restrictions{};c::EditorFiles files(root/"elecpj/out/e1752-files",{root/"originals",root/"originalCD"});try{c::SnapshotNativeFort(client,templates,settings,restrictions,mission,files,1);}catch(const std::exception& ex){error=ex.what();}catch(...){error="other";}const auto after=templates->FindSection(1,"Badges");const bool completed=after.section&&(after.section!=before.section||after.generation!=before.generation);
    std::cout<<"case\t"<<name<<'\t'<<!completed<<'\t'<<Hex(trace)<<'\n';for(unsigned index=0;index<sections.size();++index)if(sections[index]=="Money"||sections[index]=="Mission"||sections[index]=="Badges")std::cout<<"section\t"<<sections[index]<<'\t'<<Hex(templates->Template(1).sections[index])<<'\n';std::cout<<"globals\t"<<client.RandomGlobals()->Game().State()<<'\t'<<current<<'\t'<<calls<<'\n'<<"outer\t"<<Hex(error)<<'\t'<<completed<<'\n'; // 전체 JS Native 저장 완료가 아닌 세 후단 본문만 대조한다.
}
}
// 실제 게임/GUI/음향·파일 저장 없이 공개 부모의 후단을 관측한다.
int main() { try{for(const auto name:{"normal","no-mission","empty-name","nul-name","high-name","missing-nul","null-name","null-throw","current-mutation","name-reselect","name-removes","field-reselect","sequence-mutation","capacity-fit","capacity-last","long-name","badges-empty","badges-wrap","badges-wide-type","badges-duplicate-zero","badges-type-zero","badges-negative","badges-last","badges-all"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
