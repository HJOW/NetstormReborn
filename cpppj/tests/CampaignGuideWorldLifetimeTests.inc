// 실제 Client/Session을 유지한 Init의 Template 정리와 State7 반납을 검사한다. OS 창과 음향 장치는 열지 않는다.
#include "client/ClientStateWorldCleanup.h"
#include "client/ClientAudio.h"
#include "client/ClientSpGlobals.h"
#include "client/ClientConnectionGlobals.h"
#include "client/ClientCampaignTransport.h" // 실제 제품의 shared World/Source 공개와 Session 전송 결합을 사용한다.
#include "client/ClientPacketSources.h" // 실제 두 연결 노드가 공개한 coordinator에 속하는지 검증한다.
#include "client/MissionFortRequest.h"
#include "client/TutorialInit.h"
#include "client/GuideMissionTransitions.h"
#include "client/MissionLifecycle.h"
#include "client/MissionTechnology.h"
#include "client/State.h"

namespace { // 기존 Session/작업 파일 helper의 입력을 재사용하며 게임 성공 상태는 주입하지 않는다.
// 창 없는 검사의 전송도 실제 Player/권한/시계 소유권을 보유하며 World를 강하게 되참조하지 않는다.
struct GuideTransportGlobals {
    std::shared_ptr<ClientPlayerRecords> players; // 두 실제 내부 끝이 빌리는 현재 Player1620BYTE owner다.
    std::shared_ptr<ClientGameplayGlobals> game; // 현재 서버 권한과 Session 공개 상태의 실제 owner다.
    std::shared_ptr<netstorm::o::GameClock> clock; // 전송의 물리 수명 동안 유지할 실제 Client 시계다.
};
// 전체 Client.Run 없이 같은 Composite와 Source 장부를 조립하고 선택한 외부 시계/기록 경계만 제공한다.
std::shared_ptr<CompositeMissionTransport> MakeGuideTestTransport(Client& client,const std::shared_ptr<GameWorld>& world) {
    auto globals=std::make_shared<GuideTransportGlobals>(GuideTransportGlobals{client.PlayerRecords(),client.GameplayGlobals(),client.GameClockOwner()}); // 명목 토큰 대신 실제 세 장기 소유권이다.
    CHECK(world && world->Session().PlayerRecords().data()==globals->players->Records().data());
    PacketDispatchHooks hooks;hooks.now=[] { return 100U; }; // UseWorldTestLogin의 외부 벽시계100.25초와 같은 분배기 입력이다.
    hooks.execution=client.ConnectionGlobals()->ExecutionLedger();hooks.executionChannel=PacketExecutionChannel::Game;
    hooks.players=[players=globals->players] { return std::span<const std::uint8_t>(players->Records()); }; // 재초기화 뒤에도 현재 Player base를 조회한다.
    hooks.record=[weak=std::weak_ptr<GameWorld>(world)](auto& connection,auto packet,auto) { if (const auto current=weak.lock()) current->Session().RecordConnectionPacket(connection,packet); }; // 실제 수신한 바이트만 현재 Session에 관측한다.
    hooks.terminate=[](auto& connection) { connection.flags|=0x40U; };hooks.close=[](auto&) {};hooks.release=[](auto&) {}; // 실제 큐/끝 반납은 backend가 수행하고 OS 밖 로그 출력만 생략한다.
    auto transport=CompositeMissionTransport::Create(CompositeTransportRole::InternalMission,globals->players->Records(),globals->game->Server(),std::move(hooks),client.ConnectionGlobals(),globals); // 실제 내부 listener/client/accepted만 선택한다.
    client.ConnectionGlobals()->PacketSources()->Publish(transport);InstallClientConnectionEndedReceiver(client,transport->Dispatch()); // 접속 전에 진짜 Source와 이전 노드 종료의 제품 본문을 공개한다.
    return transport;
}
// 원래 로그인으로 생성된 두 끝을 실제 노드 주소로 찾아 장치/Source의 동일성을 확인한다.
void CheckGuideSources(Client& client,const std::shared_ptr<CompositeMissionTransport>& transport) {
    for (const auto owner:{1,9}) { // 번호는 조회에만 사용하고 Source 판정은 같은 실제 노드 주소가 수행한다.
        const auto* node=transport->Connection(owner);CHECK(node);if (!node) continue;
        const auto source=client.ConnectionGlobals()->PacketSources()->Resolve(*node);CHECK(source && source->device.get()==transport.get() && source->network.composite==transport);
    }
}
struct GuideWorldScene484 { // 같은 실제 Client 장기 물리와 작업본 reader를 두 Session 세대에 걸쳐 유지한다.
    Client client{[] { auto options=SessionLinksOptions();options.noAudio=true;return options; }()}; // 화면 없는 Client와 비활성 음향 owner다.
    ReloadSourceScene483 input{"guide-world-484"};SessionServicesFixture external;SessionCursorUi cursorUi; //실제 파일과 OS 밖 음향/통지/커서 화면 요청의 기존 관측 장치다.
    std::shared_ptr<CampaignTemplateStorage> templates{std::make_shared<CampaignTemplateStorage>()}; // Init/cleanup이 정리하는 같은9개 헤더다.
    std::shared_ptr<RawSurfaceStorage> surface;std::shared_ptr<GameWorld> world;std::shared_ptr<RawCampaignSession> session; // World 전체와 그 안 Session의 alias owner로 현재 고정뷰/Kernel 세대를 소유한다.
    std::unique_ptr<MissionScript> mission; // 원문 Guide의 현재 Script이며 모드는 같은 surface.links.mission을 직접 쓴다.
    State pending;std::shared_ptr<MissionFortLoadRequest> request; // Guide만 반납하는 호스트 요청 owner다.
    FontStore fonts{input.assets.files,"Arial"};RawButtonControls buttons{OriginalEdition::Patch1078};RawMenuControls* menus{}; // 실제 공통 등록/메뉴 전역이며 HUD 공장은 이 검사의 명시 외부 경계다.
    std::uint32_t replacements{},refreshes{},retirements{}; // UI 외부 효과와 실제 Runtime 반납 위치만 관측한다.
    std::uint32_t rendererInitializations{},startingNotifications{},paletteRequests{},closedProgress{};std::vector<std::uint32_t> uiModes; // 재설치의 실제 Renderer 본문과 별도 화면 장치 요청을 구별해 기록한다.
    GuideWorldScene484() { // 실제 Client Kernel/권한/보조/Player/로컬 상태를 같은 표면에 연결한다.
        client.Configuration().SetInt("SCREENW",kDefaultScreenWidth);client.Configuration().SetInt("SCREENH",kDefaultScreenHeight); // Run의 setup 읽기를 실행하지 않는 장면도 State의 실제 InterpretOptions에 현재 기본 화면 입력을 제공한다. 창을 만들거나 크기를 바꾸지 않는다.
        auto game=client.GameplayGlobals();surface=MakeRawSurfaceStorage(input.assets.game,game->Authority(),game->GameAux());surface->Processes().BindDevices(client.ProcessKernelOwner(),client.FrameClockOwner());
        RawMenuHooks ui;ui.command=[](auto,auto,auto) { throw std::logic_error("수명 검사에서 메뉴 명령을 선택함"); };ui.readInt=[this](auto key,std::int32_t& value) { value=client.Configuration().GetInt(key); };
        ui.sound=[](auto) { throw std::logic_error("수명 검사에서 메뉴 음향을 선택함"); };ui.poll=[](std::uint32_t)->InputEvent { throw std::logic_error("수명 검사에서 OS 입력을 선택함"); };ui.cursor=[](auto) { throw std::logic_error("수명 검사에서 메뉴 커서를 선택함"); };
        menus=&buttons.EnableMenus(input.assets.game,fonts,std::move(ui));client.InitializeNativeAudio();client.SpGlobals()->Store().Initialize(); //실제 공통 시작의 SP 초기화는 Session 생성 이전에 한 번 실행한다.
        mission=CreateGuideMissionScript(input.config,"WorkingReload483",surface->links.mission,[owner=input.workspace](auto path) { return owner->Read(path); });client.GameplayGlobals()->world.missionPost=surface->links.mission;client.SubscriberGlobals()->MySubscriber()=client.SubscriberGlobals()->LoginSubscriber();Load(); //첫 기존 미션의 State7 후 모드와 Init의 현재 Subscriber 복사가 검사 입력이다. 이후 전환은 아래 실제 본체가 갱신한다.
    }
    void Load() { // 최초 설치와 로그인 재로드가 모두 현재 Script의 같은 작업 파일을 읽는다.
        const auto registry=client.ConnectionGlobals();const auto previous=registry->Cleanup().transceivers[1]; // 앞선 State 정리가 client9만 닫으면 이전 server1의 실제 종료 통지는 다음 프레임에 남는다.
        if (previous) {
            CHECK(!client.GameplayGlobals()->Borrowed() && !client.GameplayGlobals()->Server()); // 실제 Native 정리가 끝낸 상태이며 성공을 위해 권한/연결 칸을 직접 쓰지 않는다.
            const auto source=registry->PacketSources()->Resolve(registry->Node(previous));CHECK(source && source->network.composite); // 실제 이전 노드의 coordinator만 선택한다.
            if (source && source->network.composite) { source->network.composite->Flush();static_cast<void>(source->network.composite->Poll()); } // 다음 미션 생성 전 Client 프레임의 실제 송수신 경계를 실행한다.
            CHECK(!registry->Cleanup().transceivers[1]); // 원문 종료 receiver가 같은 칸을 반납한 뒤에만 다음 로그인을 시작한다.
        }
        auto services=SharedKernelServices(client,external);UseWorldTestLogin(services);services.surfaceStorage=surface;services.gameplayGlobals=client.GameplayGlobals();services.subscriberGlobals=client.SubscriberGlobals();services.coreDataGlobals=client.CoreDataGlobals();
        services.localStateGlobals=client.LocalStateGlobals();services.connectionRegistry=client.ConnectionGlobals();services.spGlobals=client.SpGlobals();services.randomGlobals=client.RandomGlobals();services.adoptInitializedPlayers=client.PlayerRecords()->Initialized(); //실제 State cleanup이 만든 다음9기록을 새 Session에서 중복 재할당하지 않는다.
        if (services.adoptInitializedPlayers) { // 655~656에서 필수가 된 실제 재설치 장치를 연결하며 부분 로그인 fallback으로 원문 순서를 우회하지 않는다.
            services.localLogin->initializeRenderer=[this] { CHECK(request && request->consumed && request->zone.empty());client.InitializeNativeRendererView();++rendererInitializations; }; // 같은 실제 Client의4993c0 몸체를 실행한다. HWND는 열지 않는다.
            services.localLogin->uiMode=[this](auto mode) { CHECK(mode==2 || mode==3);uiModes.push_back(mode); }; // 이 장면의 외부 HUD 표시 요청만 관측하며 State/Player 성공값을 공급하지 않는다.
            services.localLogin->startingProgress=[this] { ++startingNotifications; };services.localLogin->battlePalette=[this] { ++paletteRequests; };services.localLogin->closeProgress=[this] { ++closedProgress; }; // 화면 안내·팔레트·닫기는 명시 장치 경계이며 실제 픽셀 수명은656~657의 별도 검사 범위다.
        }
        services.kencloudGlobals=client.KencloudGlobals();services.connectionActivityGlobals=client.ConnectionActivityGlobals(); //실제 정리와 Session이 같은 장기 표시/연결 활동 전역을 조회한다.
        services.connectionFrameNumber=[this] { return static_cast<std::uint32_t>(client.Time().number); };services.removeConnectionStatus=[this](auto,auto) { ++external.notices; }; //같은 현재 프레임과 OS 밖 상태 UI 통지 관측이다.
        services.templateStorage=templates;services.missionFortRequest=request;services.missionFortImage=std::make_shared<const std::vector<std::uint8_t>>(mission->ReadFortImage(mission->FortName()));services.missionFortRead=mission->FortReader();
        const auto image=services.missionFortImage;world=std::make_shared<GameWorld>(input.assets.game,input.assets.files,FortTemplate::Parse(*image,input.assets.game.TypeTable()),MissionPlayers{},mission->FortName(),std::move(services),ScreenPoint{1024,768},true); // 접속을 지연해 실제 전체 World와 Source를 먼저 결합한다.
        session=std::shared_ptr<RawCampaignSession>(world,&world->Session());const auto transport=MakeGuideTestTransport(client,world);session->BindConnectionTransport(transport,world);world->BeginLocalConnection();CheckGuideSources(client,transport);session->Cursor().SetEffects(cursorUi.Effects()); // 실제 전송/등록/로그인을 진행하며 성공 상태를 합성하지 않는다.
        CHECK(session->LocalConnectionPhase()==14 && session->PlayerKnown()==1 && surface->Borrowed() && client.GameplayGlobals()->Borrowed());
    }
    GuideMissionTransitionHooks Guide() { // 원문 Guide 해제는 Session을 닫지 않고 이전 요청/Script만 반납한다.
        GuideMissionTransitionHooks hooks;hooks.current=[this] { return mission!=nullptr; };hooks.finish=[] { MissionStartState state;RunTutorialMissionStage(state,6,{}); }; //실제 Tutorial의 빈 가상 종료를 사용한다.
        hooks.release=[this] { ReleaseMissionFortLoad(pending,request);ReleaseGuideMissionScript(mission,surface->links.mission,input.config); };
        hooks.create=[this](auto name) { mission=CreateGuideMissionScript(input.config,name,surface->links.mission,[owner=input.workspace](auto path) { return owner->Read(path); });CHECK(mission && mission->Loaded()); };return hooks;
    }
    void Init() { // 같은 실제 Template 정리→요청→Header 순서를 살아 있는 Session에서 실행한다.
        TutorialInitState init;init.name=mission->Name();std::uint32_t flags{},demo{},tutorial{},number{},seen{};std::array<std::uint8_t,87> options{};std::array<std::uint32_t,256> allowed{}; // Init의 명시 전역 입력과 실제 Header 출력이다. Subscriber는 같은 Client DWORD를 직접 쓴다.
        TutorialInitHooks hooks;hooks.clearTemplates=[this] { CHECK(session && surface->Borrowed());templates->ClearAll();CHECK(!templates->OwnedImages()); };
        hooks.get=[this](auto key,std::optional<std::string_view> fallback) { const auto text=mission->Get(key).value_or("");return text.empty() && fallback ? std::string(*fallback) : text; };
        hooks.set=[this](auto key,auto value) { mission->Set(key,value); };hooks.resetOptions=[&] { ResetMissionBattleOptions(OriginalEdition::Patch1078,options); };
        hooks.requestFort=[this](auto name) {
            request=std::make_shared<MissionFortLoadRequest>();MissionFortRequestHooks effects;effects.selectFort=[this](auto fort) { request->fort=fort; };effects.duplicate=[this](auto& packet) { return CaptureMissionFortZone(*request,packet); };
            const std::array<std::uint8_t,9> address{'z','l','o','c','a','l',',','*',0};const std::uint32_t port=6799;auto& globals=*client.LocalStateGlobals(); // 실제 다음144BYTE와 순번을 쓴다.
            WriteMissionFortRequest(name,{globals.State().next,globals.ZonePending(),address,port},effects);request->next=globals.State().next;request->sequence=globals.ZonePending();pending.Post({"LoadMissionFort",request->fort});
        };
        hooks.header=[&] { CHECK(pending.Pending() && request && request->zone.size()==86);ApplyMissionTechnology(*mission,input.assets.game.TypeTable(),std::span(allowed)); };
        InitializeTutorialMission(init,flags,demo,{tutorial,number,seen,client.SubscriberGlobals()->MySubscriber(),client.SubscriberGlobals()->LoginSubscriber()},hooks);CHECK(flags==1 && client.SubscriberGlobals()->MySubscriber()==1 && request && request->next[0]==7);
    }
    void Cleanup(std::uint32_t reason) { // 실제 전체 Native 부모/AI·Deck·Kernel/Core/Pool/Player를 실행한다. HUD 교체/표시 자체는 기존 UI 검사 범위다.
        ClientStateWorldDevices devices;devices.cancelInitialCursor=[] { throw std::logic_error("살아 있는 Session 대신 초기 커서를 선택함"); };
        devices.killGumps=[this] { buttons.KillStateGumps(); };devices.cleanupGumps=[this] { buttons.CleanupGumps(); };
        devices.replaceUber=[this] { ++replacements; };devices.refreshSp=[this] { ++refreshes; };devices.assertion=[](auto) { throw std::logic_error("수명 검사에서 예상하지 않은 모드 진단"); };
        devices.retireRuntime=[this] { CHECK(session && templates->OwnedImages()==0 && pending.Pending() && request && request->zone.size()==86 && mission);++retirements;session.reset();world.reset(); }; // 실제 Session alias와 전체 World 소유권을 함께 반납한다.
        CleanupClientStateWorld(reason,{client,*surface,*templates,*menus,client.WorldAudio()},surface,devices);
    }
};
}

