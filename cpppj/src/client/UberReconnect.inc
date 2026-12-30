// 실제 일반 입력/Poll 경계에서만 저장 reader와 서버 선택을 실행한다.
namespace { struct RecoveryReadRejected {}; } // 검증 거절만 Native 복구 본문 밖으로 전달하고 소켓/인수를 시작하지 않는다.
// 저장 파일을 쓸지에 따라 전투 재접속을 요청해 저장 상태를 읽고 서버를 고른다. 연결 callback 밖에서만 부른다.
void UberGump::RequestBattleReconnect(bool reloadFile) {
    if (world_ && world_->Session().ConnectionCallbackActive()) throw std::logic_error("재접속 부모는 연결 callback 밖에서 실행해야 함");auto& local=*client_.LocalStateGlobals();auto& subscribers=*client_.SubscriberGlobals();o::BattleReconnectHooks hooks;
    std::uint32_t remoteSubscriber{}; // 원문이 정상으로 선택한 후보 ID만 저장하며 주소/Player를 재검색하지 않는다.
    hooks.remoteSelected=[&remoteSubscriber](auto,auto subscriber) { remoteSubscriber=subscriber; }; // 선택 통지에서는 원문 상태/연결을 변경하지 않는다.
    hooks.battleFinished=[this] { return world_ && world_->Session().BattleFinished(); };hooks.closeAll=[this] { client_.ConnectionGlobals()->CloseAll(); };hooks.readSaved=[this] { auto& recovery=client_.LanRecovery();static_cast<void>(recovery.ReadSaved(modLanBattle_,lanBattleId_,lanBattleRoutes_));if(recovery.Absent())recovery.Reject("missingNativeCheckpoint");if(recovery.Rejected())throw RecoveryReadRejected{}; };
    const bool ownsBattle=world_&&client_.SurfaceStorage()->ownerMode.battle&&!mission_&&world_->Session().LocalConnectionReady(); // 현재 Native 전투 World를 보유한 인수만 허용한다.
    hooks.takeServer=[this,ownsBattle] { if(!ownsBattle){client_.LanRecovery().Reject("coldRecoveryRequiresLivePeer");throw RecoveryReadRejected{};}if (!world_) throw std::logic_error("현재15 서버 인수의 실제 World 없음");world_->Session().TakeServerForState(); };
    hooks.deleteSaved=[this] { if(world_)world_->Session().RetireRecovery();client_.LanRecovery().ClearPrepared();static_cast<void>(DeleteSavedStateFile(client_.GameDirectory(),client_.StaticStrings()->FileNames(),client_.UserSavedStateFile())); };
    hooks.setHandle=[this](auto name) { client_.Configuration().Set("fort.mySubHandle",o::DecodeDisplayText({reinterpret_cast<const std::uint8_t*>(name.data()),name.size()})); }; // 설정만 UTF-8로 변환하고 Native 현재64BYTE는 표시 부호화를 유지한다.
    hooks.gamePort=[this] { return client_.GameplayGlobals()->GameServerPort(); }; //서버 이전도 설정/메타/일반 로그인의 같은 현재005318e8을 조회한다.
    hooks.localSp=[this] { const auto& player=client_.GameplayGlobals()->player;return player.playerKnown ? std::bit_cast<float>(client_.SpGlobals()->Store().Get(player.battleOwner)) : 0.0F; };
    hooks.log=[this](auto text) { client_.WriteDiagnosticLog(0x1d,text); };hooks.checking=[this] { return client_.GameplayGlobals()->AiDebug().Checking()!=0; };hooks.assertion=[this](auto expression,auto line) { client_.SurfaceStorage()->AssertDisplay(expression,".\\State.cpp",line); };
    hooks.serialAlive=[this](auto serial) { return rawButtons_->SerialGump(serial)!=0; };
    hooks.tellNotRestart=[this] { //004cf960→cf730의 일반 Tell/현재이름·param·전체 HTML을 사용하며 내장4c8f60으로 대체하지 않는다.
        const auto result=ShowTellInConfig(client_.HtmlWindowGlobals()->tell,"NotRestart",0,client_.Configuration(),[this](auto section)->std::optional<std::string> { return mission_ ? mission_->Section(section) : std::nullopt; },[this](auto body,auto mode,auto width,auto height) { return rawButtons_->Menus()->ShowHtmlWindow(LoadingHtmlContext({mission_ ? 85 : 0,0,client_.GetScreen().Width(),client_.GetScreen().Height()}),FontBytes(body),mode,width,height); });
        if (!result.found) client_.WriteDiagnosticLog(0x1d,"TELL cannot find \"NotRestart\".\n");rebuild_=true;return result.serial;
    };
    const auto beforeCurrent=local.State().current; // cold 인수 검증 거절은 이미 작성된 current15를 다음 프레임에 남기지 않는다.
    bool remote=false;try{remote=o::ReconnectBattle(reloadFile,{local.State(),local.AbortPending(),local.ScriptBreak(),local.SourceType(),subscribers.MySubscriber(),local.RestoreOwner(),local.RestoreSubscriber(),local.PreviousHandle(),subscribers.Handle(),local.NoRestartSerial(),[this] { return std::span<const std::uint8_t>(client_.PlayerRecords()->Records()); }},hooks);}catch(const RecoveryReadRejected&){local.State().current=beforeCurrent;local.State().next[0]=0;state_.Post({"ModRecoveryFailed",{}});static_cast<void>(client_.LanRecovery().TakeFailure());return;}
    if (remote) QueueReconnectBattleWorld(remoteSubscriber); // 원문이 이 호출에서 실제 작성한 요청만 다음 호스트 Tick에 인계한다.
}
// 기존 대기실 시작을 반납한 뒤에도 원문이 작성한 전체 다음 상태/Zone 값은 보존한다.
void UberGump::QueueReconnectBattleWorld(std::uint32_t remoteSubscriber) {
    const auto prepared=client_.LanRecovery().Prepared();const auto routes=prepared?prepared->routes:lanBattleRoutes_; // 다음 State7 정리가 현재 World의 소유권을 반납하기 전에 불변 사본을 캡처한다.
    if (!lan_) lan_=std::make_unique<LanRuntime>();auto& local=*client_.LocalStateGlobals();auto next=local.State().next;const auto zonePending=local.ZonePending();CloseLanLobby();if(routes)next[31]=routes->Resolve(remoteSubscriber,next[31]);local.State().next=next;local.ZonePending()=zonePending;if (state_.Pending()) throw std::logic_error("다른 호스트 전환 대기 중 복구State7 인계"); // 경로가 없으면 원문의 포트와 후보/주소를 그대로 유지한다.
    auto request=std::make_shared<GeneralBattleStartRequest>();request->routes=routes;request->reconnect=true;if(prepared){request->recovery=std::make_shared<LanRecoveryCapsule>(*prepared);request->mods=prepared->frozen;request->modBattleId=prepared->battleId;request->recoverySource=modLanBattle_;}client_.LanRecovery().ClearPrepared();const auto& handle=client_.SubscriberGlobals()->Handle();const auto end=std::find(handle.begin(),handle.end(),0);if (end==handle.end()) throw std::logic_error("복구 현재 이름의 실제 NUL 누락");request->handle.assign(reinterpret_cast<const char*>(handle.data()),static_cast<std::size_t>(end-handle.begin()));
    LanLobbyBattle battle;battle.routes=routes;battle.gamePort=next[31];lan_->battle=std::move(battle);lan_->start=std::move(request);state_.Post({"LoadLanBattleWorld",{}}); // 새 명단/이미지/주소/Zone 표식을 합성하지 않고 실제 saved 문자열을 State8이 읽는다.
}
// 영상 갱신 잠금 없는 Client 프레임에서 같은 수신표/현재 role을 읽으며 World 교체는 다음 Tick에 맡긴다.
void UberGump::PollConnectionHealth() {
    if (world_ && world_->Session().ConnectionCallbackActive()) throw std::logic_error("연결 감시의 callback 재진입");auto& activity=*client_.ConnectionActivityGlobals();o::ConnectionHealthHooks hooks;
    hooks.connectionExists=[this](auto id) { return client_.ConnectionGlobals()->Cleanup().transceivers[id]!=0; };hooks.wallSeconds=[this] { return client_.WallSeconds(); };hooks.frameWallSeconds=[this] { return client_.Time().wall; };hooks.frameNumber=[this] { return static_cast<std::uint32_t>(client_.Time().number); };
    hooks.sendHeartbeat=[this](auto broadcast) { if (!world_) throw std::logic_error("활동 송신의 실제 World 없음");world_->Session().SendConnectionHeartbeat(broadcast); };hooks.battleFinished=[this] { return world_ && world_->Session().BattleFinished(); };
    hooks.status=[this](auto kind,auto player) { warnings_->BattleStatus(static_cast<std::int32_t>(kind),static_cast<std::int32_t>(player),0);rebuild_=true; };hooks.saveServerFailure=[this] { if (!world_) throw std::logic_error("서버 장애 저장의 실제 World 없음");world_->Session().SaveServerFailure(); };
    if (o::PollConnectionHealth({client_.LocalStateGlobals()->State().phase,activity.HeartbeatEnd(),client_.GameplayGlobals()->Authority()->server,client_.GameplayGlobals()->player.battleOwner,activity.AutoRestart(),activity.Tables(),[this] { return std::span<const std::uint8_t>(client_.PlayerRecords()->Records()); }},hooks)) RequestBattleReconnect(false);
    if (world_) world_->Session().RunConnectionLoginTimer(); //439add의 빈4437f0 뒤439ae3의 같은 타이머 호출이다.
}
