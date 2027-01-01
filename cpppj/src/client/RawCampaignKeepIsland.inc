// 21차 캠페인 "Twisted Tide"의 월드 처리를 같은 실제 세션의 장치에 연결한다. RawCampaignSession.cpp 끝에서 한 번만 포함한다. 계획이 없는 다른 미션은 아무 일도 하지 않는다.
// (2026-12-30 CP1595: 21차 캠페인)
std::optional<ArcSpireLink> RawCampaignSession::Impl::ArcLink(Sid parent,Sid other) const { return keepIslandUpgrades ? std::optional(keepIslandUpgrades->ArcLink(parent,other)) : std::nullopt; } // 이어진 두 아크 스파이어의 배율이다. 이 캠페인이 아니면 값이 없다. (2026-12-30 CP1601: 21차 조정)
// 업그레이드 상태를 반영한 객체의 HP·공격력 배율을 돌려주며 없으면 1이다.
double RawCampaignSession::Impl::UnitScale(Sid sid) const { return keepIslandUpgrades ? keepIslandUpgrades->Scale(sid) : 1.0; }
// 업그레이드 상태를 반영한 객체의 사거리 배율을 돌려주며 없으면 1이다.
double RawCampaignSession::Impl::UnitRange(Sid sid) const { return keepIslandUpgrades ? keepIslandUpgrades->Range(sid) : 1.0; }
// 미션 Start 직전에 시작 배치를 놓는다. 장치를 모두 연결한 뒤 배치하므로 처음 놓는 건물도 같은 규칙을 따른다.
void RawCampaignSession::BuildKeepIslandWorld() {
    auto& s=*impl_;const auto* plan=s.services.ai.keepIsland ? s.services.ai.keepIsland() : nullptr;if (!plan) return;
    if (!s.loaded || s.keepIsland) throw std::logic_error("실제 Session 설치 전 또는 중복 Twisted Tide 배치");
    s.PrepareConstruction();const auto type=[&s](std::string_view name) { const auto found=s.assets.game.TypeTable().Find(name);if (found<=0) throw std::runtime_error("Twisted Tide의 모르는 유닛: "+std::string(name));return static_cast<std::uint32_t>(found); };
    KeepIslandWorldHooks hooks;hooks.pool=&s.core.pool;hooks.now=[&s] { return s.core.processState.Now(); };hooks.type=type;
    hooks.record=[&s](auto number)->const RiftTypeRecord& { return s.core.types[number]; };hooks.frames=[&s](auto number)->const RiftTypeFrames& { return s.core.frames[number]; };
    hooks.create=[&s](auto number) { return s.world.Create(number,0); };hooks.owner=[&s](auto sid,auto owner) { s.ownership->SetOwner(sid,owner); };hooks.level=[&s](auto sid,auto level) { s.assetBindings->SetState(sid,level); };
    hooks.pop=[&s](auto sid,auto x,auto y,auto flags) { s.world.Pop(sid,x,y,flags); };hooks.unpop=[&s](auto sid) { s.world.Unpop(sid,0); };hooks.destroy=[&s](auto sid) { static_cast<void>(s.world.Destroy(sid,0)); };
    hooks.hitPoints=[&s](auto sid,auto value) { SetRawSquidHitPoints(s.core.pool,sid,value); };hooks.ground=[&s](int x,int y) { return x>=0 && x<256 && y>=0 && y<256 && (s.core.spots[static_cast<std::size_t>(y)*256+static_cast<std::size_t>(x)]&2)!=0; };
    hooks.rebuildGraph=[&s] { s.core.graph.Rebuild(true); };hooks.support=[&s](float x,float y) { static_cast<void>(s.construction->ConfirmSupport({s.core.bridgeState.noIslandType,x,y,0,0,0,0,0,0,0})); };
    hooks.delayFrozen=[&s](Sid sid,double seconds) { // 얼림 사건이 붙은 동안 멈춘 시간만큼 경로를 미뤄 녹은 뒤 건너뛰지 않게 한다.
        constexpr std::uint32_t kFrozenEvent=0x5105;if (!s.core.processes.FindEvent(sid,kFrozenEvent)) return false;
        const auto form=FindAttachedProcess(s.core.pool,sid,s.priests->MovementProcessType(s.core.pool.Slot(sid)[10]));auto* path=form.value ? dynamic_cast<RawPathProcess*>(s.core.processes.FromForm(form)) : nullptr;if (!path) return false;
        path->Runtime().Delay(seconds);return true;
    };
    hooks.walk=[&s](Sid sid,auto points,auto directions,float speed,std::function<void()> arrive) { static_cast<void>(s.motion->Paths().StartFixed(sid,points,directions,speed,std::move(arrive))); };
    hooks.burn=[&s](Sid sid) { static_cast<void>(s.particles->AddBurning(sid,1)); };
    hooks.explode=[this,&s](Sid sid) { EmitDamageableExplosion(sid);const auto raw=s.core.pool.Slot(sid);if (s.services.sound.playOnceAt) static_cast<void>(s.services.sound.playOnceAt(KeepIslandSlot::Real(raw,KeepIslandSlot::kX),KeepIslandSlot::Real(raw,KeepIslandSlot::kY),s.soundNames.Lookup("explosion.wav"),0,0)); };
    hooks.damage=[&s](Sid sid,std::int32_t amount) { static_cast<void>(s.developerDamage(sid,static_cast<std::uint32_t>(amount),0,0)); };hooks.reward=[&s](float amount) { s.hp.AddSp(KeepIslandWorld::kPlayer,amount); };
    constexpr std::uint32_t kExplodeDelete=0x100000; // 폭발과 함께 지우는 삭제 표시다.
    hooks.wreck=[&s](Sid sid) { static_cast<void>(s.world.Destroy(sid,kExplodeDelete)); };hooks.money=[&s] { return static_cast<double>(std::bit_cast<float>(s.sp.Get(KeepIslandWorld::kPlayer))); };hooks.waveStarted=s.services.ai.keepIslandWave; // 패배 연출과 승패 창의 금액, 무한 모드의 기록이다. (2027-01-01 CP1612)
    hooks.outcome=[&s](std::string_view name,bool pause) { std::uint32_t latch{};return s.outcome->Event(latch,true,name,pause); };
    s.keepIsland=std::make_unique<KeepIslandWorld>(*plan,std::move(hooks));
    const auto& rules=plan->data->rules;auto& storage=*s.world.Storage();
    // 메뉴는 처음 읽은 정수 가격표를, 덱에서 집거나 놓을 때는 현재 TYPE 기록을 읽으므로 둘 다 바꾼다. TYPE 기록은 다음 미션도 쓰므로 떠날 때 되돌린다.
    std::map<std::uint32_t,std::int32_t> prices;
    // 가격표의 타입마다 정수 가격과 TYPE 기록의 비용을 바꾸고 원래 값을 보관한다.
    for (const auto& [name,price]:rules.prices) { const auto number=type(name);prices[number]=price;auto& cost=storage.types.at(number).cost;s.keepIslandCosts.emplace_back(number,cost);cost=static_cast<float>(price); }
    s.rewardState.price=[prices=std::move(prices)](std::uint32_t number,std::int32_t cost) { const auto found=prices.find(number);return found==prices.end() ? cost : found->second; };
    s.rewardState.excluded=[&s](Sid sid) { return s.keepIsland->Collapsing() || s.keepIsland->IsEnemy(sid) || s.keepIsland->IsBridge(sid); };s.gunTargetState.excluded=[&s](Sid sid) { return s.keepIsland->Protects(sid); };
    s.buildingEffectsState.excluded=[&s](Sid sid) { return s.keepIsland->IsEnemy(sid); };s.damageablePostState.hardened=[&s](Sid sid) { return s.keepIsland->IsBridge(sid); };
    storage.destroyGuard=[&s](Sid sid) { const bool refused=s.keepIsland->Destroying(sid);if (!refused && s.keepIslandUpgrades) s.keepIslandUpgrades->Removed(sid);return refused; };
    if (s.services.constructionGlobals) s.services.constructionGlobals->hidden=[&s](const CanonPlacementQuery& query) { return s.keepIsland->HidesPlacement(query.type,query.y); };
    s.keepIsland->Build();s.gameplayGlobals->Camera().SetHiddenRows(plan->stage->hiddenRows);
    KeepIslandUpgradeHooks work;work.pool=&s.core.pool;work.now=[&s] { return s.core.processState.Now(); };work.type=type;work.record=[&s](auto number)->const RiftTypeRecord& { return s.core.types[number]; };
    work.fixed=[&s](Sid sid) { return s.keepIsland->Collapsing() || sid==s.keepIsland->Temple() || s.keepIsland->IsBridge(sid); };work.cost=[&s](auto number) { return s.hp.TypeCostUnits(number); };
    work.money=[&s] { return std::bit_cast<float>(s.sp.Get(KeepIslandWorld::kPlayer)); };work.pay=[&s](float amount) { s.hp.AddSp(KeepIslandWorld::kPlayer,-amount); };work.maxHitPoints=[&s](Sid sid) { return s.hp.MaxHitPoints(sid); };
    work.hitPoints=[&s](Sid sid,std::int32_t value) { SetRawSquidHitPoints(s.core.pool,sid,value); };work.home=[&s](Sid sid) { return s.flyer ? s.flyer->Home(sid) : Sid{}; };work.picture=[&s](auto number) { return s.core.factory.Create(number,2); };
    work.owner=[&s](Sid sid,auto owner) { s.ownership->SetOwner(sid,owner); };work.pop=[&s](Sid sid,float x,float y) { s.world.Pop(sid,x,y,0); };work.construct=[&s](Sid sid,float seconds) { s.PrepareBuilding(s.core.processState.Now());s.building->Start(sid,seconds); };
    work.destroy=[&s](Sid sid) { static_cast<void>(s.world.Destroy(sid,0)); };work.display=[&s](Sid sid) { s.core.display.Update(s.core.pool.Slot(sid)); };
    work.completed=[&s] { if (s.services.sound.play) static_cast<void>(s.services.sound.play(s.soundNames.Lookup("upgradeComplete.wav"),0,0,0,1,0)); };
    s.keepIslandUpgrades=std::make_unique<KeepIslandUpgrades>(rules.upgrade,std::move(work));
    // 값을 읽는 본문들에 유닛별 배율을 알려 준다.
    const auto power=[&s](Sid sid) { return s.UnitScale(sid); };const auto range=[&s](Sid sid) { return s.UnitRange(sid); }; // HP·공격력과 사정거리는 늘어나는 규칙이 다르다.
    s.rewardState.invested=[&s](Sid sid) { return s.keepIslandUpgrades->Invested(sid); };storage.arcLink=[&s](Sid parent,Sid other) { return s.ArcLink(parent,other); };
    s.rewardState.hitPointScale=power;s.gunHit->BindScale(power);storage.unitScale=power;s.missileState.damageScale=power;s.missileState.scale=range;s.projectileGeometry->BindScale(range);
    s.gunTargetState.scale=[&s](const GunTargetQuery& query) { return s.keepIslandUpgrades->RangeAt(query.type,query.owner,query.x,query.y); };s.energyState.reach=[&s](Sid sid) { return s.keepIslandUpgrades->Reach(sid); };
    // 아처와 캐논을 찾는 검색 반경은 종류별 최대 사거리로 미리 정해져 있어, 가장 높은 레벨까지 닿게 넓힌다.
    const auto top=s.keepIslandUpgrades->TopRange();s.gunBlockerState.archerRange=static_cast<float>(s.gunBlockerState.archerRange*top);s.gunBlockerState.cannonRange=static_cast<float>(s.gunBlockerState.cannonRange*top);
}
// 월드를 정리하기 전에 관문을 모두 풀고 가격을 되돌린다. Client와 함께 오래 사는 저장소의 장치가 다음 미션에 남지 않게 하며 여러 번 불러도 된다.
void RawCampaignSession::CloseKeepIsland() {
    auto& s=*impl_;if (!s.keepIsland) return;auto& storage=*s.world.Storage();s.keepIsland->Close();if (s.keepIslandUpgrades) s.keepIslandUpgrades->Clear();
    storage.destroyGuard={};storage.unitScale={};storage.arcLink={};s.rewardState.price={};s.rewardState.excluded={};s.rewardState.hitPointScale={};s.rewardState.invested={};s.damageablePostState.hardened={};s.gunTargetState.excluded={};s.gunTargetState.scale={};
    s.buildingEffectsState.excluded={};s.missileState.scale={};s.missileState.damageScale={};s.energyState.reach={};if (s.gunHit) s.gunHit->BindScale({});if (s.projectileGeometry) s.projectileGeometry->BindScale({});if (s.services.constructionGlobals) s.services.constructionGlobals->hidden={};
    for (const auto& [number,cost]:s.keepIslandCosts) storage.types.at(number).cost=cost; // 다음 미션은 원래 가격이다.
    s.keepIslandCosts.clear();s.gameplayGlobals->Camera().SetHiddenRows(0);
}
// 현재 Twisted Tide 월드 처리기를 돌려주며 해당 미션이 아니면 nullptr이다.
KeepIslandWorld* RawCampaignSession::KeepIsland() { return impl_->keepIsland.get(); }
// 현재 Twisted Tide 업그레이드 상태를 돌려주며 없으면 nullptr이다.
KeepIslandUpgrades* RawCampaignSession::KeepIslandUpgradesState() { return impl_->keepIslandUpgrades.get(); }
// 검사 전용 명령이다. "kill"은 가려진 구역을 벗어난 적을 포격과 같은 경로로 없애고, "clear"는 나올 적까지 모두 내보내 지우고, "defeat"는 신전을 무너뜨리고, "place 이름 x y [소유자]"는 유닛(기본은 플레이어 것)을 놓고 SP 5,000을 준다.
// "hp SID"는 현재 HP만 적는다. "hurt SID HP"와 "money SID SP"는 현재 HP와 SP를 정하고, "probe SID"는 레벨·HP·사거리·공급 반경을 적는다. 그 밖에는 진행 상태만 적는다. dotnetpj의 같은 이름 명령과 줄 형식이 같다.
std::string RawCampaignSession::TestKeepIsland(std::string_view words) {
    auto& s=*impl_;std::istringstream input{std::string(words)};std::string verb;input>>verb;auto& pool=s.core.pool;const auto money=[&s] { return std::bit_cast<float>(s.sp.Get(KeepIslandWorld::kPlayer)); };char line[512];
    const auto hitPoints=[&pool](Sid sid) { return std::bit_cast<std::int32_t>(KeepIslandSlot::Word(pool.Slot(sid),26)); }; // 현재 HP다.
    if (verb=="place") {
        std::string name;float x{},y{};std::uint32_t owner{KeepIslandWorld::kPlayer};input>>name>>x>>y;if (!(input>>owner)) owner=KeepIslandWorld::kPlayer;const auto type=s.assets.game.TypeTable().Find(name);if (type<=0) throw std::invalid_argument("test-keep-island place의 유닛 이름");
        const auto sid=s.world.Create(static_cast<std::uint32_t>(type),0);s.ownership->SetOwner(sid,owner);s.world.Pop(sid,x,y,0);s.hp.AddSp(KeepIslandWorld::kPlayer,5000);return "keep-place\t"+name+"\t"+std::to_string(sid.value);
    }
    if (verb=="hurt" || verb=="money" || verb=="probe" || verb=="hp") {
        std::uint32_t number{};std::int32_t value{};input>>number>>value;if (!number || number>=pool.Capacity()) throw std::invalid_argument("test-keep-island의 유닛 번호");const Sid sid{static_cast<std::uint16_t>(number)};
        if (verb=="hp") return "keep-hp\t"+std::to_string(number)+"\t"+std::to_string(hitPoints(sid));
        if (verb=="hurt") { SetRawSquidHitPoints(pool,sid,value);return "keep-hurt\t"+std::to_string(number); }
        if (verb=="money") { s.hp.AddSp(KeepIslandWorld::kPlayer,static_cast<float>(value)-money());return "keep-money\t"+std::to_string(value); }
        const auto raw=pool.Slot(sid);const auto type=std::uint32_t(raw[10]);const auto state=s.keepIslandUpgrades->State(sid);const auto center=s.gunTarget->Center(sid);const auto base=s.gunTypes[type].range;double supply=0,range=0,plain=0;
        for (int step=1;step<=600 && !(base>0);++step) if (const float x=center[0]+step*0.1F;s.energySupply->Covers(sid,{x,center[1],x,center[1]},x,center[1],0,0)) supply=step*0.1; // 공급 반경은 가운데에서 오른쪽으로 가며 마지막으로 닿는 거리다.
        Sid enemy{};for (const auto candidate:s.keepIsland->Enemies()) if (!s.keepIsland->Protects(candidate)) { enemy=candidate;break; } // 가려진 구역을 벗어난 첫 적이다.
        if (base>0 && enemy.value) { // 첫 적을 왼쪽에 둔 자리에서 물어 마지막으로 찾은 거리를 잰다. 캐논은 포구 높이가 맞아야 하므로 세로도 0.5칸씩 옮긴다.
            const auto left=KeepIslandSlot::Real(pool.Slot(enemy),KeepIslandSlot::kX),top=KeepIslandSlot::Real(pool.Slot(enemy),KeepIslandSlot::kY)+(static_cast<float>(s.core.types[type].footY)-1)/2;const auto original=s.gunTargetState.scale;const auto own=s.UnitRange(sid);
            for (const bool raised:{true,false}) { // 이 유닛의 배율과 종류별 값을 같은 순간에 잰다.
                s.gunTargetState.scale=[factor=raised ? own : 1.0](const GunTargetQuery&) { return factor; };
                for (int step=130;step<5200;++step) if (s.gunTarget->FindTarget(left+static_cast<float>(step/13)*0.1F,top+static_cast<float>(step%13-6)*0.5F,type,6,1).value) (raised ? range : plain)=(step/13)*0.1; // 0.1칸씩 멀어진다.
            }
            s.gunTargetState.scale=original;
        }
        constexpr std::array<const char*,4> kReasons{"Ready","Max","Busy","Money"};
        std::snprintf(line,sizeof(line),"keep-probe\t%u\tlevel=%d\treason=%s\tcost=%d\thp=%d\tmax=%d\textra=%02x\tframe=%u\tscale=%.1f\trange=%.1f\tplain=%.1f\tbase=%g\tsupply=%.1f\trefund=%d\tsp=%g\tenemy=%u:%d",number,s.keepIslandUpgrades->Level(sid),state ? kReasons[static_cast<std::size_t>(state->reason)] : "",state ? state->cost : 0,hitPoints(sid),s.hp.MaxHitPoints(sid),raw[40],raw[36],s.UnitScale(sid),range,plain,base,supply,s.hp.Plan(sid,1,true).refund,money(),enemy.value,enemy.value ? hitPoints(enemy) : 0);
        return line;
    }
    if (verb=="kill") for (const auto sid:s.keepIsland->Enemies()) if (!s.keepIsland->Protects(sid)) static_cast<void>(s.developerDamage(sid,60000,0,0)); // 피해를 받는 동안 목록이 바뀌므로 사본을 돈다.
    if (verb=="clear") { s.keepIsland->TestSkipSpawns();for (const auto sid:s.keepIsland->Enemies()) static_cast<void>(s.world.Destroy(sid,0)); } // 웨이브를 바로 끝낸다. 지우는 동안 목록이 바뀌므로 사본을 돈다.
    if (verb=="defeat") static_cast<void>(s.developerDamage(s.keepIsland->Temple(),1'000'000,0,0));
    const auto& waves=s.keepIsland->Waves();constexpr std::array<const char*,4> kPhases{"Countdown","Wave","Won","Lost"};const auto temple=s.keepIsland->Temple();const bool standing=!(pool.Slot(temple)[11]&3);
    std::snprintf(line,sizeof(line),"keep-island\t%s\t%d/%d\tleft=%d\tkills=%d\ttime=%.1f\ttemple=%d\tbridges=%zu\tsp=%g\tsid=%u",kPhases[static_cast<std::size_t>(waves.Phase())],waves.WaveCount() ? std::min(waves.Wave()+1,waves.WaveCount()) : waves.Wave()+1,waves.WaveCount(),waves.Remaining(),waves.Kills(),waves.Elapsed(),standing ? hitPoints(temple) : 0,s.keepIsland->BridgeCount(),money(),pool.FreeCount());
    return std::string(line)+"\tmoney="+(waves.Money() ? std::to_string(*waves.Money()) : std::string());
}
