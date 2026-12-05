// 실제 공개 Native Fort snapshot의 TypeNames 접두와 다음 Technology 생성 표식을 관측한다.
#include "client/NativeFortSnapshot.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/CampaignTemplateStorage.h"
#include "client/EditorFiles.h"
#include "client/RawSurfaceWorld.h"
#include <iomanip>
#include <iostream>
#include <sstream>
namespace { // 입력과 관측만 구성하며 Native Basics 본문은 제품이 실행한다.
namespace c=netstorm::client;namespace o=netstorm::o; // 제품 이름공간의 별칭이다.
// 원문 DWORD 입력만 같은 헤더에 쓴다.
void Put(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) { for(unsigned byte=0;byte<4;++byte)bytes[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); } // 주변 BYTE는 유지한다.
// 현재 BYTE와 trace를 행 구분자 없이 표현한다.
std::string Hex(std::span<const std::uint8_t> bytes) { if(bytes.empty())return "-";std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str(); } // NUL도 남긴다.
// 문자열의 실제 바이트를 같은 형식으로 기록한다.
std::string Hex(std::string_view text) { return Hex({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}); }
// State+17을 명시 입력으로 제공하는 실제 두 Template를 설치한다.
void Install(c::CampaignTemplateStorage& templates,unsigned slot,unsigned length,bool enabled) { o::FortTemplate fort;const auto names=o::FortTemplate::SectionNames();fort.sections.resize(names.size());for(unsigned index=0;index<names.size();++index)if(names[index]=="State"){fort.sections[index].resize(length);for(unsigned byte=0;byte<length;++byte)fort.sections[index][byte]=static_cast<std::uint8_t>(32+byte);if(length>17)fort.sections[index][17]=enabled?1:0;}templates.Install(slot,std::move(fort),slot==1?"first.fort":"second.fort"); } // 미정 초기 State를 별도 고정하지 않는다.
// 실제 다음 섹션의 생성 수명만 관측하며 private Native 메서드를 노출하지 않는다.
c::TemplateWriteStream Technology(c::CampaignTemplateStorage& templates) { try{return templates.FindSection(1,"Technology");}catch(...){return {};} }
// 한 외곽 입력의 공개 Native snapshot을 실행하고 TypeNames 접두만 비교 자료로 남긴다.
void Run(const std::string& name) {
    const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();c::ClientOptions options;options.gameDirectory=root/"originals";options.noAudio=true;c::Client client(std::move(options));auto game=client.GameplayGlobals();const auto count=name=="count-zero"?0U:name=="count256"?256U:3U;std::vector<o::RiftTypeRecord> types(count);for(unsigned type=0;type<count;++type)types[type].name=type==0?"Alpha":type==1?"Beta":"type"+std::to_string(type);if(name=="nul-name")types[1].name=std::string("Beta\0Tail",9);if(name=="high-name")types[1].name=std::string("\x80\xff",2);std::vector<o::RiftTypeFrames> frames;for(unsigned type=0;type<count;++type)frames.emplace_back(std::vector<o::FrameCode>{});std::vector<o::SquidDisplayShape> shapes(count);auto storage=std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078,types,frames,shapes,nullptr,game->Authority(),game->GameAux());const_cast<std::shared_ptr<c::RawSurfaceStorage>&>(client.SurfaceStorageIfInitialized())=storage;storage->ownerMode.fort=true;game->player.templateOwner=name=="other-owner"||name=="owner-fix"||name=="names-throw"||name=="types-shrink"||name=="types-grow"?2:1;game->player.playerKnown=0;
    auto templates=std::make_shared<c::CampaignTemplateStorage>();Install(*templates,1,name=="short6"?6U:name=="short27"?27U:28U,name!="flag-zero");Install(*templates,2,28,true);if(name=="manager-zero"||name=="manager-repair"||name=="manager-throw")Put(templates->Headers(),20,0);const auto before=Technology(*templates);
    std::string trace,fullTrace,error;std::optional<std::string> detail;storage->BindDisplayDiagnostics(detail,[&](auto expression,auto file,auto line){fullTrace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(line==0x24a||line==0x24b||line==0x1fc||line==0x24)trace+=std::string(expression)+":"+std::string(file)+":"+std::to_string(line)+";";if(line==0x24a&&name=="manager-repair")templates->Borrow(1,2);if(line==0x24a&&name=="manager-throw")throw std::runtime_error("observer manager failure");if(line==0x24b){if(name=="owner-fix")game->player.templateOwner=1;if(name=="names-throw")throw std::runtime_error("observer names failure");if(name=="types-shrink")storage->types.resize(1);if(name=="types-grow")storage->types.resize(5);}});
    std::array<std::uint8_t,87> settings{};std::array<std::uint32_t,256> restrictions{};o::FortMissionSaveHooks mission;c::EditorFiles files(root/"elecpj/out/e1745-files",{root/"originals",root/"originalCD"});try{c::SnapshotNativeFort(client,templates,settings,restrictions,mission,files,1);}catch(const std::exception& ex){error=ex.what();}catch(...){error="other";}
    const auto after=Technology(*templates);const bool completed=after.section && (after.manager!=before.manager||after.section!=before.section||after.generation!=before.generation);std::cout<<"case\t"<<name<<'\t'<<!completed<<'\t'<<Hex(trace)<<'\t'<<game->player.templateOwner<<'\t'<<storage->types.size()<<'\n';
    try{const auto names=o::FortTemplate::SectionNames();const auto& fort=templates->Template(1);for(unsigned index=0;index<names.size();++index)if(names[index]=="TypeNames")std::cout<<"names\t1\t"<<Hex(fort.sections[index])<<'\n';const auto& state=templates->State(1);std::cout<<"state\t1\t"<<state.position<<'\t'<<state.end<<'\t'<<Hex(state.bytes)<<'\n';}catch(...){std::cout<<"names\t0\t-\nstate\t0\t0\t0\t-\n";}
    std::cout<<"outer\t"<<Hex(error)<<'\t'<<Hex(fullTrace)<<'\t'<<completed<<'\n'; // 전체 완료를 주장하지 않고 TypeNames 복귀만 구별하는 후단 생성 증거다.
}
}
// World/화면/음향을 실행하지 않고 실제 Native 저장의 접두만 관측한다.
int main() { try{for(const auto name:{"normal","flag-zero","short6","short27","count-zero","count256","nul-name","high-name","other-owner","owner-fix","names-throw","types-shrink","types-grow","manager-zero","manager-repair","manager-throw"})Run(name);return 0;}catch(const std::exception& error){std::cerr<<error.what()<<'\n';return 1;} }
