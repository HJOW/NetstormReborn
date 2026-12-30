// 11.01 AI 자금 정책을 실제 Session/58h/생산 조각/Kernel 완료 경로로 검사한다.
namespace { // 기존 CampaignSession 검사 장치와 같은 실제 저장소를 사용한다.
// 원문 AI 생성 입력에 예산만 명시하고 실제 송신/완료 로그를 관찰한다.
RawCampaignSessionServices AiFundsServices(SessionServicesFixture& external,std::vector<std::vector<std::uint8_t>>& packets,std::size_t& completions) {
    auto services=external.Services();
    services.ai.allocationBytes=[](auto bytes) { std::fill(bytes.begin(),bytes.end(),std::uint8_t{0x71}); };
    services.ai.participation.clearChat=[](auto) {};services.ai.participation.addChat=[](auto,auto,auto) {};services.ai.localTransport=[] { return true; };
    services.ai.assertion=[](std::string_view text) { throw std::logic_error(std::string(text)); };
    services.carrierRequest=[&packets](auto target,std::span<const std::uint8_t> bytes) { CHECK(target==9);packets.emplace_back(bytes.begin(),bytes.end()); };
    services.player.log=[&external,&completions](auto,std::string_view text) { ++external.notices;if (text=="Upgrading!\n") ++completions; };
    return services;
}
// 생산 초기 설정은 지갑과 독립 표시 SP를 같은 명시 예산으로 시작한다.
std::uint32_t FundsAi(RawCampaignSession& session,std::uint32_t owner,std::uint32_t amount) {
    session.SetSp(owner,static_cast<float>(amount));auto settings=SessionAiSettings("Funds AI","sunWalker;sunCannon");Put(settings,0x22c,amount);return session.CreateAi(owner,settings);
}
// 송신한 원문을 실제 공통58h 등록/수신에 넣고 처리 결과를 확인한다.
void ReceiveFundsUpgrade(RawCampaignSession& session,const std::vector<std::uint8_t>& packet) {
    PacketDispatchHooks hooks;hooks.now=[] { return 19U; };hooks.record=[](auto&,auto,auto) {};hooks.terminate=[](auto&) {};hooks.close=[](auto&) {};hooks.release=[](auto&) {};
    RawPacketDispatch dispatch(OriginalEdition::Patch1078,hooks);session.RegisterFactoryResearchCommands(dispatch);PacketConnection connection;connection.sender=0xffffffffU;CHECK(dispatch.Dispatch(connection,packet));
}
}

TEST_CASE(CampaignSession_AiFundsUpgradeBoundariesAndCompletionChargeOnce) { // 부족/정확/초과 경계와 실제 완료의 재청구 부재다.
    const auto& assets=netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078);
    for (const int margin:{-1,0,1}) { // 각 경계는 새 실제 월드에서 시작해 앞선 완료/큐의 영향을 받지 않는다.
        SessionServicesFixture external;std::vector<std::vector<std::uint8_t>> packets;std::size_t completions{};
        auto fort=FortTemplate::Parse(assets.files.Read("d/masterofwhirligigs.fort"),assets.game.TypeTable());RawCampaignSession session(assets.game,assets.files,std::move(fort),"masterofwhirligigs",AiFundsServices(external,packets,completions));session.Load();
        auto core=session.Core();const auto factory=InputFactory(session);CHECK(factory.value);if (!factory.value) continue;
        const auto cost=session.HitPoints().TypeCostUnits(core.pool.Slot(factory)[10]);CHECK(cost>0);const auto budget=static_cast<std::uint32_t>(cost+margin);const auto token=FundsAi(session,2,budget);CHECK(token);
        const auto human=session.Sp(1);session.RequestFactoryUpgrade(factory);
        if (margin<0) { CHECK(packets.empty() && !session.FactoryUpgrading(factory) && session.AiMoney(2)==static_cast<std::int32_t>(budget) && session.Sp(2)==static_cast<float>(budget));continue; }
        CHECK(packets.size()==1);if (packets.empty()) continue;ReceiveFundsUpgrade(session,packets.front());
        CHECK(session.AiMoney(2)==margin && session.Sp(2)==static_cast<float>(margin));
        ReceiveFundsUpgrade(session,packets.front()); // 중복 수신은 같은 업그레이드의 비용/진행 사건을 늘리지 않는다.
        CHECK(session.AiMoney(2)==margin && session.Sp(2)==static_cast<float>(margin));
        auto* regular=core.processes.FindEvent(factory,3);CHECK(regular);if (!regular) continue;regular->RunFrame();core.processState.now=15;regular->RunFrame();
        CHECK((core.pool.Slot(factory)[11]>>5)==1 && !session.FactoryUpgrading(factory) && completions==1);
        CHECK(session.AiMoney(2)==margin && session.Sp(2)==static_cast<float>(margin) && session.Sp(1)==human);
    }
}

