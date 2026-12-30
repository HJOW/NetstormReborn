// 같은 UberGump의 실제 장기 화면/지도 전역과 전체 HUD 설치를 연결한다.
struct UberGump::HudRuntime {
    std::int32_t width{},height{},left{},top{},mapWidth{},mapHeight{}; // 실제 화면/지도 원점·폭높이를 같은 도킹 몸체가 쓴다.
    std::uint32_t boundMinimap{}; //현재 World에 실제 Pop/Unpop을 연결한 미니맵 토큰이며 새 생성의 토큰과 구별한다.
    std::function<std::uint32_t()> createMinimap; //원본4815b0의 같은 공장을 최초 HUD와 독립 ToggleMinimap이 공유한다.
    float chatY{}; // 이전 채팅 위치이며 표시/전체 갱신 DWORD는 Client의 같은 실제 owner를 직접 빌린다.
    std::array<float,4> floatRect{};ScreenRect leftBottom{}; // 정수 지도LTRB는 공통 GumpTree 소유자를 직접 빌리고 float/제외 영역만 여기에 둔다.
    std::string paletteProbe;bool paletteFound{}; // 실제 고정9인자 경로의 현재 결과와 파일 존재 관측이다.
};
// 현재 실제 네 공장과 같은 등록표의 전체 루트를 설치한다. State1의 원문 정리/prefix를 대신하지 않는다.
void UberGump::EnsureHudFactories() {
    if (client_.Assets().Edition()!=o::OriginalEdition::Patch1078) throw std::logic_error("State HUD 전체 공장의 실제 PATCH 판본 필요");
    if (!hud_) hud_=std::make_unique<HudRuntime>();auto& value=*hud_;
    value.width=client_.GetScreen().Width();value.height=client_.GetScreen().Height();
    auto& menus=*rawButtons_->Menus();
    if (!rawButtons_->UberRoot()) {
        RawBackgroundGifContext gif;gif.files=&client_.Files();gif.config=&client_.Configuration();
        gif.dispatch=[this](auto event,auto first,auto second) { client_.Input().Push(event,std::bit_cast<std::int32_t>(first),std::bit_cast<std::int32_t>(second)); };
        menus.EnableBackgroundGifs(std::move(gif));
        RawUberRootContext context{{value.width,value.height,client_.GameplayGlobals()->FullDeck(),value.left,value.top,value.mapWidth,value.mapHeight,value.floatRect,rawButtons_->MapViewRect(),value.leftBottom,client_.GameplayGlobals()->MapRevision(),value.chatY},{},{},{},{},{}};
        context.poll=[this](auto code) { return client_.Poll(code); };context.cursor=[this](auto cursor) { client_.GetCursor().Set(static_cast<int>(cursor)); };
        context.root.read=[this](auto address) -> std::uint32_t { switch (address) {
            case 0x5949d0:return rawButtons_->Minimap() ? rawButtons_->Minimap()->RootToken() : 0U; //현재 표시 포인터는 닫힌 옛 도킹 자식과 구별한다.
            case 0x5411c8:return static_cast<std::uint32_t>(client_.Assets().Find("fortGump").block+o::kFirstAssetTypeNumber);
            case 0x565e70:return static_cast<std::uint8_t>(htmlGlobals_.background[0]);
            case 0x531860:return static_cast<std::uint32_t>(client_.GetScreen().Width());case 0x531864:return static_cast<std::uint32_t>(client_.GetScreen().Height());
            case 0x540cec:return 0x503c8b;case 0x540cf8:return 0x508ab4;case 0x542a04:return 0x020000c4U;
            default:throw std::logic_error("전체 Uber 실제 Client 전역 미연결:"+std::to_string(address));
        } };
        context.root.type=[this](auto type) { if (type>=client_.Assets().TypeTable().Types().size()) throw std::out_of_range("전체 Uber 실제 TYPE 범위");return 0x100000U+type; };
        context.root.createMinimap=[this] { auto& mini=rawButtons_->ConstructMinimap(client_.SurfaceStorage(),RawMinimapHooks{
            [this] { const auto& camera=client_.GameplayGlobals()->Camera().Snapshot();return MinimapGeometryView{camera.worldBits,rawButtons_->MapViewRect(),camera.cellPixels[0],camera.cellPixels[1]}; },[this](auto x,auto y) { if (!world_) throw std::logic_error("미니맵 중심 입력의 현재 월드 미연결");world_->CenterCamera(x,y); },[this](auto x,auto y) { if (!world_) throw std::logic_error("미니맵 선택 이동의 현재 월드 미연결");world_->MoveFromMinimap(x,y); },
            [this] { return client_.GameplayGlobals()->selection.mode; },[this] { return client_.Poll(0xffff); }});return mini.RootToken(); };
        value.createMinimap=context.root.createMinimap;
        context.root.createProduction=[this] { auto& panel=rawButtons_->ConstructProduction(ProductionControlContext{client_.SurfaceStorage(),client_.GameplayGlobals(),client_.PlayerRecords(),*missionOptions_,client_.SpGlobals(),client_.ColorSortInput()->OwnerTables()},client_.Assets(),RawProductionHooks{
            [this] { return client_.WallSeconds(); },[this](auto name) { client_.WorldAudio().Sounds().PlayByName(name,0,0,0,0,0); },[this](auto name) { state_.Post({"Tell",std::string(name)}); },
            [this](auto key,std::int32_t fallback) { client_.Configuration().ReadInt(key,fallback);return fallback; },[this](auto key) { return FontBytes(client_.Translate(o::DecodeOriginalText({reinterpret_cast<const std::uint8_t*>(key.data()),key.size()}))); },
            [this](const InventoryItemNode& item,ScreenPoint point,const std::function<bool(o::Sid)>& affordable) { if (!world_ || !objectMenus_) throw std::logic_error("생산 정보 입력의 현재 월드 미연결");return objectMenus_->OpenProduction(*world_,item,point,affordable); },
            [this](auto code) { return client_.Poll(code); },[this](auto cursor) { client_.GetCursor().Set(static_cast<int>(cursor)); },[this] { return client_.Time().game; }});return panel.RootToken(); };
        context.root.createKnowledge=[this] {
            RawNsInfoContext data;data.globals=client_.NsInfoGlobals();data.challenge=client_.ChallengeGlobals();data.gameplay=client_.GameplayGlobals();data.storage=client_.SurfaceStorage();
            data.read=[this](auto address) { if (address==0x5411c8U) return static_cast<std::uint32_t>(client_.Assets().Find("fortGump").block+o::kFirstAssetTypeNumber);if (address==0x5bec3cU) return client_.GetScreen().Colors().basic[8];if (address==0x5bec2cU) return client_.GetScreen().Colors().basic[7];if (address==0x5b5e58U) return client_.GetScreen().Colors().basic[1];if (address>=0x5accfcU && address<=0x5acd18U && !(address&3U)) return client_.GetScreen().Colors().named.at(42U+(address-0x5accfcU)/4U).index;if (address>=0x5c78b0U && address<=0x5c78ccU && !(address&3U)) return client_.GetScreen().Colors().named.at(50U+(address-0x5c78b0U)/4U).index;if (address==0x59afd8U) return client_.GetScreen().Colors().basic[5];if (address==0x5c78d0U) return client_.GetScreen().Colors().named.at(36).index;if (address==0x5c85c8U) return client_.LocalStateGlobals()->MetadataMode();throw std::out_of_range("전체 Uber NSInfo 현재 전역"); };
            data.translate=[this](auto text) { return FontBytes(client_.Translate(text)); };data.substitute=[this](std::string_view text) { return FontBytes(client_.Configuration().SubstituteLocal(o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(text.data()),text.size()}))); };data.storeText=[this](auto text) { return client_.ChatWindowGlobals()->Store(text); };
            data.text=[this](auto token) -> std::string_view { return client_.ChatWindowGlobals()->strings.at(token); };BindClientMetaPlayerMenu(data,client_,*rawButtons_->Menus());BindMetaNsInfoInput(data);return rawButtons_->ConstructNsInfo(std::move(data));
        };
        context.root.createChat=[this] { return rawButtons_->Menus()->CreateChatWindow(MakeChatContext()); }; // 실제 UI만 생성하며 시간 알림과 같은 현재 제출 장치를 쓴다.
        context.root.refreshTechnology=[this] { RefreshClientChatRankPrefix(client_,client_.Assets(),*client_.SurfaceStorage()); }; // Fort Technology와 같은 실제 현재 manager/Core/아이콘을 사용한다.
        context.root.translate=[this](auto text) { return client_.ChatWindowGlobals()->Store(FontBytes(client_.Translate(text))); };
        context.root.help=[this](auto token,auto text) { rawButtons_->Menus()->SetHelpText(token,client_.ChatWindowGlobals()->strings.at(text)); };
        context.root.helpWord=[this](auto token,auto text) { rawButtons_->Menus()->SetHelpWord(token,text); };
        context.root.savedMessage=[] { return 0x565e70U; };context.root.equalText=[this](auto token,auto text) { if (token!=0x565e70U) throw std::logic_error("Uber 실제 메시지 주소 불일치");return o::AsciiLower(HtmlBackgroundName(htmlGlobals_))==o::AsciiLower(text); };
        context.root.constructMessage=[this](auto token,auto name) { if (name!=0x565e70U) throw std::logic_error("Uber 실제 배경 이름 주소 불일치");rawButtons_->Menus()->BackgroundGifs()->Backend().Construct(token,HtmlBackgroundName(htmlGlobals_)); };
        context.root.formatMessage=[this](const std::array<std::uint32_t,9>& expression) {
            const std::array<std::uint32_t,9> expected{0xfffffffeU,0x503c8bU,0xfffffffeU,0x508ab4U,0xfffffffdU,0x565e70U,0xfffffffcU,0x51501cU,0}; // 보호PE의 빈 root/d/현재 이름/.col이다.
            if (expression!=expected) throw std::logic_error("Uber 고정 팔레트 경로의 실제 원문 인자 변경");
            const std::array<o::FileNamePart,4> parts{{{-2,""},{-2,"d"},{-3,HtmlBackgroundName(htmlGlobals_)},{-4,"col"}}}; // 같은9인자를 전체 원문 작성기의 네 부품으로 전달한다.
            const auto path=client_.StaticStrings()->FileNames().Format(parts);hud_->paletteProbe=path;return client_.ChatWindowGlobals()->Store(path);
        };
        context.root.testMessage=[this](auto token) -> std::uint32_t { const auto& path=client_.ChatWindowGlobals()->strings.at(token);hud_->paletteFound=client_.Files().TryRead(path).has_value();std::clog<<"Uber palette probe "<<path<<" exists "<<hud_->paletteFound<<'\n';return hud_->paletteFound ? 1U : 0U; }; // 실제 VFS 조회 결과만 조건으로 사용하며 없는 파일을 만들지 않는다.
        context.root.visitMessage=[this](auto token) { const auto& text=client_.ChatWindowGlobals()->strings.at(token);const std::span<const std::uint8_t> name{reinterpret_cast<const std::uint8_t*>(text.c_str()),text.size()+1};client_.ChangeFortPalette(name); }; // 원문이 선택한 같은 메시지 포인터로 실제 전체 부모를 호출한다.
        context.root.messageEvent=[this](auto token,auto event,auto first,auto second) { rawButtons_->Menus()->BackgroundGifs()->Backend().SetEvent(token,event,first,second); };
        context.dock.invalidate=[this](auto left,auto top,auto width,auto height,auto flags) { client_.GetRenderer().Invalidate({left,top,left+width,top+height},flags); };
        context.dock.finishResize=[this] { worldRedraw_=1;if (world_) world_->Resize(hud_->width,hud_->height);rebuild_=true; };
        context.dock.chatVisible=[this](bool visible) { const auto token=client_.ChatWindowGlobals()->window.current;rawButtons_->Menus()->ChatGeometryBackend()->SetHelperVisible(token,visible); };
        context.dock.chatInput=[this](bool visible) { const auto token=client_.ChatWindowGlobals()->window.current;rawButtons_->Menus()->ChatGeometryBackend()->SetInputVisible(token,visible); };
        rawButtons_->EnableUberRoot(std::move(context));
    }
}
//004666d0/004662b0의 실제 UI 자식을 분리해 Native 부모 순서에서 각각 호출한다.
void UberGump::KillGumpsForState() { rawButtons_->KillStateGumps(); }
// 실제 scalar 정리 뒤 호스트 페이지 캐시만 비운다. Native State/요새/Player 값은 쓰지 않는다.
void UberGump::CleanupGumpsForState() {
    if (rawButtons_->CleanupGumps()) rebuild_=true;
    page_={};labels_.clear();actions_.clear();input_.SetControls({});controlsChanged_=false; //실제 정리로 사라진 버튼의 호스트 별칭도 반납하며 이전 MainMenu를 재생성하지 않는다.
}
// State004c77c0의 원문 전체 공장/기존 자식 이동만 수행한다. 일반 mode3·World 통지를 추가하지 않는다.
void UberGump::ReplaceHudForState() {
    EnsureHudFactories();rawButtons_->UberRoot()->Replace();hud_->boundMinimap=0;rebuild_=true;
}
// Native0043dad0은 실제 현재 serial과 공통 노드에만 동작한다. Session/SP 조회를 요구하지 않는다.
void UberGump::RefreshStormPower() { rawButtons_->RefreshStormPower(); }
//00466280은 현재 루트에 원문 자식 우선 GumpInput/숨김포함1로 현재 HUD 명령을 보낸다.
void UberGump::ApplyHudModeForState(std::uint32_t mode) { rawButtons_->NotifyHudMode(client_.LocalStateGlobals()->HudModeCommand(),mode); }
// 현재 모드/ID/팔레트는 장치 호출 위치에서 읽고 미설치 월드를 임의 기본 관계표로 바꾸지 않는다.
std::uint32_t UberGump::ReadChatGlobal(std::uint32_t address) {
    if (address>=0x595200U && address<0x595200U+81U*4U && !(address&3U)) return client_.PlayerRecords()->Alliances()[(address-0x595200U)/4U];
    if (address>=0x52f81eU && address<0x52f827U) { if (!world_) throw std::logic_error("Chat 관계 관전자의 현재 월드 없음");return world_->Session().HiddenPlayers()[address-0x52f81eU]; }
    switch (address) {
    case 0x540c74:return client_.CurrentSubscriber();case 0x540c70:return client_.GameplayGlobals()->player.battleOwner;
    case 0x594fb8:return client_.SurfaceStorage()->ownerMode.fort;case 0x594fbc:return client_.SurfaceStorage()->ownerMode.battle;case 0x594fc8:return client_.SurfaceStorage()->ownerMode.challenge;
    case 0x548740:return client_.ChatWindowGlobals()->window.current;case 0x548710:return client_.ChatWindowGlobals()->receivedMask;case 0x548748:return client_.ChatWindowGlobals()->newsTime;
    case 0x5ca92c:return rawButtons_->ChatAlertSerial();case 0x5b5dd8:return rawButtons_->Menus()->ChatMessageColor();
    case 0x52edf6:return 0x41;case 0x544c5c:return 0; // 보호 PE의 같은 초기 종류 BYTE와 store 없는 BSS 길이다. 실제 송신 observer가 최종 길이를 확정한다.
    default:throw std::out_of_range("실제 Chat 전역 조회 미연결:"+std::to_string(address));
    }
}
// 일반 수신은 실제 UI/장기 상태만 빌리며 packet을 새 문자열 로그로 우회하지 않는다.
void UberGump::ReceiveNativePacketChat(std::span<std::uint8_t> packet) { ReceiveChatMessage(packet); } //공통 등록표는 공개 입구만 사용하며 실제 필터/로그/HTML 본문은 같은 기존 처리기다.
// 수신한 채팅 패킷을 차단 목록과 설정을 조회하는 훅과 함께 채팅 처리기에 넘긴다.
void UberGump::ReceiveChatMessage(std::span<std::uint8_t> packet) {
    ChatReceiveHooks hooks;hooks.read=[this](auto at) { return ReadChatGlobal(at); };
    hooks.ignored=[this](auto subscriber) { const auto& rows=client_.ChatWindowGlobals()->ignored;return std::find(rows.begin(),rows.end(),subscriber)!=rows.end(); };
    hooks.config=[this](auto key) { std::int32_t value{};if (!client_.Configuration().ReadInt(key,value)) { // 실제 등록된 설정을 조회하되 ReadInt의 동일 값/반환0과 누락을 구별한다.
        std::string text;if (!client_.Configuration().ReadString(key,text)) throw std::logic_error("Chat 수신의 실제 옵션 누락:"+std::string(key));
    }return value; };
    hooks.owner=[this](auto subscriber) { const auto name=world_ ? world_->Session().CurrentHandle() : std::string_view(mapUserName_);return FindClientChatSenderOwner(client_,*client_.SurfaceStorage(),name,subscriber); };
    hooks.wake=[this](auto serial) { static_cast<void>(rawButtons_->PulseRegisteredIfIdle(serial)); };hooks.sound=[this](auto file) { client_.WorldAudio().Sounds().PlayByName(file,0,0,0,0,0); };
    hooks.append=[this](auto chat,auto text,auto context) { rawButtons_->Menus()->AppendChatLog(chat,text,context); };hooks.show=[this] { rawButtons_->Menus()->ShowChatWindow(); };
    hooks.setNewsTime=[this](auto stamp) { client_.ChatWindowGlobals()->newsTime=stamp;SaveClientSystemNewsTime(client_); }; //원문00548748 store→현재 서버별 설정 해석/변경 알림이다.
    hooks.news=[this](auto body,auto width,auto height) { static_cast<void>(rawButtons_->Menus()->ShowHtmlWindow(LoadingHtmlContext(CurrentMapView()),body,0,width,height));rebuild_=true; }; //004cf550(text,400,30)은 기존 HTML/serial 수명을 사용하며 새 Pause/별도 창을 합성하지 않는다.
    hooks.log=[this](auto level,auto text) { client_.WriteDiagnosticLog(std::bit_cast<std::int32_t>(level),text); };DispatchChatPacket(packet,hooks);
}
// 현재 실제 World와 같은 초기 생성물을 연결하고 기존 미션 HUD mode3/팔레트·도킹을 유지한다.
void UberGump::InstallHud() {
    if (!world_ || client_.Assets().Edition()!=o::OriginalEdition::Patch1078) return;EnsureHudFactories();
    if (!rawButtons_->UberRoot()->Current()) {
        ReplaceHudForState(); //원문 State 정리가 이미 만든 실제 루트도 아래 첫 World 대여에서 같은 도킹을 수행한다.
    }
    rawButtons_->UberRoot()->Reflow(); // 같은 기존 구분선/등록/드래그 위치를 화면 장치 크기 전환에서도 유지한다.
    rawButtons_->Production()->SetPalette(client_.GetScreen().Palette(),client_.ColorSortInput()->Logical());
    if (auto* current=rawButtons_->Minimap()) {
        current->SetPalette(client_.GetScreen().Colors());const auto minimap=current->RootToken();
        if (hud_->boundMinimap!=minimap) { if (!hud_->boundMinimap && !client_.GameplayGlobals()->world.editor) rawButtons_->HandleGump(rawButtons_->RootToken(),0x0200003dU,3,0);current->BindWorld(world_->Session().Core());hud_->boundMinimap=minimap; } //첫 World 대여만 mode3으로 도킹한다. 독립 재생성은 원본100,100·128크기를 유지한다.
    }
    world_->BindMapView([this] { return rawButtons_->MapViewRect(); }); // 현재 지도 영역의 같은 저장소를 표시/미니맵/선택/음향에서 읽는다.
}

