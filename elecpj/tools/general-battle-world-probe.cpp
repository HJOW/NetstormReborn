// 수정 없는 CPP 일반 Session 생성자의 현재 Client/전체 공개 BYTE와 실패/반납을 관측한다. Run/게임 창/소켓/저장은 호출하지 않는다.
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientSubscriberGlobals.h"
#include "client/ClientCoreDataGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientPlayerRuntime.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientRandomGlobals.h"
#include "client/ClientSpGlobals.h"
#include "client/RawCampaignSession.h"
#include "client/Sound.h"
#include <iostream>
#include <iomanip>
#include <sstream>

namespace { // 각 사례의 실제 Client/Session과 명시 외부 효과만 독립적으로 소유한다.
using namespace netstorm::client;using namespace netstorm::o; // 실제 공개 생성자/장기 소유자의 짧은 이름이다.
// JSON 문자열을 UTF-8 그대로 보호하며 제어 BYTE만 이스케이프한다.
std::string Quote(std::string_view value){std::ostringstream out;out<<'"';for(unsigned char byte:value){if(byte=='"'||byte=='\\')out<<'\\'<<char(byte);else if(byte<32)out<<"\\u"<<std::hex<<std::setw(4)<<std::setfill('0')<<unsigned(byte);else out<<char(byte);}out<<'"';return out.str();}
// padding/미사용 칸도 같은 원문 BYTE 순서로 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();}
// 호스트 포인터 수치를 노출하지 않고 실제 현재 Core의 alias/폭만 기록한다.
std::string CoreTag(Client& client){const auto current=client.CoreDataGlobals()->Current(),players=client.PlayerRecords()->Records(),cached=client.CoreDataGlobals()->Cached();if(!current.data())return "null";if(current.data()==cached.data())return "cache";const auto at=reinterpret_cast<std::uintptr_t>(current.data()),base=reinterpret_cast<std::uintptr_t>(players.data());return at>=base&&at-base<players.size()?"player:"+std::to_string(at-base):"foreign";}
// 같은 실제 Client의 공개 관측 전체와 소유 대여/생성을 기록한다.
std::string Snapshot(Client& client,RawSurfaceStorage& surface,CampaignTemplateStorage& templates,ClientSpGlobals& sp){
    const auto g=client.GameplayGlobals();auto& local=*client.LocalStateGlobals();auto& core=*client.CoreDataGlobals();auto& random=*client.RandomGlobals();auto& blocks=local.Blocks();std::ostringstream out;
    out<<"{\"state\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(blocks.data()),sizeof(blocks)}))<<",\"players\":"<<Quote(Hex(client.PlayerRecords()->Records()))<<",\"alliances\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(client.PlayerRecords()->Alliances().data()),324}))<<",\"handle\":"<<Quote(Hex(client.SubscriberGlobals()->Handle()))<<",\"headers\":"<<Quote(Hex(templates.Headers()))<<",\"coreTag\":"<<Quote(CoreTag(client))<<",\"core\":"<<Quote(Hex(core.Current()))<<",\"records\":"<<Quote(Hex(core.Records()))<<",\"cache\":"<<Quote(Hex(core.Cached()))<<",\"active\":"<<core.Active()<<",\"random\":["<<random.CrtState()<<','<<random.Game().State()<<','<<random.GameMode()<<','<<random.FortCoreSeed()<<"],\"mode\":["<<surface.ownerMode.fort<<','<<surface.ownerMode.battle<<','<<surface.ownerMode.challenge<<','<<surface.links.battle<<','<<surface.links.mission<<','<<g->world.editor<<','<<g->world.missionPost<<','<<g->Server()<<','<<g->Boss()<<','<<g->player.playerKnown<<','<<g->player.battleOwner<<','<<g->player.templateOwner<<"],\"pool\":["<<surface.pool.Capacity()<<','<<surface.pool.FreeCount()<<"],\"generation\":"<<surface.Generation()<<",\"borrowed\":["<<surface.Borrowed()<<','<<g->Borrowed()<<"],\"sp\":[";
    for(unsigned owner=0;owner<9;++owner){if(owner)out<<',';out<<sp.Store().Get(owner);}out<<"]}";return out.str(); // 아홉 SP는 실제 분산 저장소에서 읽은 DWORD이며 새 금액/성공값을 만들지 않는다.
}
// 같은 실제 자산은 읽기만 공유하고 사례마다 새 Client와 실제 할당/전역을 만든다.
void Run(unsigned id,const std::filesystem::path& root,const GameAssets& assets,const BaseFileSystem& files){
    ClientOptions options;options.gameDirectory=root;options.noAudio=true;options.forceModsOff=true;Client client(std::move(options));InitializeClientPlayerRecords(client);
    const auto game=client.GameplayGlobals();game->world.editor=0;game->world.missionPost=false;const std::uint32_t meta=0;client.CoreDataGlobals()->Select(game->player,meta,1,1);client.SubscriberGlobals()->Handle().fill(0x55);
    auto surface=MakeRawSurfaceStorage(assets,game->Authority(),game->GameAux());surface->ownerMode={false,true,false};surface->links.battle=true;surface->links.mission=false;auto& current=client.LocalStateGlobals()->State().current;current[0]=7;
    auto sp=std::make_shared<ClientSpGlobals>(client.RandomGlobals(),[]{return 1700000000;});sp->Store().Initialize();client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);
    SoundList names(OriginalEdition::Patch1078);names.Initialize();auto request=std::make_shared<GeneralBattleStartRequest>();request->handle="General";std::array<std::uint8_t,10> foreign{};foreign.fill(0xa2);std::vector<std::string> events;
    RawCampaignSessionServices s;s.installMode=CampaignInstallMode::GeneralBattle;s.adoptPreparedWorld=true;s.adoptInitializedPlayers=true;s.generalBattleStart=request;s.localLogin.emplace();s.missionFortFileSelect=[&](auto)->MissionFortFileSelection{events.emplace_back("file");throw std::logic_error("생성 중 파일 선택");};
    s.gameplayGlobals=game;s.subscriberGlobals=client.SubscriberGlobals();s.playerRecords=client.PlayerRecords();s.coreDataGlobals=client.CoreDataGlobals();s.localStateGlobals=client.LocalStateGlobals();s.randomGlobals=client.RandomGlobals();s.spGlobals=sp;s.processKernel=&client.GetKernel();s.surfaceStorage=surface;s.templateStorage=std::make_shared<CampaignTemplateStorage>();s.soundNames=&names;s.fortBadges=client.FortBadges();s.fortTypeConversion=client.FortTypeConversion();s.missionOptions=std::make_shared<std::array<std::uint8_t,87>>();s.missionRestrictions=std::make_shared<std::array<std::uint32_t,256>>();s.unixSeconds=[&]{events.emplace_back("unix");return 1700000000;};
    s.sound.wallSeconds=[&]{events.emplace_back("wall");return 100.25;};s.production.allocationBytes=[&](auto bytes){events.push_back("production:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{0xa5});};s.ai.allocationBytes=[&](auto bytes){events.push_back("ai:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{0xa6});};
    s.sound.playLoopAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 반복 소리");};s.sound.playOnceAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 위치 소리");};s.sound.play=[](auto...)->SoundHandle{throw std::logic_error("미선택 소리 재생");};s.sound.stop=[](SoundHandle){throw std::logic_error("미선택 소리 정지");};s.sound.isPlaying=[](SoundHandle)->std::uint32_t{throw std::logic_error("미선택 소리 상태");}; // 선택하지 않은 음향을 성공 반환값으로 채우지 않는다.
    switch(id){case 0:break;case 1:request->handle=std::string(63,'A');break;case 2:request->reconnect=true;current[33]=1;request->handle.clear();break;case 3:request->reconnect=true;current[33]=0x80000000;request->handle="\xc1\xe9";break;case 4:current[0]=6;break;case 5:surface->ownerMode.fort=true;break;case 6:surface->ownerMode.challenge=true;break;case 7:surface->links.mission=true;break;case 8:game->world.missionPost=true;break;case 9:game->world.editor=1;break;case 10:s.missionFortFileSelect={};break;case 11:request->handle.clear();break;case 12:request->handle=std::string(64,'A');break;case 13:request->handle=std::string("a\0b",3);break;case 14:request->reconnect=true;break;case 15:current[33]=1;break;case 16:client.CoreDataGlobals()->Current()=client.CoreDataGlobals()->Cached();break;case 17:s.soundNames=nullptr;break;case 18:s.adoptInitializedPlayers=false;break;case 19:client.CoreDataGlobals()->Current()=client.CoreDataGlobals()->Current().first(9);break;case 20:client.CoreDataGlobals()->Current()={};break;case 21:s.missionFortImage=std::make_shared<const std::vector<std::uint8_t>>(1,0x42);break;case 22:request->reconnect=true;current[33]=1;request->handle="Replay";break;case 23:client.CoreDataGlobals()->Current()=foreign;break;default:throw std::logic_error("일반 생성자 사례 번호");} // 명시 입력만 바꾸며 실제 생성자/부분 실패 몸체는 수정하지 않는다.
    const auto input=Snapshot(client,*surface,*s.templateStorage,*sp),name=Hex({reinterpret_cast<const std::uint8_t*>(request->handle.data()),request->handle.size()});auto templates=s.templateStorage;std::string error="none",created="null";
    try{RawCampaignSession session(assets,files,{},"",std::move(s));created=Snapshot(client,*surface,*templates,*sp);}catch(const std::invalid_argument&){error="argument";}catch(const std::out_of_range&){error="range";}catch(const std::logic_error&){error="logic";}catch(const std::exception& failure){error=failure.what();}
    std::cout<<"{\"id\":"<<id<<",\"name\":"<<Quote(name)<<",\"reconnect\":"<<(request->reconnect?"true":"false")<<",\"input\":"<<input<<",\"created\":"<<created<<",\"result\":"<<Snapshot(client,*surface,*templates,*sp)<<",\"error\":"<<Quote(error)<<",\"events\":[";for(std::size_t i=0;i<events.size();++i){if(i)std::cout<<',';std::cout<<Quote(events[i]);}std::cout<<"]}\n"; // 성공 순간과 실제 소멸/실패 뒤를 각각 보존한다.
}
}
// 원본 자산의 명시 루트를 읽기 전용으로 공유한다. Client::Run과 제품 실행 파일은 호출하지 않는다.
int main(int argc,char** argv){try{if(argc!=2)throw std::logic_error("원본 읽기 루트 필요");const std::filesystem::path root=argv[1];BaseFileSystem files(root);files.RegisterArchive(root/"netstorm.tarc");GameAssets assets(files,OriginalEdition::Patch1078);for(unsigned id=0;id<24;++id)Run(id,root,assets,files);}catch(const std::exception& error){std::cerr<<error.what();return 1;}return 0;}