TEST_CASE(CampaignSession_AiFundsUpgradeRechecksWaitingWalletAndRetries) { // 송신 뒤 다른 지출로 부족해진 요청은 차감/완료 없이 다시 대기한다.
    const auto& assets=netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078);SessionServicesFixture external;std::vector<std::vector<std::uint8_t>> packets;std::size_t completions{};
    auto fort=FortTemplate::Parse(assets.files.Read("d/masterofwhirligigs.fort"),assets.game.TypeTable());RawCampaignSession session(assets.game,assets.files,std::move(fort),"masterofwhirligigs",AiFundsServices(external,packets,completions));session.Load();
    auto core=session.Core();const auto factory=InputFactory(session);CHECK(factory.value);if (!factory.value) return;const auto cost=session.HitPoints().TypeCostUnits(core.pool.Slot(factory)[10]);
    const auto token=FundsAi(session,2,static_cast<std::uint32_t>(cost));CHECK(token);session.RequestFactoryUpgrade(factory);CHECK(packets.size()==1);if (packets.empty()) return;
    session.MoneyInputHooks().addOwner(2,-1);ReceiveFundsUpgrade(session,packets.front());CHECK(session.AiMoney(2)==cost-1 && session.Sp(2)==static_cast<float>(cost-1) && !session.FactoryUpgrading(factory) && !completions);
    session.MoneyInputHooks().addOwner(2,1);session.RequestFactoryUpgrade(factory);CHECK(packets.size()==2);if (packets.size()<2) return;ReceiveFundsUpgrade(session,packets.back());
    CHECK(session.AiMoney(2)==0 && session.Sp(2)==0 && core.processes.FindEvent(factory,3));
}

TEST_CASE(CampaignSession_AiFundsUpgradeUsesFactoryOwnerAndChargesTwiceForTwoLevels) { // 서로 다른 AI 지갑과 연속 두 업그레이드의 합계다.
    const auto& assets=netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078);SessionServicesFixture external;std::vector<std::vector<std::uint8_t>> packets;std::size_t completions{};
    auto fort=FortTemplate::Parse(assets.files.Read("d/masterofwhirligigs.fort"),assets.game.TypeTable());RawCampaignSession session(assets.game,assets.files,std::move(fort),"masterofwhirligigs",AiFundsServices(external,packets,completions));session.Load();
    auto core=session.Core();const auto factory=InputFactory(session);CHECK(factory.value);if (!factory.value) return;const auto cost=session.HitPoints().TypeCostUnits(core.pool.Slot(factory)[10]);
    CHECK(FundsAi(session,1,0));CHECK(FundsAi(session,2,static_cast<std::uint32_t>(cost*2)));
    for (std::uint32_t level=1;level<=2;++level) { // 실제 요청/수신과 각15초 완료를 반복하며 완료를 직접 주입하지 않는다.
        session.RequestFactoryUpgrade(factory);CHECK(packets.size()==level);if (packets.size()!=level) return;ReceiveFundsUpgrade(session,packets.back());
        const auto remaining=cost*static_cast<int>(2-level);CHECK(session.AiMoney(2)==remaining);auto* regular=core.processes.FindEvent(factory,3);CHECK(regular);if (!regular) return;regular->RunFrame();core.processState.now=level*15;regular->RunFrame();
        CHECK(static_cast<std::uint32_t>(core.pool.Slot(factory)[11]>>5)==level && completions==level && session.AiMoney(2)==remaining && session.AiMoney(1)==0 && session.Sp(1)==0);
    }
}

