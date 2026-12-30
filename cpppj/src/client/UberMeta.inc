// 바인딩 때 아직 없는 메타 Session/전송 owner는 실제 입력을 선택한 시점에 조회한다.
void UberGump::BindMetaNsInfoInput(RawNsInfoContext& context) {
    context.center=[this](auto sid) {
        auto& camera=client_.GameplayGlobals()->Camera();const auto before=camera.RendererView().pixels;CameraHomeState state;state.width=client_.GetScreen().Width();state.height=client_.GetScreen().Height();
        client_.GameplayGlobals()->RequireSession().CenterCameraOn(sid,state,[this](auto,auto) { CommitCameraNow(); });
        if (camera.RendererView().pixels!=before) { if (world_) world_->CameraApplied();rebuild_=true; }
    };
    context.status=[this](const auto& writer) { if (!editor_ || !editor_->metaTransport) throw std::logic_error("NSInfo 입력의 현재 메타 전송 owner 미연결");editor_->metaTransport->SendMetaStatus(writer); }; //1fh 실제 헤더가 먼저 작성된 뒤 caller가 CS/음향 부분효과를 수행한다.
    context.kickoffSound=[this] { client_.WorldAudio().Sounds().PlayByName("chalKickedoff.wav",0,0,0,1,0); }; //원문 priority1을 일반 메뉴 소리의0으로 바꾸지 않는다.
    context.sendData=[this](auto key,auto data,auto count) { if (!editor_ || !editor_->metaTransport) throw std::logic_error("NSInfo 자료 송신의 현재 메타 전송 owner 미연결");editor_->metaTransport->SendMetaData(key,data,count); }; //실제 옵션 변경 뒤에만 현재67h/TCP11을 선택한다.
    context.menuType=[this](auto address) { return client_.GameplayGlobals()->RequireSession().MetaMenuType(address); };context.globallyExcluded=[this](auto type) { return o::BattleTypeExcluded(*missionOptions_,type)!=0; }; //편집중인CS옵션이아닌같은현재전역87BYTE를읽는다.
    context.optionChoice=[this](auto index,auto selected) {
        const auto number=std::bit_cast<std::uint32_t>(index);const auto address=o::BattleOptionChoiceAddress(number,selected);auto text=o::BattleOptionChoiceText(number,selected,[this](auto key) { return FontBytes(client_.Translate(key)); });const auto& definition=o::BattleOptionText(number);
        const auto identity=definition.translateValue ? client_.TranslationIdentity(definition.values[selected],address):std::uint64_t(address);return BattleOptionMenuText{std::move(text),identity}; //표시바이트와현재소유Xlat정체성을구별하며임시string주소를쓰지않는다.
    };
}
// 실제 State19의 World 정리 뒤 같은 Client Fort/Core/CS/Chat 장치를 선택한다.
o::LocalMissionParentResult UberGump::InstallMetaNativeState(std::uint32_t selected) {
    if (selected!=19 || !editor_) throw std::logic_error("실제 State19 장기 부모 계약");
    auto& local=*client_.LocalStateGlobals();auto& game=*client_.GameplayGlobals();auto& surface=*client_.SurfaceStorage();NativeMetaStateHooks hooks;
    hooks.fortPalette=[this] { return client_.Configuration().PathSpec("fortPal"); };
    hooks.applyPalette=[this](auto path) { client_.ChangeFortPalette({reinterpret_cast<const std::uint8_t*>(path.data()),path.size()+1}); };
    hooks.cleanup=[this](auto reason) { CleanupNativeStateWorld(reason); };
    hooks.checkCd=[this] { return client_.CdGlobals()->Check(MakeWindowsCdPresenceHooks(&client_.StaticStrings()->FileNames())); };
    hooks.initializeRenderer=[this] { client_.InitializeNativeRendererView(); };hooks.assertion=[this](auto line) { client_.SurfaceStorage()->AssertDisplay("CS->listsInitialized",".\\State.cpp",line); }; //기존 CS 재사용 진단도 같은 현재 Client 장치를 호출하고 복귀 뒤 Reset을 계속한다.
    hooks.request=[this](auto next) {
        if (next==34 && !editor_->directMetaEndpoint.empty()) { // 직접 접속은 기존 검색 결과 없이 같은36의 실제 주소/포트 입력만 준비한다.
            const auto endpoint=ParseMultiplayerServerAddress(editor_->directMetaEndpoint,client_.Configuration().GetInt("rootServerBasePort"));auto state=client_.LocalStateGlobals()->State();
            auto bytes=std::span<std::uint8_t>(reinterpret_cast<std::uint8_t*>(state.immediate.data()),sizeof(state.immediate));std::copy(endpoint.host.begin(),endpoint.host.end(),bytes.begin()+8);bytes[8+endpoint.host.size()]=0;
            state.immediate[0x30/4]=endpoint.port;editor_->state->Request(36);
        }else editor_->state->Request(next);
    };
    hooks.selectCore=[this,&game,&surface](auto owner,auto templateOwner) { const std::uint32_t mode=surface.ownerMode.challenge;client_.CoreDataGlobals()->Select(game.player,mode,owner,templateOwner); };
    hooks.currentFortPath=[this] { return std::string(EnsureEditorFortFiles().PrepareCurrent()); }; //같은 사용자 홈/기존 자산 이관 정책에서 실제 현재 파일만 준비한다.
    hooks.loadFort=[this](auto owner,auto path) {
        auto& files=EnsureEditorFortFiles();TemplateFileLoadHooks load;load.wrongName=[] { std::clog<<"메타 Fort 파일명 불일치\n"; };load.tooManyTypes=[] { std::clog<<"메타 Fort TYPE 개수 진단\n"; };
        load.rejectFile=[this](auto name) { editor_->files.Delete(name); };load.typeCount=[this] { return static_cast<std::int32_t>(client_.Assets().TypeTable().Types().size()); };
        load.currentSlot=[this] { return client_.GameplayGlobals()->player.templateOwner; };load.refreshTitle=[this] { RefreshWindowTitle(); };
        templateStorage_->LoadFile(owner,{},path,files.BindLoad(std::move(load))); //동일 reader/manager 수명이며 별도 GameWorld를 만들지 않는다.
    };
    hooks.loadCore=[this,&game,&surface](auto owner,auto minimum) {
        FortCoreDataLoadContext context{game.world.missionPost,game.world.editor,surface.ownerMode.challenge,game.player,*client_.CoreDataGlobals(),templateStorage_->LoadingDepth()};
        context.seed=[this]()->std::uint32_t& { return client_.RandomGlobals()->FortCoreSeed(); };
        context.assertion=[this](auto expression,auto file,auto line) { client_.SurfaceStorage()->AssertDisplay(expression,file,line); }; //CoreData의 현재 식/파일/줄을 보존해 같은 Client 진단과 복귀 순서를 사용한다.
        context.refreshRank=[this,&surface] { RefreshClientChatRankPrefix(client_,client_.Assets(),surface); };context.invalidData=[&game] { game.PatchDiagnostic()=game.PatchSample(); };
        LoadFortCoreData(*templateStorage_,owner,minimum!=0,std::move(context));PrepareMetaWorldRuntime(); //같은Fort/캐시읽기뒤HUD가필요로하는실제Pool·Form처리기만구성한다.
    };
    hooks.hud=[this](auto command,auto mode,auto,auto) { rawButtons_->NotifyHudMode(command,mode); }; //기존 장치는 원문 인자0/숨김포함1을 그대로 사용한다.
    hooks.wallSeconds=[this] { return client_.WallSeconds(); };hooks.loadNewsTime=[this] { LoadClientSystemNewsTime(client_); };
    hooks.battleChannel=[this](auto mode) { RefreshClientBattleChatChannel(client_,*rawButtons_->Menus(),mode); };
    hooks.inputVisible=[this](auto visible) { const auto token=client_.ChatWindowGlobals()->window.current;if (token) rawButtons_->Menus()->ChatGeometryBackend()->SetInputVisible(token,visible); };
    const auto result=netstorm::client::InstallNativeMetaState({local.State(),htmlGlobals_.background,local.MetaCdPresent(),surface.ownerMode.challenge,game.Server(),game.Boss(),local.MetaPending(),game.player,local.HudModeCommand(),local.ActivityEnd(),*client_.ChallengeGlobals()},hooks);
    page_={};popup_.clear();pageName_="meta";state_.phase=ClientPhase::Mission;RebuildControls();return result; //호스트 합성만 지도 화면으로 전환하여 이전 MainMenu 버튼을 재생성하지 않는다. Native State/loaded/known은 쓰지 않는다.
}
// 호스트 처리기 대여는 Native 메타 전역을 다시 초기화하거나 Fort의 빈 복사본을 설치하지 않는다.
void UberGump::PrepareMetaWorldRuntime() {
    if (!editor_ || world_ || editor_->metaWorld || client_.LocalStateGlobals()->State().current[0]!=19) throw std::logic_error("실제 State19 메타 Runtime의 한 번 대여 계약");
    auto services=MakeCampaignClientServices(client_,*rawButtons_,{[this] { RefreshWindowTitle(); },[this](auto name) { Tell(std::string(name)); },[this](auto kind,auto player,auto parameter) { warnings_->Remove(kind,player,parameter);rebuild_=true; },[this](auto packet) { ReceiveChatMessage(packet); }});
    services.installMode=CampaignInstallMode::MetaMap;services.adoptPreparedWorld=true;services.adoptInitializedPlayers=true;services.localLogin.reset();
    services.templateStorage=templateStorage_;services.missionOptions=missionOptions_;services.missionRestrictions=missionRestrictions_;
    services.missionOutcome.demo=[this] { return missionRuntime_ ? missionRuntime_->gate.demo : 0U; }; //원문463b50은 실제 현재 Guide가 없으면0이며 현재 미션이 있으면 같은 demo DWORD를 읽는다.
    editor_->metaWorld=std::make_unique<RawCampaignSession>(client_.Assets(),client_.Files(),o::FortTemplate{},std::string(client_.FortGlobals()->Current()),std::move(services));
    client_.GameplayGlobals()->BindRuntimeOwner(*editor_->metaWorld,editor_); //실제Session/표시/입력/전송을함께소유하는현재EditorRuntime을weak공개한다.
    BindClientMetaSpriteRefresh(client_,*rawButtons_,editor_->metaWorld->World()); //첫 메타 객체 생성/Pop 이전에 같은 World의 실제 파생 표시 장치를 설치한다.
    auto* session=editor_->metaWorld.get();editor_->metaDisplay=std::make_unique<RawCampaignFactoryDisplay>(session->Core(),client_.Assets(),[session](auto sid,const auto& draw) { session->DrawTemple(sid,draw); },&client_.GameplayGlobals()->PatchDiagnostic());
    editor_->metaDisplay->BindMetaPixels([this](auto sid,auto point,auto pixels,auto pitch,auto height,auto clip) { auto* menus=rawButtons_->Menus();if (!menus) throw std::logic_error("현재 메타 선택 캡처의 실제 메뉴 장치 미연결");menus->WithTextDrawing(pixels,pitch,height,clip,[&] { DrawClientMetaSprite(client_,*menus,sid,point,pixels,pitch,height,clip); }); }); //같은 현재 장치를 빌리며 별도 FontStore/메타 객체/선택 그림을 만들지 않는다.
    editor_->metaDisplay->BindOwnerColors(client_.ColorSortInput()->OwnerTables());editor_->metaDisplay->SetPalette(client_.GetScreen().Palette(),client_.ColorSortInput()->Logical(),&client_.ColorSortInput()->Maps());
    editor_->metaInput=std::make_unique<ClientMetaPointerInput>(client_,*session,*editor_->metaDisplay,*rawButtons_->Menus(),[this] { return CurrentMapView(); },[this] { return hideBuildings_; },[this](auto section) { Tell(std::string(section)); }); //같은 준비된 메타의 실제 장치만 연결하며 선택/게임 시작을 앞당기지 않는다.
}
RawCampaignFactoryDisplay* UberGump::MetaSpriteDisplay() const { return editor_ ? editor_->metaDisplay.get() : nullptr; } //현재owner를조회만하며출력기나Session을새로만들지않는다.
//원문 문자열 인자의 출처를 구별하여 현재 CS/HTML 고리 수명을 소비하고 호스트 포인터를 자르지 않는다.
void UberGump::OpenMetaBattleDescription(std::uint32_t text) {
    const auto initial=ResolveClientMetaDescriptionText(*client_.ChallengeGlobals(),scriptStrings_,text); //NULL/HTML은 CS를 읽지 않으며 CS 인자는 실제 현재 본문/NUL을 조회한다.
    SaveFortNameDialogContext context;context.editor.now=[this] { return client_.WallSeconds(); };BindTextClipboard(context.editor,textClipboard_);context.translate=[this](auto source) { return FontBytes(client_.Translate(source)); };
    context.battleDescription=[this](auto description) { if (!editor_ || !editor_->metaTransport) throw std::logic_error("설명 확정의 현재 메타 전송 owner 미연결");editor_->metaTransport->SendBattleDescription(description); };
    rawButtons_->Menus()->ShowBattleDescriptionDialog(std::move(context),initial);
}
//같은 현재 Config/미션 조회와 전체 HTML 공장의 반환 serial을 메타 부모에 전달한다.
std::uint32_t UberGump::ShowMetaTell(std::string_view section) {
    const auto result=ShowTellInConfig(client_.HtmlWindowGlobals()->tell,section,0,client_.Configuration(),[this](auto name)->std::optional<std::string> { return mission_ ? mission_->Section(name):std::nullopt; },[this](auto body,auto mode,auto width,auto height) { return rawButtons_->Menus()->ShowHtmlWindow(LoadingHtmlContext(CurrentMapView()),FontBytes(body),mode,width,height); });
    if (!result.found) client_.WriteDiagnosticLog(0x1d,"TELL cannot find \""+std::string(section)+"\".\n");rebuild_=true;return result.serial;
} //같은 현재 HTML 공장의 실제 serial0도 보존하고 token/창 개수로 대신 쓰지 않는다.
//실제 Source 생성만 분리하여 직접 Join이 원문에 없는 State19/29 부수 효과를 실행하지 않게 한다.
std::shared_ptr<MetaConnectionRuntime> UberGump::EnsureMetaConnectionSource() {
    EnsureNativeStateDispatcher();
    if (!editor_->metaTransport) editor_->metaTransport=std::make_shared<MetaConnectionRuntime>(client_,[this](auto text) { static_cast<void>(ShowLoginWaiting(FontBytes(text))); },[this](auto next) { editor_->state->Request(next); },[this] { RunMetaRequestedState(); },[this](auto section) { static_cast<void>(ShowMetaTell(section)); },[this] { rawButtons_->Menus()->RefreshMetaNsInfo(*client_.NsInfoGlobals()); },missionOptions_,[this] { rawButtons_->RecreateUberRoot(); },[this](auto source,bool direct) { DispatchNativeBattleStart({source->SharedNetwork(),source,source},direct); },[this](auto packet) { ReceiveChatMessage(packet); }); //같은87BYTE/NSInfo/HUD와1ah예약·1bh동기의실제전체Source및서버페이지41h의현재HTML수신을결합한다.
    client_.ConnectionGlobals()->PacketSources()->Publish(editor_->metaTransport); //shared 생성이 끝난 실제 Meta만 weak로 공개하며 대기 중 Source pin을 만들지 않는다.
    if (!editor_->directMetaEndpoint.empty()) editor_->metaTransport->UseDirectServer(); // 명시 접속의 전송만 공인 주소/P2P를 허용한다.
    return editor_->metaTransport; //같은 현재 Meta controlblock이며 생성 자체는 소켓 열기/Run을 하지 않는다.
}
//실제19의 World 정리 뒤 같은 Client 물리로 메타 연결 owner를 처음 만들고 현재 큰 부모를 분배한다.
o::LocalMissionParentResult UberGump::InstallMetaConnectionState(std::uint32_t selected) {
    if (!editor_ || world_ || selected<20 || selected>38) throw std::logic_error("World 없는 실제 메타 연결/로그인/감시/검색 부모 계약");
    const auto source=EnsureMetaConnectionSource(); //실제 기존 Source를 보유한 뒤에만 아래 원래 큰 State 부모를 실행한다.
    if (selected==20 && !editor_->directMetaEndpoint.empty()) editor_->directMetaFailed=true; // 실제 실패가 선택됐을 때만 메인 메뉴 후행 안내를 예약한다.
    if (selected>=28 && selected<=33) {
        NativeMetaConnectedHooks ui;ui.tell=[this](auto section) { return ShowMetaTell(section); };ui.modalSerial=[this]()->std::optional<std::uint32_t> { const auto current=rawButtons_->CurrentDialog();if (!current) return {};return rawButtons_->GumpSerial(current); };ui.closeProgress=[this] { rawButtons_->Menus()->CloseMissionLoading(); };
        ui.resetCamera=[this] { if (!editor_->metaWorld) throw std::logic_error("메타 ResetCamera의 실제 Session 없음");auto& session=*editor_->metaWorld;const auto& camera=client_.GameplayGlobals()->Camera();CameraHomeState state;state.width=client_.GetScreen().Width();state.height=client_.GetScreen().Height();state.challengeType=client_.ChallengeGlobals()->ParticipantType();state.worldWidth=camera.Target().limits[0];state.worldHeight=camera.Target().limits[1];session.ResetCamera(state,[&session,&state](auto,auto) { session.CommitRequestedCamera(state.width,state.height); }); }; //4340d0의 현재 TYPE108/Renderer+48,+4c와 같은 로딩 깊이·497f20/497960을 사용한다.
        return source->RunConnected(selected,ui);
    }
    return source->Run(selected);
}

