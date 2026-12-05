// 실제 Session/Login의 OpenRemoteFort/ReadRemoteFort를 수정 없이 호출한다. 공개 전용 임시 헤더는 접근 지정자만 바꾸며 제품 파일/몸체는 그대로다.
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
std::string WorldSnapshot(RawCampaignSession::Impl& s,RawCampaignSession::Impl::Login& login){
    auto base=Tail(s,login,{});base.pop_back();auto& pool=s.core.pool;auto& book=s.core.bookkeeping;std::ostringstream out;out<<std::boolalpha<<base;
    out<<",\"coreActive\":"<<s.coreDataGlobals->Active()<<",\"coreAlias\":"<<Quote(Alias(s))<<",\"headers\":"<<Quote(Hex(s.templateStorage->Headers()))<<",\"badges\":"<<Quote(Hex(s.services.fortBadges->Records()))<<",\"fortSeed\":"<<s.services.randomGlobals->FortCoreSeed()<<",\"fullDeck\":"<<s.fullDeck<<",\"depth\":"<<s.objectState.loadingDepth<<",\"patch\":"<<s.gameplayGlobals->PatchDiagnostic()<<",\"loaded\":"<<s.loaded;
    out<<",\"pool\":["<<pool.Capacity()<<','<<pool.FreeCount()<<','<<pool.PredictableCursor()<<','<<pool.FirstFree(false).value<<','<<pool.FirstFree(true).value<<','<<pool.Tail(false).value<<','<<pool.Tail(true).value<<"],\"slots\":[";bool first=true;
    for(std::uint32_t id=0;id<pool.Capacity();++id){const auto bytes=pool.Slot(Sid{static_cast<std::uint16_t>(id)});if(id>=5&&(bytes[11]&1U))continue;if(!first)out<<',';first=false;out<<"["<<id<<','<<Quote(Hex(bytes))<<"]";} // 예약 슬롯과 현재 비free 슬롯 전체50BYTE를 읽는다.
    out<<"],\"counts\":["<<Quote(Hex(Raw(book.LocalCounts())))<<','<<Quote(Hex(Raw(book.LocalSecondaryCounts())))<<','<<Quote(Hex(Raw(book.GlobalCounts())))<<"],\"book\":["<<book.totalCost<<','<<book.productionDirty<<','<<book.depth<<"],\"factories\":[";
    for(unsigned owner=0;owner<9;++owner){if(owner)out<<',';const auto& list=book.ownerFactories[owner];out<<"{\"count\":"<<list.Count()<<",\"capacity\":"<<list.Capacity()<<",\"bytes\":"<<Quote(Hex(Raw(list.Storage())))<<'}';} // inactive 꼬리도 실제 용량 전체로 보존한다.
    out<<"],\"decks\":[";for(unsigned owner=0;owner<9;++owner){if(owner)out<<',';const auto token=Number(s.players,owner*180U+0x68);out<<"{\"token\":"<<token<<",\"bytes\":"<<Quote(token?Hex(s.productionDeck->Bytes(token)):"")<<'}';} // Get은 호출하지 않으며 이미 소유한 블록만 읽는다.
    out<<"],\"globalLists\":[";bool listFirst=true;for(const auto* list:{&book.providers,&book.factories}){if(!listFirst)out<<',';listFirst=false;out<<"{\"count\":"<<list->Count()<<",\"capacity\":"<<list->Capacity()<<",\"bytes\":"<<Quote(Hex(Raw(list->Storage())))<<'}';} // 두 공용 목록의 비활성 꼬리도 같은 입력/결과에 보관한다.
    out<<"],\"bookFlags\":["<<book.suppressed<<','<<book.graphsEnabled<<','<<book.pendingPlacement<<','<<unsigned(book.localOwner)<<','<<unsigned(book.invalidGraph)<<"],\"mode\":["<<s.globals.editor<<','<<s.globals.missionPost<<','<<s.core.ownerMode.fort<<','<<s.core.ownerMode.battle<<','<<s.core.ownerMode.challenge<<','<<s.playerState.fortMode;
    const auto conversion=s.fortTypeConversion->Current();out<<"],\"conversion\":{\"token\":"<<conversion<<",\"bytes\":"<<Quote(conversion?Hex(s.fortTypeConversion->Bytes(conversion)):"")<<"},\"templates\":[";first=true;
    for(unsigned slot=0;slot<9;++slot){const auto token=Number(s.headers,slot*20);if(!token)continue;if(!first)out<<',';first=false;const auto name=s.templateStorage->Name(slot);const auto current=s.templateStorage->CurrentSection(slot);out<<"{\"slot\":"<<slot<<",\"manager\":"<<Quote(Hex(s.templateStorage->ManagerBytes(token)))<<",\"name\":"<<Quote(Hex({reinterpret_cast<const std::uint8_t*>(name.data()),name.size()}))<<",\"current\":"<<Quote(current)<<",\"order\":[";bool ordered=true;
        for(const auto& section:s.templateStorage->SectionOrder(slot)){if(!ordered)out<<',';ordered=false;out<<Quote(section);}out<<"],\"stream\":";if(current.empty())out<<"null";else{s.templateStorage->AccessSection(s.templateStorage->CurrentWriteStream(slot),[&](auto fields,const auto& memory){const auto data=Number(fields,0);out<<"{\"fields\":"<<Quote(Hex(fields))<<",\"bytes\":"<<Quote(data?Hex(memory.buffer(data)):"")<<'}';});}out<<'}'; // 같은 현재 노드/typed cursor의 관측만 하며 다른 섹션을 선택하지 않는다.
    }
    out<<"],\"serialization\":["<<s.templateStorage->SerializationVersion()<<','<<s.templateStorage->LoadingDepth()<<','<<s.templateStorage->OwnedImages()<<"],\"sp\":[";for(unsigned owner=0;owner<9;++owner){if(owner)out<<',';out<<s.sp.Get(owner);}out<<"]}";return out.str(); // 실제 분산 SP/같은 Client 공유 버전·깊이도 보존한다.
}
// 명시 사례는 최대 두 manager를 발급한다. 헤더에서 사라진 실제 할당과 반납된 임시 manager도1~4번에서 구별한다.
std::string Snapshot(RawCampaignSession::Impl& s,RawCampaignSession::Impl::Login& login){
    auto result=WorldSnapshot(s,login);result.pop_back();std::ostringstream out;out<<result<<",\"managerSlots\":[";
    for(std::uint32_t token=1;token<=4;++token){if(token>1)out<<',';try{out<<Quote(Hex(s.templateStorage->ManagerBytes(token)));}catch(const std::out_of_range&){out<<"null";}} // 실제 미발급/해제와 살아 있는276BYTE를 구별한다.
    out<<"],\"allSections\":[";bool first=true;auto& storage=*s.templateStorage;
    for(unsigned slot=0;slot<9;++slot){if(!Number(storage.Headers(),slot*20))continue;if(!first)out<<',';first=false;const std::string current(storage.CurrentSection(slot));out<<"{\"slot\":"<<slot<<",\"sections\":[";bool next=false;
        for(const auto& name:storage.SectionOrder(slot)){if(next)out<<',';next=true;const auto stream=storage.FindSection(slot,name);out<<"{\"name\":"<<Quote(name)<<",\"node\":"<<stream.section<<",\"generation\":"<<stream.generation;storage.AccessSection(stream,[&](auto fields,const auto& memory){const auto pointer=Number(fields,0);out<<",\"fields\":"<<Quote(Hex(fields))<<",\"bytes\":"<<Quote(pointer?Hex(memory.buffer(pointer)):"");});out<<'}';} // 전체 실제16BYTE/물리 버퍼와 순서를 기록한다.
        storage.FindSection(slot,current.empty()?"__관측_누락__":current);out<<"]}";
    }out<<"]}";return out.str(); // Find 관측 뒤 원래 current를 복원하며 pos/end와 결과를 초기화하지 않는다.
}
void Run(unsigned id,const std::filesystem::path& root,const GameAssets& assets,const BaseFileSystem& files,const std::filesystem::path& workRoot){
    ClientOptions options;options.gameDirectory=root;options.noAudio=true;options.forceModsOff=true;Client client(std::move(options));InitializeClientPlayerRecords(client);
    const auto game=client.GameplayGlobals();game->world.editor=0;game->world.missionPost=false;const std::uint32_t meta=0;client.CoreDataGlobals()->Select(game->player,meta,1,1);client.SubscriberGlobals()->Handle().fill(0x55);
    auto surface=MakeRawSurfaceStorage(assets,game->Authority(),game->GameAux());surface->ownerMode={false,true,false};surface->links.battle=true;surface->links.mission=false;auto& current=client.LocalStateGlobals()->State().current;current[0]=7;
    auto sp=std::make_shared<ClientSpGlobals>(client.RandomGlobals(),[]{return 1700000000;});sp->Store().Initialize();client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);
    SoundList names(OriginalEdition::Patch1078);names.Initialize();auto request=std::make_shared<GeneralBattleStartRequest>();request->handle="General";std::array<std::uint8_t,10> foreign{};foreign.fill(0xa2);std::vector<std::string> events;
    RawCampaignSessionServices s;s.installMode=CampaignInstallMode::GeneralBattle;s.adoptPreparedWorld=true;s.adoptInitializedPlayers=true;s.generalBattleStart=request;s.localLogin.emplace();s.missionFortFileSelect=[&](auto)->MissionFortFileSelection{events.emplace_back("file");throw std::logic_error("생성 중 파일 선택");};
    s.gameplayGlobals=game;s.subscriberGlobals=client.SubscriberGlobals();s.playerRecords=client.PlayerRecords();s.coreDataGlobals=client.CoreDataGlobals();s.localStateGlobals=client.LocalStateGlobals();s.randomGlobals=client.RandomGlobals();s.spGlobals=sp;s.processKernel=&client.GetKernel();s.surfaceStorage=surface;s.templateStorage=std::make_shared<CampaignTemplateStorage>();s.soundNames=&names;s.fortBadges=client.FortBadges();s.fortTypeConversion=client.FortTypeConversion();s.missionOptions=std::make_shared<std::array<std::uint8_t,87>>();(*s.missionOptions)[7]=1;s.missionRestrictions=std::make_shared<std::array<std::uint32_t,256>>();s.unixSeconds=[&]{events.emplace_back("unix");return 1700000000;};
    s.sound.wallSeconds=[&]{events.emplace_back("wall");return 0.0;};s.production.allocationBytes=[&](auto bytes){events.push_back("production:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{});};s.ai.allocationBytes=[&](auto bytes){events.push_back("ai:"+std::to_string(bytes.size()));std::fill(bytes.begin(),bytes.end(),std::uint8_t{});};
    s.sound.playLoopAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 반복 소리");};s.sound.playOnceAt=[](auto...)->SoundHandle{throw std::logic_error("미선택 위치 소리");};s.sound.play=[](auto...)->SoundHandle{throw std::logic_error("미선택 소리 재생");};s.sound.stop=[](SoundHandle){throw std::logic_error("미선택 소리 정지");};s.sound.isPlaying=[](SoundHandle)->std::uint32_t{throw std::logic_error("미선택 소리 상태");}; // 선택하지 않은 음향을 성공 반환값으로 채우지 않는다.



    const std::string name=id==9?"../escape.fort":"d/한글 Remote.fort",tracked="d/한글 Remote.fort";RawCampaignSession::Impl* live=nullptr;
    auto work=std::make_shared<EditorFiles>(workRoot/std::to_string(id),std::vector<std::filesystem::path>{root});s.remoteFortFiles=work;
    const auto event=[&](std::string value){events.push_back(std::move(value));}; // 실제 선택 순서만 관측한다.
    s.remoteFortPath=[&](auto owner,auto local){event("path:"+std::to_string(owner)+":"+std::to_string(local));if(id==12)throw std::runtime_error("hook:path");if(id==14)live->playerState.battleOwner=2;return name;};
    s.ai.assertion=[&](auto expression){const std::string value(expression);event("assert:"+value);if(id!=8&&id!=10)throw std::runtime_error("hook:assert:"+value);};
    s.connectionRegistry=client.ConnectionGlobals();auto session=std::make_shared<RawCampaignSession>(assets,files,FortTemplate{},"",std::move(s));auto& impl=*session->impl_;live=&impl;auto& local=*impl.localStateGlobals;auto& blocks=local.Blocks();impl.globals.mySubscriber=1;impl.core.processState.Server()=false;impl.assetState.Boss()=false;
    const std::array<std::uint8_t,10> cache{5,0,20,0,2,9,8,7,6,5};std::copy(cache.begin(),cache.end(),impl.coreDataGlobals->Cached().begin());
    PacketDispatchHooks boundary;boundary.now=[]()->std::uint32_t{throw std::logic_error("미선택 수신 시각");};boundary.record=[](auto&,auto,auto){throw std::logic_error("미선택 기록");};boundary.terminate=[](auto&){throw std::logic_error("미선택 종료");};boundary.close=[](auto&){};boundary.release=[](auto&){};auto wire=std::make_shared<netstorm::zacket::LocalMissionTransport>(impl.players,impl.core.processState.Server(),boundary,impl.services.connectionRegistry);auto transport=BindInternalCampaignTransport(wire);auto lease=wire->Dispatch().Registrations()->BindSession(session);transport.detachSession=[lease]{lease->Detach();};transport.callbacksActive=[table=wire->Dispatch().Registrations()]{return table->ConnectionCallbackActive();};CampaignLoginServices effects;effects.transport=transport;
    auto login=std::make_shared<RawCampaignSession::Impl::Login>(impl,effects,[]{throw std::logic_error("미선택 미션 설치");});request->starting=LocalMissionStartingSnapshot{};blocks[4][32]=77;blocks[2][32]=88;auto sync=local.ClockSynchronization();sync.connection=0x12345678;sync.replyMode=7;auto& clock=local.ClockSamples();clock.sent=11;clock.received=12;clock.latencyMilliseconds=13;clock.next=14.25;clock.samples[3].fill(0xa5);
    for(unsigned owner=0;owner<9;++owner)sp->Store().Set(owner,0x45800000U+owner);client.RandomGlobals()->CrtState()=0x10203040;client.RandomGlobals()->Game().SetState(0x11223344);client.RandomGlobals()->FortCoreSeed()=0x89abcdef;events.clear();
    for(unsigned owner=0;owner<9;++owner){auto values=impl.core.bookkeeping.ownerFactories[owner].Storage();std::fill(values.begin(),values.end(),0xa5a50000U+owner);} // 실제 미정 factory 꼬리에 알려진 입력만 공급하고 count/포인터/용량은 그대로 둔다.

    const auto original=files.Read("d/TEST01.fort");if(id==1)work->PreparePath(tracked,original);if(id==11)impl.assetState.inBattle=false;
    const auto fileState=[&]{const auto content=work->TryRead(tracked);return content?Quote(Hex(*content)):std::string("null");}; // 같은 실제 사용자 파일의 존재/전체 내용만 읽는다.
    const auto before=Snapshot(impl,*login),beforeFile=fileState();events.clear();std::string error="none";
    try{
        if(id!=3)login->OpenRemoteFort(id==15?9:2);
        if(id==4||id==10)login->OpenRemoteFort(2);
        if(id==5||id==13)work->PreparePath(tracked,original);
        if(id==13)impl.services.remoteFortFiles.reset(); // 서명 거부 시 현재 파일 장치를 다시 읽는 선택 경계다.
        auto image=original;if(id==5||id==8||id==13)image[0]^=1;if(id==6)image.clear();if(id==7)image.resize(1);
        if(id!=2&&id!=15)login->ReadRemoteFort(2,image);
    }catch(const std::out_of_range&){error="range";}catch(const std::invalid_argument&){error="argument";}catch(const std::logic_error&){error="logic";}catch(const std::runtime_error& failure){error=std::string(failure.what()).starts_with("hook:")?failure.what():"device";}
    std::cout<<"{\"id\":"<<id<<",\"input\":"<<before<<",\"inputFile\":"<<beforeFile<<",\"result\":"<<Snapshot(impl,*login)<<",\"resultFile\":"<<fileState()<<",\"error\":"<<Quote(error)<<",\"events\":[";for(std::size_t index=0;index<events.size();++index){if(index)std::cout<<',';std::cout<<Quote(events[index]);}std::cout<<"]}\n"; // 전체 Session/현재 Template와 실제 파일 상태를 생략하지 않는다.
    login.reset();lease->Detach();
}
}
// 원본은 읽기만 하고 명시 임시 작업 루트 안에서 실제 원격 부모16사례를 실행한다. 게임/창/소켓은 실행하지 않는다.
int main(int argc,char** argv){try{if(argc!=3)throw std::logic_error("읽기 전용 원본/명시 작업 루트 필요");const std::filesystem::path root=argv[1],work=argv[2];BaseFileSystem files(root);files.RegisterArchive(root/"netstorm.tarc");GameAssets assets(files,OriginalEdition::Patch1078);for(unsigned id=0;id<16;++id)Run(id,root,assets,files,work);}catch(const std::exception& error){std::cerr<<error.what();return 1;}return 0;}
