// 실제 CPP Session::WriteReconnect의 파일 요청·전역/SP 진단과 부분 실패를 관측한다. Run/게임 창/OS 파일 쓰기는 호출하지 않는다.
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


    s.connectionRegistry=client.ConnectionGlobals();auto session=std::make_shared<RawCampaignSession>(assets,files,FortTemplate{},"",std::move(s));auto& o=*session->impl_;auto& local=*o.localStateGlobals;auto& patch=o.priestState.regen.patch;
    std::array<std::uint8_t,256> fort;fort.fill(0xa5);std::copy_n("First",6,fort.begin());o.handle.fill(0x55);std::copy_n("jgreer",7,o.handle.begin());std::fill(local.PreviousHandle().begin(),local.PreviousHandle().end(),std::uint8_t{0x88});local.RestoreOwner()=0xdeadbeef;local.RestoreSubscriber()=0xabcdef01;local.LoginEnd()=71.25;o.globals.mySubscriber=0xf1234567;o.playerState.playerKnown=1;o.playerState.battleOwner=2;o.gunState.checking=false;patch.remaining=1;patch.Sample()=5;o.gameplayGlobals->PatchDiagnostic()=77;
    for(unsigned player=1;player<9;++player)for(const auto [at,width]:std::array<std::pair<unsigned,unsigned>,5>{{{12,30},{0x2c,4},{0x30,30},{0x58,4},{0x6c,10}}})for(unsigned byte=0;byte<width;++byte)o.players[player*180+at+byte]=static_cast<std::uint8_t>((player*180+at+byte)*29+7); // 실제 직렬화 필드만 명시하고 Session의 AI/Deck 등 구성된 자식 토큰은 보존한다.
    const auto put=[&](unsigned owner,unsigned at,std::uint32_t value){for(unsigned byte=0;byte<4;++byte)o.players[owner*180+at+byte]=static_cast<std::uint8_t>(value>>(byte*8));}; // 실제 원문 레코드의 네BYTE만 변경한다.
    for(unsigned player=1;player<9;++player)put(player,0x50,player==2?8U:0U); // 정상 입력은 한 서버만 보유하며 다른 Player 필드는 그대로다.
    o.gameplayGlobals->GameAux()->SpellCount()=0x87654321;local.SourceType()=0x11223344;local.GameTicks()=0xfedcba98;
    double wall=101.75;float money=123.75f;unsigned failWrite=0;bool openFailure=false,closeFailure=false,assertFailure=false;
    switch(id){
    case 0:break;case 1:o.globals.missionPost=true;break;case 2:o.playerState.playerKnown=0;break;
    case 3:o.gunState.checking=true;fort[2]='.';break;case 4:o.gunState.checking=true;put(1,0x50,8);break;
    case 5:fort.fill('A');break;case 6:o.handle.fill('H');break;case 7:wall=-1.75;money=-1.25f;break;
    case 8:wall=4294967305.75;money=9223372036854775808.0f;break;case 9:wall=std::numeric_limits<double>::quiet_NaN();money=std::numeric_limits<float>::infinity();break;
    case 10:patch.remaining=2;sp->Store().TrackingOffsetCurrent()+=3;money=8000.5f;break;case 11:patch.remaining=0;sp->Store().TrackingOffsetCurrent()+=3;break;
    case 12:failWrite=1;break;case 13:failWrite=3;break;case 14:failWrite=17;break;case 15:failWrite=65;break;
    case 16:openFailure=true;break;case 17:closeFailure=true;break;case 18:failWrite=17;closeFailure=true;break;
    case 19:o.gunState.checking=true;fort[2]='.';assertFailure=true;break;case 20:o.gunState.checking=true;put(1,0x50,8);assertFailure=true;break;
    case 21:o.gunState.checking=true;fort[2]='.';break;case 22:break;case 23:break;case 24:break;case 25:break;
    case 26:wall=-9223372036854775808.0;money=std::numeric_limits<float>::quiet_NaN();local.LoginEnd()=std::numeric_limits<double>::quiet_NaN();break;
    case 27:break;case 28:break;case 29:break;case 30:break;case 31:money=7000.0f;break;
    default:throw std::logic_error("저장 writer 관측 사례 범위");
    } // 실제 본문을 수정하지 않고 명시 입력·선택 실패만 바꾼다.
    sp->Store().Set(2,std::bit_cast<std::uint32_t>(money));client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);unsigned writes=0,fortCalls=0;std::vector<std::uint8_t> file;
    SavedStateWriteHooks hooks;hooks.currentFort=[&]()->std::span<const std::uint8_t>{events.push_back("fort");++fortCalls;if(id==30)throw std::runtime_error("hook:fort");if(id==21&&fortCalls==2){fort.fill(0xa5);std::copy_n("Second",7,fort.begin());}return fort;};
    hooks.open=[&](auto mode,auto create){events.push_back("open:"+std::to_string(mode)+":"+std::to_string(create));if(openFailure)throw std::runtime_error("hook:open");};
    hooks.write=[&](auto bytes,auto offset){++writes;events.push_back("write:"+std::to_string(writes)+":"+std::to_string(offset)+":"+Hex(bytes));if(writes==failWrite)throw std::runtime_error("hook:write");file.insert(file.end(),bytes.begin(),bytes.end());if(id==22&&writes==2){o.playerState.battleOwner=3;o.globals.mySubscriber=0x33334444;o.handle.fill(0x66);std::copy_n("Changed",8,o.handle.begin());}if(id==23&&writes==10){put(1,0x50,8);o.gunState.checking=true;}if(id==23&&writes==62){local.SourceType()=77;local.GameTicks()=88;local.LoginEnd()=0.0;}};
    hooks.close=[&]{events.push_back("close");if(closeFailure)throw std::runtime_error("hook:close");};hooks.wallSeconds=[&]{events.push_back("wall");if(id==29)throw std::runtime_error("hook:wall");return wall;};hooks.assertion=[&](auto expression,auto line){events.push_back("assert:"+std::string(expression)+":"+std::to_string(line));if(assertFailure)throw std::runtime_error("hook:assert");};
    hooks.observationBegin=[&]{events.push_back("observe:begin");if(id==24)throw std::runtime_error("hook:observeBegin");if(id==25)o.globals.missionPost=true;};hooks.observationEnd=[&](bool returned){events.push_back(returned?"observe:end:1":"observe:end:0");if(id==24)throw std::runtime_error("hook:observeEnd");};
    if(id==27)hooks.write={};if(id==28)hooks.close={};
    // 같은 공개 Client 물리와 Writer 출력 전역/표본·전체 요청 파일을 모두 기록한다. 포인터 주소는 쓰지 않는다.
    const auto snapshot=[&]{auto base=Snapshot(client,*surface,*o.templateStorage,*sp);base.pop_back();const auto bits=std::bit_cast<std::uint64_t>(local.LoginEnd()),wallBits=std::bit_cast<std::uint64_t>(wall);std::ostringstream out;out<<base<<",\"restore\":["<<local.RestoreOwner()<<','<<local.RestoreSubscriber()<<"],\"previous\":"<<Quote(Hex(local.PreviousHandle()))<<",\"fort\":"<<Quote(Hex(fort))<<",\"sample\":["<<patch.Sample()<<','<<o.gameplayGlobals->PatchDiagnostic()<<','<<patch.remaining<<','<<sp->Store().Offset()<<','<<sp->Store().TrackingOffsetCurrent()<<"],\"checking\":"<<o.gunState.checking<<",\"loginBits\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(&bits),8}))<<",\"wallBits\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(&wallBits),8}))<<",\"tail\":["<<o.gameplayGlobals->GameAux()->SpellCount()<<','<<local.SourceType()<<','<<local.GameTicks()<<"],\"subscriber\":"<<o.globals.mySubscriber<<",\"writes\":"<<writes<<",\"fortCalls\":"<<fortCalls<<",\"file\":"<<Quote(Hex(file))<<'}';return out.str();};
    events.clear();const auto input=snapshot();std::string error="none";
    try{o.WriteReconnect(hooks);}catch(const std::out_of_range&){error="range";}catch(const std::invalid_argument&){error="argument";}catch(const std::logic_error&){error="logic";}catch(const std::exception& failure){error=failure.what();}
    std::cout<<"{\"id\":"<<id<<",\"input\":"<<input<<",\"result\":"<<snapshot()<<",\"error\":"<<Quote(error)<<",\"events\":[";for(std::size_t i=0;i<events.size();++i){if(i)std::cout<<',';std::cout<<Quote(events[i]);}std::cout<<"]}\n"; // 부분 파일도 성공 이미지로 바꾸거나 생략하지 않는다.
    session.reset();
}
}
// 원본 자산은 읽기만 공유한다. 실제 Session 저장 writer의 외부 File 요청만 관측한다.
int main(int argc,char** argv){try{if(argc!=2)throw std::logic_error("원본 읽기 루트 필요");const std::filesystem::path root=argv[1];BaseFileSystem files(root);files.RegisterArchive(root/"netstorm.tarc");GameAssets assets(files,OriginalEdition::Patch1078);for(unsigned id=0;id<32;++id)Run(id,root,assets,files);}catch(const std::exception& error){std::cerr<<error.what();return 1;}return 0;}