TEST_CASE(CampaignGuideWorldLifetime_InitClearsActualManagersBeforePriorSessionRetires) { // 실제 살아 있는 객체/프로세스/고정뷰를 Init이 조기 반납하지 않는다.
    GuideWorldScene484 scene;auto* old=scene.session.get();const auto base=scene.client.PlayerRecords()->Base();const auto kernel=scene.client.GetKernel().Size();const auto islands=scene.session->IslandCount();CHECK(kernel>0 && islands>0 && scene.templates->OwnedImages()>0);
    BeginGuideMission("WorkingReload483",scene.Guide());CHECK(scene.session.get()==old && scene.surface->Borrowed() && scene.templates->OwnedImages()>0);
    scene.Init();CHECK(scene.session.get()==old && scene.client.PlayerRecords()->Base()==base && scene.client.GetKernel().Size()==kernel && scene.session->IslandCount()==islands && scene.templates->OwnedImages()==0);
    auto request=scene.request;const auto zone=request->zone;scene.Cleanup(1);CHECK(!scene.session && !scene.surface->Borrowed() && !scene.client.GameplayGlobals()->Borrowed());
    CHECK(scene.request==request && scene.request->zone==zone && !request->consumed && scene.pending.Pending() && scene.mission && scene.surface->links.mission && scene.replacements==1 && scene.retirements==1);
    const auto queued=scene.pending.Take();CHECK(queued && queued->command=="LoadMissionFort" && queued->argument=="WorkingReload483");scene.Load();CHECK(request->consumed && request->zone.empty() && scene.session->IslandCount()>0);
    std::fprintf(stderr,"GUIDE_WORLD_671 renderer=%u starting=%u palette=%u close=%u modes=%zu\n",scene.rendererInitializations,scene.startingNotifications,scene.paletteRequests,scene.closedProgress,scene.uiModes.size()); // 실제 장치 요청 수를 남기며 원본 관측값으로 표기하지 않는다.
    CHECK(scene.rendererInitializations==1 && scene.startingNotifications==1 && scene.paletteRequests==1 && scene.closedProgress==2 && scene.uiModes==std::vector<std::uint32_t>({2,3})); // 실제 타이머 종료와 State13 완료가 각각 CloseProgress를 호출한다. HUD 픽셀 통과로 합산하지 않는다.
}