//getter는 현재 존재하는 실제 장치만 선택하며 이전 World를 호출 전체에 보유하지 않는다.
NativeBattleSource UberGump::CurrentNativeBattleSource() const {
    if (world_) { if (const auto transport=world_->Session().SharedConnectionTransport()) return {transport->SharedNetwork(),transport->MetaSource(),transport}; }
    if (editor_ && editor_->metaTransport) { const auto source=editor_->metaTransport;return {source->SharedNetwork(),source,source}; }
    if (editor_ && editor_->transport) return {MissionNetwork{{},{},{},{},editor_->transport},{},editor_->transport};return {}; //실제 물리가 없으면 정상 State8이 새로 생성한다.
}
// 전투 시작을 처리한다. direct면 바로 실행하고, 아니면 입력원과 현재 Zone 값을 예약해 다음 Poll에서 실행한다.
void UberGump::DispatchNativeBattleStart(NativeBattleSource source,bool direct) {
    if (direct) RunNativeBattleState(std::move(source));else { pendingNativeBattleSource_.emplace(source);pendingNativeBattleZone_=client_.LocalStateGlobals()->State().next[32]; } //다음7의실제token과weak소유권만기억하며즉시Run이나성공flag를합성하지않는다.
}
bool UberGump::NativeBattleStartPending() const { const auto state=client_.LocalStateGlobals()->State();return state.next[0]==7 && pendingNativeBattleSource_.has_value() && state.next[32]==pendingNativeBattleZone_; } //할당token은재사용하지않으므로예전Source를새Guide/LAN요청으로오인하지않는다.
// 현재7은 수신 caller의 동기Run이며 다음Tick의 호스트 command를 합성하지 않는다.
//장기 기본 수신도 동일한 현재 분배기와 Tell 본문을 사용하며 old Meta callback을 보유하지 않는다.
void UberGump::RunNativePacketState() { RunMetaRequestedState(); }
void UberGump::RecreateNativePacketHud() { rawButtons_->RecreateUberRoot(); } //기존67h의 마지막 같은 가상 UI 효과이며 Meta transport를 요구하지 않는다.
void UberGump::RefreshNativePacketInfo() { rawButtons_->Menus()->RefreshMetaNsInfo(*client_.NsInfoGlobals()); } //현재 UI의 같은 실제 NSInfo 자식이며 Meta transport/Session을 선행 요구하지 않는다.
void UberGump::ShowNativePacketTell(std::string_view section) { static_cast<void>(ShowMetaTell(section)); } //실제 HTML 반환 serial을 가짜 성공 응답으로 바꾸지 않는다.
// 현재 상태가 7이면 전투 시작을 바로 실행하고, 그 밖에는 Native 상태 분배기를 준비해 실행한다.
void UberGump::RunMetaRequestedState() { if (client_.LocalStateGlobals()->State().current[0]==7) RunNativeBattleState(CurrentNativeBattleSource());else { EnsureNativeStateDispatcher();editor_->state->Run(); } }
//수신을 보유한 실제 Source만 동기 Run 복귀까지 유지한다. 이전 World는 원래 cleanup에서 실제 반납해야 한다.
void UberGump::RunNativeBattleState(NativeBattleSource source) { EnsureNativeStateDispatcher();editor_->state->RunStarting([this,source] { LoadNativeBattleWorldBody(source); }); }
// Native State의 현재 Zone token만 입력으로 사용하며 LAN 대기실 ACK를 요구하지 않는다.
void UberGump::LoadNativeBattleWorldBody(NativeBattleSource source) {
    nativeBattleStart_=std::make_shared<GeneralBattleStartRequest>();nativeBattleStart_->nativeState=true;nativeBattleStart_->textAddress=true;LoadGeneralBattleWorldBody(nativeBattleStart_,std::move(source),std::nullopt);
}
