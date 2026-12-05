// 실제 Session의 BuildBattleIsland를 수정 없이 호출하고 전체 지형/공간/Graph를 관측한다. 공개 전용 임시 헤더는 접근 지정자만 바꾸며 제품 파일/몸체는 그대로다.
#include "client/RawCampaignSession.cpp"
#include "client/ClientMain.h"
#include "client/ClientPlayerRuntime.h"
#include "client/ClientConnectionGlobals.h"
#include "o/PacketRegistrationTable.h"
#include <iostream>
#include <iomanip>
#include <sstream>
namespace { // 각 사례의 실제 Client/Session과 명시 외부 효과만 독립적으로 소유한다.
using namespace netstorm::client;using namespace netstorm::o; // 실제 공개 생성자/장기 소유자의 짧은 이름이다.
// JSON 문자열을 UTF-8 그대로 보호하며 제어 BYTE만 이스케이프한다.
std::string Quote(std::string_view value){std::ostringstream out;out<<'"';for(unsigned char byte:value){if(byte=='"'||byte=='\\')out<<'\\'<<char(byte);else if(byte<32)out<<"\\u"<<std::hex<<std::setw(4)<<std::setfill('0')<<unsigned(byte);else out<<char(byte);}out<<'"';return out.str();}
// padding/미사용 칸도 같은 원문 BYTE 순서로 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes){std::ostringstream out;out<<std::hex<<std::setfill('0');for(auto byte:bytes)out<<std::setw(2)<<unsigned(byte);return out.str();}

// 같은 실제 World/Login의 전체 공개 BYTE와 남은 Zone 소유권을 기록한다.
std::string Tail(RawCampaignSession::Impl& s,RawCampaignSession::Impl::Login& login,const std::vector<std::uint32_t>& issued){
    auto& local=*s.localStateGlobals;auto& blocks=local.Blocks();auto& core=*s.coreDataGlobals;auto& clock=local.ClockSamples();const auto sync=local.ClockSynchronization();auto& aux=*s.gameplayGlobals->GameAux();const auto request=s.services.generalBattleStart;std::ostringstream out;out<<std::boolalpha;
    out<<"{\"state\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(blocks.data()),sizeof(blocks)}))<<",\"players\":"<<Quote(Hex(s.players))<<",\"alliances\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(s.playerRecords->Alliances().data()),324}))<<",\"handle\":"<<Quote(Hex(s.handle))<<",\"core\":"<<Quote(Hex(core.Current()))<<",\"coreRecords\":"<<Quote(Hex(core.Records()))<<",\"coreCache\":"<<Quote(Hex(core.Cached()))<<",\"known\":"<<s.playerState.playerKnown<<",\"owner\":"<<s.playerState.battleOwner<<",\"templateOwner\":"<<s.playerState.templateOwner<<",\"server\":"<<s.core.processState.Server()<<",\"boss\":"<<s.assetState.Boss()<<",\"saved\":"<<local.SavedGame()<<",\"activityEnd\":"<<local.ActivityEnd()<<",\"captureEnd\":"<<local.CaptureEnd()<<",\"zone\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(local.ZoneWords().data()),8}))<<",\"active\":["<<s.connectionActivityGlobals->ActiveStamp()<<','<<s.connectionActivityGlobals->ActiveZoneWord()<<"],\"random\":["<<s.services.randomGlobals->CrtState()<<','<<s.services.randomGlobals->Game().State()<<"],\"density\":["<<aux.ArchipelagoMinimum()<<','<<aux.ArchipelagoMaximum()<<','<<aux.ArchipelagoPercent()<<"],\"options\":"<<Quote(Hex(s.battleOptions))<<",\"clock\":["<<sync.connection<<','<<sync.replyMode<<','<<clock.latencyMilliseconds<<','<<clock.sent<<','<<clock.received<<','<<clock.next<<"],\"samples\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(clock.samples.data()),2240}))<<",\"registered5\":"<<bool(login.transport.dispatch->Registration(5).receive||login.transport.dispatch->Registration(5).directReceive)<<",\"ui\":"<<login.uiMode<<",\"request\":{\"consumed\":"<<request->consumed<<",\"storedZone\":"<<request->storedZone<<",\"zoneToken\":"<<request->zoneToken<<",\"zone\":"<<Quote(Hex(request->zone))<<",\"starting\":";
    if(request->starting)out<<"{\"zonePending\":"<<request->starting->zonePending<<",\"gameTicks\":"<<request->starting->gameTicks<<",\"sourceType\":"<<request->starting->sourceType<<'}';else out<<"null";
    out<<"},\"copies\":[";for(std::size_t i=0;i<issued.size();++i){if(i)out<<',';out<<"{\"token\":"<<issued[i]<<",\"bytes\":";try{out<<Quote(Hex(*local.ZonePackets().Acquire(issued[i])));}catch(const std::out_of_range&){out<<"null";}out<<'}';}out<<"]}";return out.str(); // 전체 표본과 해제된 token도 생략하지 않는다.
}

// 호스트 포인터가 아닌 원문 little-endian DWORD만 읽는다.
std::uint32_t Number(std::span<const std::uint8_t> bytes,std::size_t at){std::uint32_t value{};for(unsigned i=0;i<4;++i)value|=std::uint32_t(bytes[at+i])<<(i*8);return value;} // 고정 물리의 인접 필드는 섞지 않는다.
// 같은 기록과 배열의 실제 BYTE를 추가 복사/수정 없이 조회한다.
template<class T> std::span<const std::uint8_t> Raw(const T& value){return {reinterpret_cast<const std::uint8_t*>(value.data()),value.size()*sizeof(value[0])};}
// Source의 실제 현재 Core alias를 값으로 기록하며 호스트 주소를 출력하지 않는다.
std::string Alias(RawCampaignSession::Impl& s){const auto current=s.coreDataGlobals->Current(),cached=s.coreDataGlobals->Cached();if(current.data()==cached.data())return "cache";const auto base=reinterpret_cast<std::uintptr_t>(s.players.data()),at=reinterpret_cast<std::uintptr_t>(current.data());return at>=base&&at-base<s.players.size()?"player:"+std::to_string(at-base):"foreign";}
// 원문 body가 변경한 실제 장부/heap/Template와 전체 기존 공개 전역을 기록한다. 미할당 Deck 조회로 새 할당을 만들지 않는다.
std::string BaseSnapshot(RawCampaignSession::Impl& s,RawCampaignSession::Impl::Login& login){
    auto base=Tail(s,login,{});base.pop_back();auto& pool=s.core.pool;auto& book=s.core.bookkeeping;std::ostringstream out;out<<std::boolalpha<<base;
    out<<",\"coreActive\":"<<s.coreDataGlobals->Active()<<",\"coreAlias\":"<<Quote(Alias(s))<<",\"headers\":"<<Quote(Hex(s.templateStorage->Headers()))<<",\"badges\":"<<Quote(Hex(s.services.fortBadges->Records()))<<",\"fortSeed\":"<<s.services.randomGlobals->FortCoreSeed()<<",\"fullDeck\":"<<s.fullDeck<<",\"depth\":"<<s.objectState.loadingDepth<<",\"patch\":"<<s.gameplayGlobals->PatchDiagnostic()<<",\"loaded\":"<<s.loaded;
    out<<",\"pool\":["<<pool.Capacity()<<','<<pool.FreeCount()<<','<<pool.PredictableCursor()<<','<<pool.FirstFree(false).value<<','<<pool.FirstFree(true).value<<','<<pool.Tail(false).value<<','<<pool.Tail(true).value<<"],\"slots\":[";bool first=true;
    for(std::uint32_t id=0;id<pool.Capacity();++id){const auto bytes=pool.Slot(Sid{static_cast<std::uint16_t>(id)});if(id>=5&&(bytes[11]&1U))continue;if(!first)out<<',';first=false;out<<"["<<id<<','<<Quote(Hex(bytes))<<"]";} // 예약 슬롯과 현재 비free 슬롯 전체50BYTE를 읽는다.
    out<<"],\"counts\":["<<Quote(Hex(Raw(book.LocalCounts())))<<','<<Quote(Hex(Raw(book.LocalSecondaryCounts())))<<','<<Quote(Hex(Raw(book.GlobalCounts())))<<"],\"book\":["<<book.TotalCost()<<','<<book.productionDirty<<','<<book.depth<<"],\"factories\":[";
    for(unsigned owner=0;owner<9;++owner){if(owner)out<<',';const auto& list=book.ownerFactories[owner];out<<"{\"count\":"<<list.Count()<<",\"capacity\":"<<list.Capacity()<<",\"bytes\":"<<Quote(Hex(Raw(list.Storage())))<<'}';} // inactive 꼬리도 실제 용량 전체로 보존한다.
    out<<"],\"decks\":[";for(unsigned owner=0;owner<9;++owner){if(owner)out<<',';const auto token=Number(s.players,owner*180U+0x68);out<<"{\"token\":"<<token<<",\"bytes\":"<<Quote(token?Hex(s.productionDeck->Bytes(token)):"")<<'}';} // Get은 호출하지 않으며 이미 소유한 블록만 읽는다.
    out<<"],\"globalLists\":[";bool listFirst=true;for(const auto* list:{&book.Providers(),&book.Factories()}){if(!listFirst)out<<',';listFirst=false;out<<"{\"count\":"<<list->Count()<<",\"capacity\":"<<list->Capacity()<<",\"bytes\":"<<Quote(Hex(Raw(list->Storage())))<<'}';} // 두 공용 목록의 비활성 꼬리도 같은 입력/결과에 보관한다.
    out<<"],\"bookFlags\":["<<book.suppressed<<','<<book.graphsEnabled<<','<<book.pendingPlacement<<','<<unsigned(book.localOwner)<<','<<unsigned(book.invalidGraph)<<"],\"mode\":["<<s.globals.editor<<','<<s.globals.missionPost<<','<<s.core.ownerMode.fort<<','<<s.core.ownerMode.battle<<','<<s.core.ownerMode.challenge<<','<<s.playerState.fortMode;
    const auto conversion=s.fortTypeConversion->Current();out<<"],\"conversion\":{\"token\":"<<conversion<<",\"bytes\":"<<Quote(conversion?Hex(s.fortTypeConversion->Bytes(conversion)):"")<<"},\"templates\":[";first=true;
    for(unsigned slot=0;slot<9;++slot){const auto token=Number(s.headers,slot*20);if(!token)continue;if(!first)out<<',';first=false;const auto name=s.templateStorage->Name(slot);const auto current=s.templateStorage->CurrentSection(slot);out<<"{\"slot\":"<<slot<<",\"manager\":"<<Quote(Hex(s.templateStorage->ManagerBytes(token)))<<",\"name\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(name.data()),name.size()}))<<",\"current\":"<<Quote(current)<<",\"order\":[";bool ordered=true;
        for(const auto& section:s.templateStorage->SectionOrder(slot)){if(!ordered)out<<',';ordered=false;out<<Quote(section);}out<<"],\"stream\":";if(current.empty())out<<"null";else{s.templateStorage->AccessSection(s.templateStorage->CurrentWriteStream(slot),[&](auto fields,const auto& memory){const auto data=Number(fields,0);out<<"{\"fields\":"<<Quote(Hex(fields))<<",\"bytes\":"<<Quote(data?Hex(memory.buffer(data)):"")<<'}';});}out<<'}'; // 같은 현재 노드/typed cursor의 관측만 하며 다른 섹션을 선택하지 않는다.
    }
    out<<"],\"serialization\":["<<s.templateStorage->SerializationVersion()<<','<<s.templateStorage->LoadingDepth()<<','<<s.templateStorage->OwnedImages()<<"],\"sp\":[";for(unsigned owner=0;owner<9;++owner){if(owner)out<<',';out<<s.sp.Get(owner);}out<<"]}";return out.str(); // 실제 분산 SP/같은 Client 공유 버전·깊이도 보존한다.
}
// 각 값은 실제 C++ 호출에 공급한 명시 입력이며 기대 결과를 합성하지 않는다.
struct Input{
    std::uint32_t slot{1}; // 실제 Reload/LocalFort에 전달하는 고정 슬롯이다.
    unsigned calls{1},core{}; // 같은 API 반복 수와 빈/10BYTE/seed/손상 Core 입력을 선택한다.
    unsigned known{1},mode{},change{}; // 현재 known·editor/post 모드와 제목 callback의 owner/파일 이름 변경 입력이다.
    unsigned full{},cacheHigh{},cacheCurrent{}; // FullDeck과 최소 병합 cache/현재 alias의 명시 입력이다.
    unsigned readOnly{1},corrupt{},empty{}; // 보호 정책·서명 손상·빈 파일의 reader 입력이다.
    std::string name{"TEST01.fort"},failure; // 현재 좁은 파일 이름과 선택 시 예외를 내는 장치다.
};
// 정상/빈 Core·최소/seed·실패/현재 owner·재읽기/문자 경계를 선택한다.
Input Select(unsigned id){if(id>=15)throw std::logic_error("전투 섬 사례 번호");return Input{};} // 실제 LocalFort 준비는 동일 입력이며 후속 섬 부모의 조건만 바꾼다.
// 같은 전체 Pool/공간/섬·Graph와 청크의 실제 물리를 생략하지 않는다. 원문 little-endian 배열을 그대로 관측한다.
std::string Snapshot(RawCampaignSession::Impl& s,RawCampaignSession::Impl::Login& login){
    auto base=BaseSnapshot(s,login);base.pop_back();std::ostringstream out;out<<std::boolalpha<<base<<",\"wholePool\":"<<Quote(Hex(s.core.pool.Bytes()))<<",\"spots\":"<<Quote(Hex(s.core.spots))<<",\"hashes\":[";
    for(int level=0;level<4;++level){if(level)out<<',';out<<Quote(Hex(Raw(s.core.hash.Entries(level))));} // 4단계 해시의 비활성 물리도 모두 보존한다.
    out<<"],\"islandBytes\":"<<Quote(Hex(s.islands->Bytes()))<<",\"chunks\":["<<s.chunks.Mode()<<','<<s.chunks.XLength()<<','<<s.chunks.YLength()<<','<<Quote(Hex(Raw(s.chunks.Entries())))<<"],\"graphRecords\":"<<Quote(Hex(Raw(s.core.graph.Records())))<<",\"graphStack\":"<<Quote(Hex(Raw(s.core.graph.FloodStack())))<<",\"redraw\":["<<s.worldRedraw<<','<<s.revision<<"],\"parents\":["<<bool(s.runtime)<<','<<bool(s.construction)<<','<<bool(s.normal)<<"]}";return out.str();
}
// 실제 Client/Session/Login은 하나의 전체 owner를 가지며 원본 자산을 읽기만 한다.
void Run(unsigned id,const std::filesystem::path& root,const GameAssets& assets,const BaseFileSystem& files){
    std::optional<std::string> displayDetail; // 실제 표시 진단 owner가 모든 World/Client보다 오래 살아 있다.
    ClientOptions options;options.gameDirectory=root;options.noAudio=true;options.forceModsOff=true;Client client(std::move(options));InitializeClientPlayerRecords(client);
    const auto game=client.GameplayGlobals();game->world.editor=0;game->world.missionPost=false;const std::uint32_t meta=0;client.CoreDataGlobals()->Select(game->player,meta,1,1);client.SubscriberGlobals()->Handle().fill(0x55);
    auto surface=MakeRawSurfaceStorage(assets,game->Authority(),game->GameAux());surface->ownerMode={false,true,false};surface->links.battle=true;surface->links.mission=false;auto& current=client.LocalStateGlobals()->State().current;current[0]=7;
    auto sp=std::make_shared<ClientSpGlobals>(client.RandomGlobals(),[]{return 1700000000;});sp->Store().Initialize();client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);
    SoundList names(OriginalEdition::Patch1078);names.Initialize();auto request=std::make_shared<GeneralBattleStartRequest>();request->handle="General";std::array<std::uint8_t,10> foreign{};foreign.fill(0xa2);std::vector<std::string> events;
    RawCampaignSessionServices s;s.installMode=CampaignInstallMode::GeneralBattle;s.adoptPreparedWorld=true;s.adoptInitializedPlayers=true;s.generalBattleStart=request;s.localLogin.emplace();s.missionFortFileSelect=[&](auto)->MissionFortFileSelection{events.emplace_back("file");throw std::logic_error("생성 중 파일 선택");};
    s.gameplayGlobals=game;s.subscriberGlobals=client.SubscriberGlobals();s.playerRecords=client.PlayerRecords();s.coreDataGlobals=client.CoreDataGlobals();s.localStateGlobals=client.LocalStateGlobals();s.randomGlobals=client.RandomGlobals();s.spGlobals=sp;s.processKernel=&client.GetKernel();s.surfaceStorage=surface;s.templateStorage=std::make_shared<CampaignTemplateStorage>();s.soundNames=&names;s.fortBadges=client.FortBadges();s.fortTypeConversion=client.FortTypeConversion();s.missionOptions=std::make_shared<std::array<std::uint8_t,87>>();(*s.missionOptions)[7]=1;s.missionRestrictions=std::make_shared<std::array<std::uint32_t,256>>();s.unixSeconds=[&]{events.emplace_back("unix");return 1700000000;};
    s.sound.wallSeconds=[&]{events.emplace_back("wall");return 0.0;};s.production.allocationBytes=[&](auto bytes){events.push_back("production:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{});};s.ai.allocationBytes=[&](auto bytes){events.push_back("ai:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{});};
    s.sound.playLoopAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 반복 소리");};s.sound.playOnceAt=[&](float x,float y,SoundHandle sound,std::uint32_t first,std::uint32_t second)->SoundHandle{std::ostringstream text;text<<"sound:"<<x<<':'<<y<<':'<<sound<<':'<<first<<':'<<second;events.push_back(text.str());return sound;};s.sound.play=[](auto...)->SoundHandle{throw std::logic_error("미선택 소리 재생");};s.sound.stop=[](SoundHandle){throw std::logic_error("미선택 소리 정지");};s.sound.isPlaying=[](SoundHandle)->std::uint32_t{throw std::logic_error("미선택 소리 상태");}; // 선택하지 않은 음향을 성공 반환값으로 채우지 않는다.