TEST_CASE(CampaignGuideWorldLifetime_GuideCloseBeforeStateOneKeepsPriorSessionAndNewZone) { // Close는 원문처럼 finish 없이 Script만 닫고 실제 State1 정리를 기다린다.
    GuideWorldScene484 scene;auto* old=scene.session.get();scene.Init();auto request=scene.request;std::weak_ptr<MissionFortLoadRequest> weak=request;
    auto guide=scene.Guide();bool finished{};guide.finish=[&] { finished=true; };CloseGuideMission(guide);
    CHECK(!finished && !scene.mission && !scene.surface->links.mission && !scene.request && !scene.pending.Pending() && scene.session.get()==old && scene.surface->Borrowed() && !weak.expired());
    scene.pending.Post({"Tell","KeepOtherOwner"});scene.request=request;ReleaseMissionFortLoad(scene.pending,scene.request);const auto other=scene.pending.Take();CHECK(other && other->command=="Tell" && other->argument=="KeepOtherOwner");
    request.reset();CHECK(weak.expired()); // 아직 Session에 설치하지 않은 요청에는 다른 소유권이 없어야 한다.
}

TEST_CASE(CampaignGuideWorldLifetime_RequestReleaseKeepsSessionOwnedImageAlive) { // Session이 이미 빌린 이미지는 Guide 반납만으로 사라지지 않는다.
    State pending;auto request=std::make_shared<MissionFortLoadRequest>();auto sessionOwner=request;std::weak_ptr<MissionFortLoadRequest> weak=request;pending.Post({"LoadMissionWorld",{}});
    ReleaseMissionFortLoad(pending,request);CHECK(!request && !pending.Pending() && !weak.expired());sessionOwner.reset();CHECK(weak.expired());
}