TEST_CASE(CampaignSession_AiFundsDeploymentChecksCurrentBudgetBeforeConsumingProduct) { // 실제 생산 조각/건설의 부족/정확/초과 경계다.
    const auto& assets=netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078);
    for (const int margin:{-1,0,1}) { // 조각 상태와 공간을 각 경계마다 새 실제 Session에서 준비한다.
        SessionServicesFixture external;std::vector<std::vector<std::uint8_t>> packets;std::size_t completions{};
        auto fort=FortTemplate::Parse(assets.files.Read("d/thewarbegins.fort"),assets.game.TypeTable());RawCampaignSession session(assets.game,assets.files,std::move(fort),"thewarbegins",AiFundsServices(external,packets,completions));session.Load();auto core=session.Core();
        constexpr std::uint32_t type=133; // 이 공식 미션의 실제 Sun Walker 생산 기술이다.
        const auto cost=session.HitPoints().TypeCostUnits(type);const auto budget=static_cast<std::uint32_t>(cost+margin);const auto token=FundsAi(session,2,budget);CHECK(session.InitializeAi(2));
        const auto priest=Sid{static_cast<std::uint16_t>(session.FindPriestParticipation(2))};CHECK(priest.value);if (!priest.value) continue;const auto raw=core.pool.Slot(priest);const auto ox=static_cast<int>(std::bit_cast<float>(Get(raw,14))),oy=static_cast<int>(std::bit_cast<float>(Get(raw,18)));bool found{};float x{},y{};
        for (int dy=-12;dy<=12 && !found;++dy) { // 실제 MayPlace가 허용하는 빈 좌표를 찾는다.
            for (int dx=-12;dx<=12;++dx) { x=static_cast<float>(ox+dx);y=static_cast<float>(oy+dy);if (session.MayPlaceConstruction({type,0,x,y,0,2,0})) { found=true;break; } } // 좌우 후보를 순서대로 검사한다.
        }
        CHECK(found);if (!found) continue;const auto free=core.pool.FreeCount();const auto body=session.AiMemory().Bytes(token);const auto wallet=Get(body,0x2d8);const auto playerMoney=session.Sp(1);
        CHECK(session.DeployAi(2,type,x,y));
        if (margin<0) CHECK(core.pool.FreeCount()==free && Get(body,0x2d8)==wallet);
        else CHECK(core.pool.FreeCount()<free && session.AiMoney(2)==margin);
        CHECK(session.Sp(1)==playerMoney);
    }
}

TEST_CASE(CampaignSession_AiFundsLocalReconciliationDoesNotChargeWalletAgain) { // 완료 순간의 추가 차감 경로를 실제 로컬 준비 훅에서 검증한다. (CP1573)
    const auto& assets=netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078);SessionServicesFixture external;std::vector<std::vector<std::uint8_t>> packets;std::size_t completions{};
    auto fort=FortTemplate::Parse(assets.files.Read("d/masterofwhirligigs.fort"),assets.game.TypeTable());RawCampaignSession session(assets.game,assets.files,std::move(fort),"masterofwhirligigs",AiFundsServices(external,packets,completions));session.Load();
    auto core=session.Core();const auto factory=InputFactory(session);CHECK(factory.value);if (!factory.value) return;const auto token=FundsAi(session,1,1700);CHECK(token && session.PrepareAi(1));
    const auto before=session.AiMoney(1);AiFactoryProductionHooks effects;effects.demo=[] { return false; }; // 원본 재생 기본 정책을 명시한다.
    // 이 독립 typed Session은 비const로 생성되어 여기서 살아 있으며, 원래 가변 본체를 const 조회 API로 빌려 본래 원문 재청구 입력에만 쓴다. Runtime 소유 대여가 필요한 Native Session과 구별한다.
    auto& memory=const_cast<RawAiBrainMemory&>(session.AiMemory()); // 실제 객체가 const가 아니므로 한 Session 수명 안의 원문 모듈 쓰기는 정의된 동작이다.
    RawAiFactoryProduction original(memory,core.pool,core.types,session.ProductionFinder(),{core.processState.Now(),[] { return 254U; }},std::move(effects));
    original.Upgraded(token,factory);const auto remaining=before-static_cast<std::int32_t>(core.types[core.pool.Slot(factory)[10]].cost); // 원본의 지갑 전용 차감을 재현하고 제품 완료 경로와 구별한다.
    CHECK(session.AiMoney(1)==remaining && session.Sp(1)==static_cast<float>(before));CHECK(session.PrepareAi(1));
    CHECK(session.AiMoney(1)==remaining && session.Sp(1)==static_cast<float>(remaining));
}