    const auto input=Select(id);RawCampaignSession::Impl* live=nullptr;unsigned selections{},rank{};
    const auto event=[&](const std::string& kind,const std::string& detail=""){events.push_back(kind+detail);if(input.failure==kind||input.failure==kind+detail)throw std::runtime_error("hook:"+input.failure);};
    s.missionFortFileSelect=[&](auto)->MissionFortFileSelection{const auto name=input.change==3&&selections?std::string("SECOND.fort"):input.name;++selections;event("file",":"+Hex({reinterpret_cast<const std::uint8_t*>(name.data()),name.size()}));return{name,[&]{event("read");if(input.empty)return std::vector<std::uint8_t>{};auto bytes=files.Read("d/TEST01.fort");if(input.corrupt&&!bytes.empty())bytes[0]^=1;return bytes;}};};
    s.missionFortLoad.readOnly=[&](auto){event("readOnly");return input.readOnly!=0;};s.missionFortLoad.wrongName=[&]{event("wrong");};s.missionFortLoad.rejectFile=[&](auto){event("reject");throw std::runtime_error("hook:reject");};
    s.install.refreshWindowTitle=[&]{event("title");if(input.core){std::vector<std::uint8_t> bytes{12,0,34,0,7,1,2,3,4,5};if(input.core>=2){bytes.push_back(0x34);bytes.push_back(0x12);}if(input.core==3)bytes.push_back(1);live->templateStorage->WriteSection(live->templateStorage->CreateSection(input.slot,"CoreData"),bytes);}if(input.change==1)live->playerState.battleOwner=2;if(input.change==2)live->playerState.templateOwner=2;};
    s.fortTechnologyUi=[&]{event("rank",std::to_string(++rank));};s.production.effects.configInt=[](auto...){return 0;};s.construction.refresh=[&]{event("construction");};s.ownership.refreshProduction=[&]{event("production");};s.ownership.themeMode=[] {return 0;};s.player.log=[&](auto level,auto){event("log",":"+std::to_string(level));};
    s.ai.assertion=[&](auto expression){event("assert:",std::string(expression));if(id==14)live->services.ai.assertion=[&](auto second){event("second:",std::string(second));throw std::runtime_error("hook:second");};};
    s.assets.postPop.playImpactSound=[&](auto sound){event("impact:",std::to_string(sound));}; // 외부 효과음 장치는 같은 요청만 관측하며 게임 완료를 만들지 않는다.
    s.assets.queueCommand=[&](auto command,auto first,auto second){event("queue:",std::to_string(command)+":"+std::to_string(first)+":"+std::to_string(second));}; // 외곽 입력 요청만 보관하고 Frame을 실행하지 않는다.
    s.connectionRegistry=client.ConnectionGlobals();auto session=std::make_shared<RawCampaignSession>(assets,files,FortTemplate{},"",std::move(s));auto& impl=*session->impl_;live=&impl;auto& local=*impl.localStateGlobals;auto& blocks=local.Blocks();impl.globals.mySubscriber=1;impl.core.processState.Server()=false;impl.assetState.Boss()=false;impl.fullDeck=input.full;impl.playerState.playerKnown=input.known;if(input.mode==1)impl.globals.editor=1;if(input.mode==2)impl.globals.missionPost=true;
    const std::array<std::uint8_t,10> cache=input.cacheHigh?std::array<std::uint8_t,10>{144,1,244,1,9,9,8,7,6,5}:std::array<std::uint8_t,10>{5,0,20,0,2,9,8,7,6,5};std::copy(cache.begin(),cache.end(),impl.coreDataGlobals->Cached().begin());if(input.cacheCurrent)impl.coreDataGlobals->Current()=impl.coreDataGlobals->Cached();
    PacketDispatchHooks boundary;boundary.now=[]()->std::uint32_t{throw std::logic_error("미선택 수신 시각");};boundary.record=[](auto&,auto,auto){throw std::logic_error("미선택 기록");};boundary.terminate=[](auto&){throw std::logic_error("미선택 종료");};boundary.close=[](auto&){};boundary.release=[](auto&){};auto wire=std::make_shared<netstorm::zacket::LocalMissionTransport>(impl.players,impl.core.processState.Server(),boundary,impl.services.connectionRegistry);auto transport=BindInternalCampaignTransport(wire);auto lease=wire->Dispatch().Registrations()->BindSession(session);transport.detachSession=[lease]{lease->Detach();};transport.callbacksActive=[table=wire->Dispatch().Registrations()]{return table->ConnectionCallbackActive();};CampaignLoginServices effects;effects.transport=transport;
    auto login=std::make_shared<RawCampaignSession::Impl::Login>(impl,effects,[]{throw std::logic_error("미선택 미션 설치");});request->starting=LocalMissionStartingSnapshot{};blocks[4][32]=77;blocks[2][32]=88;auto sync=local.ClockSynchronization();sync.connection=0x12345678;sync.replyMode=7;auto& clock=local.ClockSamples();clock.sent=11;clock.received=12;clock.latencyMilliseconds=13;clock.next=14.25;clock.samples[3].fill(0xa5);
    for(unsigned owner=0;owner<9;++owner)sp->Store().Set(owner,0x45800000U+owner);client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);client.RandomGlobals()->FortCoreSeed()=0x89abcdef;events.clear();
    for(unsigned owner=0;owner<9;++owner){auto values=impl.core.bookkeeping.ownerFactories[owner].Storage();std::fill(values.begin(),values.end(),0xa5a50000U+owner);} // 실제 미정 factory 꼬리에 알려진 입력만 공급하고 count/포인터/용량은 그대로 둔다.
    surface->BindDisplayDiagnostics(displayDetail,[&](auto expression,auto,auto){event("display:",std::string(expression));});
    impl.islands->hooks_.assertionAt=[&](auto expression,auto line){surface->AssertDisplay(expression,"\\Ns\\O\\Islandlist.cpp",line);}; // Native ClientConstructionGlobals와 같은 실제 표시 진단 입력이다. 물리/소유자를 바꾸지 않는다.
    if(id==1||id==2||id==10)impl.core.processState.Server()=true;impl.assetState.Boss()=id==1||id==3||id==10;
    login->LocalFort(1); // 실제 파일/배지·Player/Core/기술/덱 준비는 관측 입력에 포함하며 완료 상태를 만들지 않는다.
    std::uint32_t target=id==5||id==14?0:id==6?9:1;
    if(id==7)impl.runtime.reset();if(id==8)impl.construction=nullptr;if(id==9)impl.normal.reset();
    if(id==10){for(unsigned territory=0;territory<20;++territory){const auto name=std::string("Terr")+(territory<10?"0":"")+std::to_string(territory);impl.templateStorage->WriteSection(impl.templateStorage->CreateSection(1,name),{});}} // 빈 실제 객체 섹션도 권한 관문 뒤 원문 reader가 읽는다.
    if(id==11){auto& territory=impl.templateStorage->SelectTerritory(1);std::vector<std::uint8_t> bytes(territory.bytes.begin(),territory.bytes.end());std::array<std::uint8_t,6> selected{};unsigned chosen=0;for(unsigned index=0;index<20;++index)if(bytes[index*6+1]&4){chosen=index;break;}std::copy_n(bytes.begin()+chosen*6,6,selected.begin());for(unsigned index=0;index<20;++index)bytes[index*6+1]&=static_cast<std::uint8_t>(~4U);std::copy(selected.begin(),selected.end(),bytes.begin()+19*6);bytes[19*6+1]|=4;impl.templateStorage->WriteSection(impl.templateStorage->CreateSection(1,"Territory"),bytes);} // 같은 실제 기록을19번 전투 영역 입력으로 옮긴다.
    if(id==12||id==14)impl.piece=9999;if(id==14)impl.templateStorage->Borrow(0,1);
    if(id==13){const std::array<std::uint8_t,2> shortTerritory{1,2};impl.templateStorage->WriteSection(impl.templateStorage->CreateSection(1,"Territory"),shortTerritory);}
    events.clear();const auto before=Snapshot(impl,*login);std::string error="none";
    try{impl.BuildBattleIsland(target);if(id==4)impl.BuildBattleIsland(target);}catch(const std::out_of_range&){error="range";}catch(const std::invalid_argument&){error="argument";}catch(const std::logic_error& failure){error="logic";std::cerr<<"case "<<id<<": "<<failure.what()<<"\n";}catch(const std::runtime_error& failure){error=std::string(failure.what()).starts_with("hook:")?failure.what():"device";}
    std::cout<<"{\"id\":"<<id<<",\"input\":"<<before<<",\"result\":"<<Snapshot(impl,*login)<<",\"error\":"<<Quote(error)<<",\"events\":[";for(std::size_t index=0;index<events.size();++index){if(index)std::cout<<',';std::cout<<Quote(events[index]);}std::cout<<"]}\n"; // 실제 전체 월드/부분 실패만 기록한다.
    login.reset();lease->Detach();
}
}
// Run/게임 창·소켓·저장 없이 실제 C++ 전투 섬 부모15개 입력을 실행한다.
int main(int argc,char** argv){try{if(argc!=2&&argc!=3)throw std::logic_error("읽기 전용 원본 루트 필요");const std::filesystem::path root=argv[1];BaseFileSystem files(root);files.RegisterArchive(root/"netstorm.tarc");GameAssets assets(files,OriginalEdition::Patch1078);const unsigned count=argc==3?static_cast<unsigned>(std::stoul(argv[2])):15;if(!count||count>15)throw std::logic_error("전투 섬 관측 개수");for(unsigned id=0;id<count;++id)Run(id,root,assets,files);}catch(const std::exception& error){std::cerr<<error.what();return 1;}return 0;}
