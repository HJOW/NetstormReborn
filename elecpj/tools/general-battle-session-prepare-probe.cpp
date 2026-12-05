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
#include "client/RawCampaignSession.cpp"
#include "client/ClientConnectionGlobals.h"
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
    ClientOptions options;options.gameDirectory=root;options.noAudio=true;options.forceModsOff=true;auto clientOwner=std::make_shared<Client>(std::move(options));auto& client=*clientOwner;InitializeClientPlayerRecords(client);
    const auto game=client.GameplayGlobals();game->world.editor=0;game->world.missionPost=false;const std::uint32_t meta=0;client.CoreDataGlobals()->Select(game->player,meta,1,1);client.SubscriberGlobals()->Handle().fill(0x55);
    auto surface=MakeRawSurfaceStorage(assets,game->Authority(),game->GameAux());surface->ownerMode={false,true,false};surface->links.battle=true;surface->links.mission=false;auto& current=client.LocalStateGlobals()->State().current;current[0]=7;
    auto sp=std::make_shared<ClientSpGlobals>(client.RandomGlobals(),[]{return 1700000000;});sp->Store().Initialize();for(unsigned owner=0;owner<9;++owner)sp->Store().Set(owner,101U+owner*17U); // 미사용 확보 BYTE를 관측 입력으로 쓰지 않고 아홉 실제 SP 값을 명시한다.
    client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);
    SoundList names(OriginalEdition::Patch1078);names.Initialize();auto request=std::make_shared<GeneralBattleStartRequest>();request->handle="General";std::array<std::uint8_t,10> foreign{};foreign.fill(0xa2);std::vector<std::string> events;
    RawCampaignSessionServices s;s.installMode=CampaignInstallMode::GeneralBattle;s.adoptPreparedWorld=true;s.adoptInitializedPlayers=true;s.generalBattleStart=request;s.localLogin.emplace();s.missionFortFileSelect=[&](auto)->MissionFortFileSelection{events.emplace_back("file");throw std::logic_error("생성 중 파일 선택");};
    s.gameplayGlobals=game;s.subscriberGlobals=client.SubscriberGlobals();s.playerRecords=client.PlayerRecords();s.coreDataGlobals=client.CoreDataGlobals();s.localStateGlobals=client.LocalStateGlobals();s.randomGlobals=client.RandomGlobals();s.spGlobals=sp;s.processKernel=&client.GetKernel();s.surfaceStorage=surface;s.templateStorage=std::make_shared<CampaignTemplateStorage>();s.soundNames=&names;s.fortBadges=client.FortBadges();s.fortTypeConversion=client.FortTypeConversion();s.missionOptions=std::make_shared<std::array<std::uint8_t,87>>();s.missionRestrictions=std::make_shared<std::array<std::uint32_t,256>>();s.unixSeconds=[&]{events.emplace_back("unix");return 1700000000;};
    s.sound.wallSeconds=[&]{events.emplace_back("wall");return 100.25;};s.production.allocationBytes=[&](auto bytes){events.push_back("production:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{0xa5});};s.ai.allocationBytes=[&](auto bytes){events.push_back("ai:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{0xa6});};
    s.sound.playLoopAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 반복 소리");};s.sound.playOnceAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 위치 소리");};s.sound.play=[](auto...)->SoundHandle{throw std::logic_error("미선택 소리 재생");};s.sound.stop=[](SoundHandle){throw std::logic_error("미선택 소리 정지");};s.sound.isPlaying=[](SoundHandle)->std::uint32_t{throw std::logic_error("미선택 소리 상태");}; // 선택하지 않은 음향을 성공 반환값으로 채우지 않는다.

    request->starting=LocalMissionStartingSnapshot{};
    const auto event=[&](std::string name){events.push_back(name);const std::array<std::string,6> failures{"renderer","ui:2","wall","clear64","clear128","progress:5:0"};if(id>=9&&id<=14&&name==failures[id-9])throw std::runtime_error("hook:"+name);if(id==15&&name=="palette")throw std::runtime_error("hook:palette");};
    auto& effects=*s.localLogin;effects.configInt=[&](auto name,auto fallback){event("config:"+std::string(name));return fallback;};effects.initializeRenderer=[&]{event("renderer");};effects.uiMode=[&](auto value){event("ui:"+std::to_string(value));};effects.wallSeconds=[&]{event("wall");return 100.25;};effects.progress=[&](auto kind,auto value){event("progress:"+std::to_string(static_cast<unsigned>(kind))+":"+std::to_string(value));};effects.battlePalette=[&]{event("palette");};s.ai.participation.clearChat=[&](auto mask){event("clear"+std::to_string(mask));};s.connectionRegistry=client.ConnectionGlobals();
    auto session=std::make_shared<RawCampaignSession>(assets,files,FortTemplate{},"",std::move(s));auto& impl=*session->impl_;impl.globals.mySubscriber=1;impl.core.processState.Server()=false;impl.assetState.Boss()=false;auto& local=*impl.localStateGlobals;local.Simulconnect()=false;local.SavedGame()=false;local.State().next[32]=77;local.State().immediate[32]=88;client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);
    PacketDispatchHooks hooks;hooks.now=[]()->std::uint32_t{throw std::logic_error("미선택 시각");};hooks.record=[](auto&,auto,auto){throw std::logic_error("미선택 기록");};hooks.terminate=[](auto&){throw std::logic_error("미선택 종료");};hooks.close=[](auto&){};hooks.release=[](auto&){};
    auto registry=id==6?std::make_shared<RawConnectionRegistry>():impl.services.connectionRegistry;
    auto transport=CompositeMissionTransport::Create(CompositeTransportRole::InternalMission,impl.players,impl.core.processState.Server(),hooks,registry,clientOwner);
    // 실제 전체 Session과 같은 Client를 보유한 대여만 사용한다. 명목 토큰/OS 소켓/프레임은 만들지 않는다.
    const auto snapshot=[&]{auto value=Snapshot(client,*surface,*impl.templateStorage,*sp);value.pop_back();std::ostringstream out;out<<std::boolalpha<<value<<",\"loaded\":"<<impl.loaded<<",\"login\":"<<bool(impl.login)<<",\"modules\":["<<bool(impl.building)<<','<<bool(impl.motion)<<','<<bool(impl.carrierDrop)<<','<<bool(impl.priestPrayer)<<','<<bool(impl.buildingMover)<<','<<bool(impl.cursor)<<"],\"ready\":"<<session->LocalConnectionReady()<<",\"shared\":"<<(session->SharedConnectionTransport()==transport)<<",\"callbacks\":"<<session->ConnectionCallbackActive()<<",\"consumed\":"<<request->consumed<<",\"activityEnd\":"<<local.ActivityEnd()<<",\"registered\":";std::string registrations;for(unsigned type=1;type<=137;++type){const auto& r=transport->Dispatch().Registration(type);registrations.push_back((r.receive||r.directReceive||r.canonicalReceive)?'1':'0');}out<<Quote(registrations)<<'}';return out.str();};
    events.clear();const auto input=snapshot();std::string error="none";
    try{
        if(id==4)session->BindConnectionTransport({},session);
        else if(id==5)session->BindConnectionTransport(transport,{});
        else if(id==7){session->PrepareLocalConnectionForState();}
        else {session->BindConnectionTransport(transport,session);if(id==3)session->BindConnectionTransport(transport,session);if(id==2)session->DetachConnectionTransport();if(id==1||id==8||id>=9)session->PrepareLocalConnectionForState();if(id==8)session->BindConnectionTransport(transport,session);if(id==16)session->PrepareLocalConnectionForState();if(id==17)session->DetachConnectionTransport();}
    }catch(const std::invalid_argument&){error="argument";}catch(const std::out_of_range&){error="range";}catch(const std::logic_error&){error="logic";}catch(const std::exception& failure){error=failure.what();}
    std::cout<<"{\"id\":"<<id<<",\"input\":"<<input<<",\"result\":"<<snapshot()<<",\"error\":"<<Quote(error)<<",\"events\":[";for(std::size_t i=0;i<events.size();++i){if(i)std::cout<<',';std::cout<<Quote(events[i]);}std::cout<<"]}\n";
    session->DetachConnectionTransport();session.reset();transport.reset(); // 실제 등록 대여를 전체 Client/Pool보다 먼저 반납한다.
}
}
// 읽기 전용 실제 자산과 공개 API만 실행하며 게임/별도 창을 만들지 않는다.
int main(int argc,char** argv){try{if(argc!=2)throw std::logic_error("원본 읽기 루트 필요");const std::filesystem::path root=argv[1];BaseFileSystem files(root);files.RegisterArchive(root/"netstorm.tarc");GameAssets assets(files,OriginalEdition::Patch1078);for(unsigned id=0;id<18;++id)Run(id,root,assets,files);}catch(const std::exception& error){std::cerr<<error.what();return 1;}return 0;}