// 창 생성 여부와 무관하게 같은 현재 Client/World를 읽는 실제 제출 장치다.
RawChatWindowContext UberGump::MakeChatContext() {
            RawChatWindowContext data;data.globals=client_.ChatWindowGlobals();data.commands=client_.DotCommandGlobals();data.editor.now=[this] { return client_.WallSeconds(); };
            BindTextClipboard(data.editor,textClipboard_); //공통 TextEntry가 처음 생성될 때 같은 장치를 설치하고 Console/벽시계 문맥은 보존한다.
            data.translate=[this](auto text) { return FontBytes(client_.Translate(text)); };data.storeText=[this](auto text) { return client_.ChatWindowGlobals()->Store(text); };
            data.text=[this](auto token) -> std::string_view { return client_.ChatWindowGlobals()->strings.at(token); };
            BindClientChatRecipients(data,client_,client_.SurfaceStorage(),[this]() -> std::string_view { return world_ ? world_->Session().CurrentHandle() : std::string_view(mapUserName_); }); //목록과같은장기현재이름을매조회빌리고Session교체전주소를캡처하지않는다.
            const auto name=[this]() -> std::string_view { return world_ ? world_->Session().CurrentHandle() : std::string_view(mapUserName_); }; // 현재 소유 이름의 실제 NUL 포함 물리를 송신 동안 빌린다.
            auto packet=MakeClientChatPacketHooks(client_.ChatManagerGlobals());packet.currentName=[name]() -> std::span<const std::uint8_t> { const auto text=name();return {reinterpret_cast<const std::uint8_t*>(text.data()),text.size()+1}; };
            packet.read=[this](auto address) { return ReadChatGlobal(address); };packet.send=[this](auto target,auto bytes) { if (!world_) throw std::logic_error("일반 Chat 송신의 현재 실제 월드 없음");world_->Session().SendMutableLocalPacket(target,bytes); };
            packet.log=[this](auto level,auto text) { client_.WriteDiagnosticLog(std::bit_cast<std::int32_t>(level),text); };
            const auto zero=std::make_shared<std::array<std::uint8_t,20>>();packet.zeroAddress=[zero] { zero->fill(0);(*zero)[0]=2; }; //004e0cd0("0.0.0.0",0)의 같은 IPv4 주소를 DNS/소켓 없이 구성한다.
            packet.localReceive=[this,zero](auto bytes) { if ((*zero)[0]!=2) throw std::logic_error("Chat 로컬 fallback의 현재 zero 주소 없음");ReceiveChatMessage(bytes); };
            BindClientChatMessage(data,client_,client_.SurfaceStorage(),name,std::move(packet));BindClientChatSubmit(data,client_,*rawButtons_->Menus()); // 실제 say/조합/원시 패킷→동일 로컬 큐와 clear/quit/서식을 함께 연결한다.
            data.read=[this](auto address) -> std::uint32_t { switch (address) {
                case 0x594fc8:return client_.SurfaceStorage()->ownerMode.challenge;case 0x594fbc:return world_ ? world_->Session().BattleActive() : 0U;
                case 0x548714:return client_.ChatManagerGlobals()->Current();case 0x563e38:return rawButtons_->RootToken();
                case 0x5cae94:return std::bit_cast<std::uint32_t>(client_.GameplayGlobals()->cursor.screenX);case 0x5cae98:return std::bit_cast<std::uint32_t>(client_.GameplayGlobals()->cursor.screenY);
                case 0x542944:return 0x02000094U;default:throw std::logic_error("Chat 실제 Client 전역 미연결:"+std::to_string(address));
            } };
            data.config=[this](auto key) { return client_.Configuration().GetInt(key); };data.quit=[this](auto event,auto first,auto second) { client_.Input().Push(event,std::bit_cast<std::int32_t>(first),std::bit_cast<std::int32_t>(second)); };
    return data;
}

// 기존 장기 메뉴 이름과 현재 Session 이름의 원래 선택을 알림에서도 공유한다.
std::string_view UberGump::CurrentHandle() const { return world_ ? world_->Session().CurrentHandle() : std::string_view(mapUserName_); }
// 원문42f430은 Chat 창 유무로 임의 생략하지 않는다. 현재 일반 제출 경계가 원래 관문을 판정한다.
void UberGump::SubmitMonitorChat(std::string_view format,std::string_view line) {
    auto context=MakeChatContext();const auto owner=client_.ChatManagerGlobals();SubmitTemporaryChatFormat(owner->Current(),format,line,client_.Edition(),{[owner](auto token) { return owner->Bytes(token); },context.sendChat});
}