TEST_CASE(CampaignSession_AiFundsCloneUnitCostsHaveSixProductionBoundaries) { // 실제 제품의200/300 단가와 서로 다른 AI 지갑을 여섯 경계에서 검사한다.
    const auto cloneRoot=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"assets/game-data"; // 보호 원본과 분리된 실제 제품 자료다.
    BaseFileSystem files(cloneRoot);files.RegisterArchive(cloneRoot/"netstorm.tarc");
    GameAssets product(files,OriginalEdition::Patch1078,GameAssets::kDefaultPalettePath,[&](std::string_view name) { return ReadNativeTypeDefinition(files,name); });
    for (const auto& [name,cost]:std::array<std::pair<std::string_view,std::int32_t>,2>{{{"sunArcher",200},{"sunBlocker",300}}}) { // 두 일반 TYPE 리소스를 실제 Native 로더로 읽는다.
        const auto number=product.TypeTable().Find(name);CHECK(number>0);if (number<=0) continue;const auto type=static_cast<std::uint32_t>(number);CHECK(product.TypeTable().Types()[type].cost==static_cast<float>(cost));
        for (const int margin:{-1,0,1}) { // 각각 새 Session에서 부족/정확히 일치/1 SP 초과를 준비한다.
            SessionServicesFixture external;std::vector<std::vector<std::uint8_t>> packets;std::size_t completions{};
            auto fort=FortTemplate::Parse(files.Read("d/thewarbegins.fort"),product.TypeTable());RawCampaignSession session(product,files,std::move(fort),"thewarbegins",AiFundsServices(external,packets,completions));session.Load();auto core=session.Core();
            CHECK(session.HitPoints().TypeCostUnits(type)==cost && core.types[type].cost==static_cast<float>(cost));CHECK(FundsAi(session,1,777));const auto budget=static_cast<std::uint32_t>(cost+margin);const auto token=FundsAi(session,2,budget);CHECK(token);
            const auto parent=Sid{static_cast<std::uint16_t>(Get(session.PlayerRecords(),2*180+0x9c))};CHECK(parent.value);if (!parent.value) continue;
            const auto ready=session.CreateContained(parent,type,0,8,0,0);CHECK(ready.value);if (!ready.value) continue; // 시설이 이미 생산한 실제 준비 조각이라는 검사 입력이다.
            const auto priest=Sid{static_cast<std::uint16_t>(session.FindPriestParticipation(2))};CHECK(priest.value);if (!priest.value) continue;const auto raw=core.pool.Slot(priest);const auto ox=static_cast<int>(std::bit_cast<float>(Get(raw,14))),oy=static_cast<int>(std::bit_cast<float>(Get(raw,18)));bool found{};float x{},y{};
            for (int dy=-12;dy<=12 && !found;++dy) { // 실제 MayPlace의 지형/겹침 판정으로 합법 위치만 고른다.
                for (int dx=-12;dx<=12;++dx) { x=static_cast<float>(ox+dx);y=static_cast<float>(oy+dy);if (session.MayPlaceConstruction({type,0,x,y,0,2,0})) { found=true;break; } } // 안쪽 반복은 각 행의 좌우 후보를 방문한다.
            }
            CHECK(found);if (!found) continue;const auto free=core.pool.FreeCount();CHECK(session.DeployAi(2,type,x,y));
            if (margin<0) { CHECK(core.pool.FreeCount()==free && session.AiMoney(2)==static_cast<std::int32_t>(budget) && !(core.pool.Slot(ready)[11]&1U) && Get(core.pool.Slot(ready),20,2)==8); }
            else {
                CHECK(core.pool.FreeCount()<free && session.AiMoney(2)==margin);RawContainedFinder finder(core.pool,session.ProductionFinder());Sid pending{};
                for (auto form=finder.Begin(parent);form.value;form=finder.Next()) if (Get(core.pool.Slot(form),18,2)==type && Get(core.pool.Slot(form),20,2)==0x108) { pending=form;break; } // 실제 소비 뒤 대기 조각과 그 생산 타이머를 확인한다.
                CHECK(pending.value && core.processes.FindEvent(pending,0));
            }
            CHECK(session.AiMoney(1)==777 && session.Sp(1)==777); // 비용은 다른 AI의 잔액/표시를 바꾸지 않는다.
        }
    }
}