// Guide 교체/재시작/분기/닫기 뒤 실제 Init→State 정리→재적재를 세 번 이어 참조·타이머·공유 owner 수명을 확인한다.
TEST_CASE(CampaignGuideWorldLifetime_ThreeConsecutiveTransitionsKeepOwnersUntilStateCleanup) {
    GuideWorldScene484 scene;const auto objectCount=scene.input.config.Registry().Objects().size(); // 같은 등록부의 미션 Config 수명 기준이다.
    for (std::uint32_t pass=0;pass<3;++pass) { // 승패/공격 없이 같은 작업본으로 세대만 세 번 교체한다.
        auto* prior=scene.session.get();const auto players=scene.client.PlayerRecords()->Base();const auto kernel=scene.client.GetKernel().Size();const auto islands=scene.session->IslandCount();const auto images=scene.templates->OwnedImages();
        auto& local=*scene.client.LocalStateGlobals();const std::array<double,4> deadlines{local.CaptureEnd(),local.LoginEnd(),local.ConnectEnd(),local.ActivityEnd()}; // Guide 반납과 Native State 정리의 기한 변경 시점을 구별한다.
        auto hooks=scene.Guide();std::uint32_t mode=99,demo=99;hooks.mode=[&](auto value) { mode=value; };hooks.demo=[&](auto value) { demo=value; };hooks.get=[&](auto key) { return scene.mission->Get(key).value_or(""); };
        BeginGuideMission("WorkingReload483",hooks);const auto reload=CaptureMissionReload(scene.mission->Name(),pass&1U,0);RestartGuideMission(reload,hooks);CHECK(mode==(pass&1U) && demo==0);
        scene.mission->Set("fork1","WorkingReload483");ForkGuideMission(1,hooks);CloseGuideMission(hooks);CHECK(!scene.mission && !scene.surface->links.mission && scene.input.config.Registry().Objects().size()+1==objectCount);
        BeginGuideMission("WorkingReload483",hooks);CHECK(scene.mission && scene.mission->Loaded() && scene.input.config.Registry().Objects().size()==objectCount);
        CHECK(scene.session.get()==prior && scene.surface->Borrowed() && scene.client.GameplayGlobals()->Borrowed() && scene.client.PlayerRecords()->Base()==players && scene.client.GetKernel().Size()==kernel && scene.session->IslandCount()==islands && scene.templates->OwnedImages()==images);
        CHECK((std::array<double,4>{local.CaptureEnd(),local.LoginEnd(),local.ConnectEnd(),local.ActivityEnd()})==deadlines); // Guide 함수만으로 기존 월드의 네 기한을 초기화하지 않는다.
        scene.Init();CHECK(scene.session.get()==prior && scene.templates->OwnedImages()==0 && scene.client.GetKernel().Size()==kernel && scene.session->IslandCount()==islands);
        auto request=scene.request;scene.Cleanup(1);CHECK(!scene.session && !scene.surface->Borrowed() && !scene.client.GameplayGlobals()->Borrowed() && scene.request==request && !request->consumed);
        const auto queued=scene.pending.Take();CHECK(queued && queued->command=="LoadMissionFort" && queued->argument=="WorkingReload483");scene.Load();
        CHECK(request->consumed && request->zone.empty() && scene.session->IslandCount()>0 && scene.templates->OwnedImages()>0 && scene.session->Core().bookkeeping.depth==0);
        CHECK(scene.retirements==pass+1 && scene.rendererInitializations==pass+1 && scene.startingNotifications==pass+1 && scene.paletteRequests==pass+1 && scene.closedProgress==2*(pass+1) && scene.uiModes.size()==2*(pass+1));
    }
}
