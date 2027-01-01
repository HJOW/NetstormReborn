// 21차 캠페인의 배치·적·피해·가격·승패를 창 없이 실제 게임 자료와 실제 세션으로 검사한다. webpj의 keep-island.test.mjs와 같은 기대값을 쓴다. (2026-12-30 CP1595)
#include "CameraTestDevices.h"
#include "OriginalInputs.h"
#include "client/KeepIslandText.h"
#include "client/KeepIslandWorld.h"
#include "client/PriestPlacementAssets.h"
#include "client/RawCampaignSession.h"
#include "o/BaseFile.h"
#include "o/RawSquidHitPoints.h"
#include "o/TerrainBuilder.h"
#include "TestSupport.h"
#include "DudeSpawnSupport.h"
#include <cmath>
#include <cstring>

using namespace netstorm::o;
using namespace netstorm::client;

namespace { // 이 파일의 검사 도우미다.
// 저장소 루트를 위쪽 폴더에서 찾는다.
std::filesystem::path Root() { for (auto path=std::filesystem::current_path();;path=path.parent_path()) if (std::filesystem::exists(path/"assets/keep-your-island/stages.json") || path==path.parent_path()) return path; }
// 스테이지 하나를 화면 없는 실제 세션에 놓고 프레임을 돌린다. 세션보다 오래 사는 자료를 함께 소유한다.
struct Island {
    const netstorm::test::dudespawn::DudeAssets& assets=netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078); // 실제 게임 자료다.
    std::shared_ptr<KeepIslandData> data;KeepIslandPlan plan;SoundList names{OriginalEdition::Patch1078};std::vector<std::string> sections,told;std::vector<int> started; /* 무한 모드가 알린 웨이브 번호다. */ int pauses{},explosions{}; // 자료(시험이 웨이브를 바꾼다), 계획, 소리 이름, 열린 창, 안내, 정지 횟수, 폭발음 수다.
    std::array<std::uint8_t,4> you{'Y','o','u',0};std::unique_ptr<RawCampaignSession> session;double now{};std::uint64_t frame{}; // 번역 입력, 세션, 게임 시각과 프레임이다.
    // waves를 주면 그 묶음들만 나온다. difficulty는 0(아주 쉬움)~4다.
    explicit Island(std::string_view name,std::vector<std::vector<KeepIslandGroup>> waves={},int difficulty=2) {
        // 스테이지 자료를 읽고 지정한 이름의 웨이브를 주어진 묶음으로 바꾼다.
        data=std::make_shared<KeepIslandData>(*ParseKeepIslandStages(ReadFileBytes(Root()/"assets/keep-your-island/stages.json"),ReadFileBytes(Root()/"assets/keep-your-island/endless.json")));for (auto& stage:data->stages) if (stage.id==name && !waves.empty()) { stage.waves=waves;if (stage.endless) stage.endless=KeepIslandEndless{1,100,1000000}; } // 무한 모드는 두 배씩 늘고 백만에서 멈추게 줄인다.
        plan={data,data->Find(name),difficulty};names.Initialize();RawCampaignSessionServices s;s.unixSeconds=[] { return 946684800; };s.soundNames=&names;s.cameraCommit=netstorm::test::camera::CommitScreenless;
        s.ai.keepIsland=[this] { return &plan; };s.ai.keepIslandWave=[this](int wave) { started.push_back(wave); };s.ai.bridgeScratchBytes=[](auto bytes) { std::fill(bytes.begin(),bytes.end(),std::uint8_t{}); };s.ai.names.language=[] { return 1U; };s.ai.names.translate=s.ai.names.substitute=[](std::string_view text) { return std::string(text); };
        s.missionOutcome.demo=[] { return 0U; };s.missionOutcome.tellBlocked=[] { return 0U; };s.missionOutcome.section=[this](std::string_view section) { sections.emplace_back(section);return true; };s.missionOutcome.closeTransient=[] {};s.missionOutcome.onSection=[this] { ++pauses; };
        s.contentLifetime.localNotice=[](std::uint32_t) {};s.contentLifetime.sound=[](float,float) {};s.sound.wallSeconds=[] { return 100.0; };s.sound.playLoopAt=[](float,float,SoundHandle current,SoundHandle sound) { return current ? current : sound; };
        s.sound.playOnceAt=[this](float,float,SoundHandle sound,std::uint32_t,std::uint32_t) { if (sound==names.Lookup("explosion.wav")) ++explosions;return sound; };s.sound.play=[](SoundHandle sound,std::uint32_t,std::uint32_t,std::uint32_t,std::uint32_t,std::uint32_t) { return sound; };s.sound.stop=[](SoundHandle) {};s.sound.isPlaying=[](SoundHandle) { return 0U; };
        s.priest.ownerNotice=[](Sid) {};s.priest.shield.noticeSound=[](const PriestShieldNotice&) {};s.priest.shield.translate=[](std::string_view key) { return std::string(key); };s.priest.shield.tell=[this](std::string_view text) { told.emplace_back(text); };
        s.ownership.refreshProduction=[] {};s.ownership.themeMode=[] { return 0U; };s.install.translateYou=[this] { return std::span<const std::uint8_t>(you); };s.install.setConfig=[](std::string_view,std::span<const std::uint8_t>) {};s.install.refreshWindowTitle=[] {};s.install.resetCamera=[] {};
        s.assets.postPop.playImpactSound=[](std::uint32_t) {};s.assets.postPop.refreshProduction=[] {};s.unitLost=[](Sid) {};s.assets.queueCommand=[](std::uint32_t,std::int32_t,std::int32_t) {};s.assets.sendGunPacket=s.pathPacket=[](std::span<const std::uint8_t>) {};s.archer.animation.common.sound=[](Sid,std::string_view) {};
        s.archer.missile.firingSound=s.archer.missile.impactSound=[](float,float,std::uint32_t) {};s.motion.path.stepSound=[](Sid,float,float,std::uint32_t) {};s.player.log=[](std::uint32_t,std::string_view) {};s.ai.participation.sendAlliance=[](std::uint32_t,std::uint32_t,std::uint32_t) {};
        s.deletion.emit=[](const SquidDestroyEvent&) {};s.deletion.selected=[] { return Sid{}; };s.dependencyTransmit=[](Sid,std::uint32_t) {};s.construction.configInt=[](std::string_view,std::int32_t fallback) { return fallback; };s.construction.wallSeconds=[] { return 100.0; };s.construction.refresh=[] {};
        s.construction.negativeQuantity=[] { throw std::logic_error("음수 생성수량"); };s.construction.boundsAssertion=[](PlayerGeyserBoundsAssertion) { throw std::logic_error("PlayerBounds 진단"); };
        const auto fort=MakeKeepIslandWorldFort(ReadFileBytes(Root()/"assets/game-data/d/FWOS9.fort"),*plan.stage);session=std::make_unique<RawCampaignSession>(assets.game,assets.files,FortTemplate::Parse(fort,assets.game.TypeTable()),std::string(name),std::move(s));
        session->Load();session->BuildKeepIslandWorld();
    }
    KeepIslandWorld& World() { return *session->KeepIsland(); } // 현재 스테이지의 처리다.
    std::uint32_t Type(std::string_view name) const { return static_cast<std::uint32_t>(assets.game.TypeTable().Find(name)); } // 유닛 이름의 번호다.
    std::span<const std::uint8_t> Raw(Sid sid) { return session->Core().pool.Slot(sid); } // 객체의 현재 바이트다.
    std::int32_t HitPoints(Sid sid) { return std::bit_cast<std::int32_t>(KeepIslandSlot::Word(Raw(sid),26)); } // 현재 HP다.
    // 초만큼 frameSeconds(기본 0.04)초씩 돌린다. done이 참을 돌려주면 멈춘다.
    void Step(double seconds,const std::function<bool()>& done={},double frameSeconds=0.04) { for (int left=static_cast<int>(std::round(seconds/frameSeconds));left>0;--left) { now+=frameSeconds;++frame;FrameTime time{};time.game=time.wall=now;time.delta=frameSeconds;time.number=static_cast<decltype(time.number)>(frame);session->RunFrame(time,false);if (done && done()) return; } }
    // 살아 있는 이 종류의 객체다.
    std::vector<Sid> Find(std::uint32_t type) { std::vector<Sid> result;for (std::uint32_t id=5;id<session->Core().pool.Capacity();++id) { const Sid sid{static_cast<std::uint16_t>(id)};const auto raw=Raw(sid);if (!(raw[11]&7) && raw[10]==type) result.push_back(sid); } return result; }
    // 플레이어의 유닛을 바로 놓는다.
    Sid Place(std::string_view name,float x,float y) { auto& world=session->World();const auto sid=world.Create(Type(name),0);session->SetObjectOwner(sid,1);world.Pop(sid,x,y,0);return sid; }
};
// 한 종류만 나오는 웨이브다.
std::vector<std::vector<KeepIslandGroup>> Single(std::string unit,int count=1,double gap=2) { return {{{std::move(unit),0,count,0,gap,0}}}; }
}

// 여섯 스테이지의 신전·워크샾·간헐천·최상위 다리가 자료대로 놓이고, 가려진 구역에는 아무것도 놓지 못한다.
TEST_CASE(KeepIslandSession_StartLayouts) {
    for (int number=1;number<=6;++number) { // 스테이지마다 새 세션이다.
        Island run("KeepIsland"+std::to_string(number));auto& world=run.World();const auto& stage=*run.plan.stage;const auto core=run.session->Core();CHECK(run.HitPoints(world.Temple())==5000 && run.Raw(world.Temple())[34]==1);
        for (const auto* name:{"sunFactory","windFactory","rainFactory","thunderFactory"}) { const auto found=run.Find(run.Type(name));CHECK(found.size()==1);CHECK((run.Raw(found[0])[11]>>5)==(std::string_view(name)=="sunFactory" ? 2 : 0)); } // 썬 워크샾만 레벨 III(저장값 2)으로 시작한다.
        // 간헐천의 개수와 남은 동력의 합이 스테이지 자료와 같은지 확인한다.
        const auto geysers=run.Find(122);int power=0,wanted=0;for (const auto sid:geysers) power+=run.Raw(sid)[12]|(run.Raw(sid)[13]<<8);for (const auto& [x,y,value]:stage.geysers) wanted+=value;CHECK(geysers.size()==stage.geysers.size() && power==wanted && run.Find(157).size()==stage.geysers.size()*9);
        const auto cells=KeepIslandCells(stage.paths);CHECK(world.BridgeCount()>0 && run.Find(82).size()==world.BridgeCount());for (const auto& [x,y]:cells) CHECK((core.spots[static_cast<std::size_t>(y)*256+static_cast<std::size_t>(x)]&6)!=0); // 모든 경로 칸은 섬이거나 다리다.
        // 다리 조각마다 그림의 열린 방향이 이웃한 다리·섬의 방향과 정확히 같아야 이음새 없이 이어져 보인다. (CP1597: 사용자 제보)
        const auto solid=[&](int x,int y) { return (core.spots[static_cast<std::size_t>(y)*256+static_cast<std::size_t>(x)]&6)!=0; };int wrong=0;
        // 각 다리 객체의 좌표와 프레임 코드를 읽어 연결 방향을 비교한다.
        for (const auto sid:run.Find(82)) { const auto raw=run.Raw(sid);const int x=static_cast<int>(KeepIslandSlot::Real(raw,KeepIslandSlot::kX)),y=static_cast<int>(KeepIslandSlot::Real(raw,KeepIslandSlot::kY));const auto code=core.frames[82].Codes()[raw[36]];
            const int open=(solid(x,y-1) ? 1 : 0)|(solid(x+1,y) ? 2 : 0)|(solid(x,y+1) ? 4 : 0)|(solid(x-1,y) ? 8 : 0);if (TerrainBuilder::Connection(static_cast<char>(code.side))!=open || !(code.flags&0x40)) ++wrong; }
        CHECK(wrong==0);
        const auto archer=run.Type("sunArcher");CHECK(world.HidesPlacement(archer,static_cast<float>(stage.hiddenRows)) && !world.HidesPlacement(archer,static_cast<float>(stage.hiddenRows+4)) && run.session->CameraGlobals().HiddenTop()==stage.hiddenRows*11);
    }
}
// 아홉 종류의 적이 모두 길을 끝까지 지나 신전에 닿고, 종류별 피해를 주며 파괴 수에는 들지 않는다. 피격 안내 창은 열리지 않는다.
TEST_CASE(KeepIslandSession_EveryEnemyArrives) {
    const auto data=ParseKeepIslandStages(ReadFileBytes(Root()/"assets/keep-your-island/stages.json")); // 돌아보는 동안 자료를 붙잡는다.
    for (const auto& [unit,info]:data->units) { // 자료의 모든 적이다.
        Island run("KeepIsland1",Single(unit,2));bool both=false;run.World().StartNow();run.Step(120,[&] { both=both || run.World().Enemies().size()==2;return !run.sections.empty(); });
        CHECK(both && run.sections==std::vector<std::string>{"Succeeded"} && run.pauses==0 && run.World().Waves().Kills()==0 && run.session->Sp(1)==0);CHECK(run.HitPoints(run.World().Temple())==5000-2*static_cast<int>(info.damage));CHECK(run.told.empty() && run.explosions==2);
        if (run.sections.empty() || !run.told.empty()) std::fprintf(stderr,"%s\n",unit.c_str()); // 어느 종류인지 남긴다.
    }
}
// 공중 적은 가려진 구역의 같은 높이에서 좌우로 흩어져 나와 모두 신전에 닿는다. 숫자는 네 판본이 같다. (2026-12-30 CP1598)
TEST_CASE(KeepIslandSession_AirEnemiesSpread) {
    // 공중 적의 좌우 어긋남이 -14~14 전 범위에 고르게 나오는지 확인하고 처음 기대 순서를 정한다.
    const std::vector<int> wanted{0,-11,7,-4,14,3,-8,9,-2,-13,5,-6};std::set<int> all;for (int index=0;index<290;++index) all.insert(KeepIslandAirOffset(index,14));CHECK(all.size()==29 && *all.begin()==-14 && *all.rbegin()==14);
    for (const auto* unit:{"sunFlyer","sunBalloon"}) { // 직접 나는 훨리기그와 원본 이동을 쓰는 벌룬이다.
        Island run("KeepIsland1",Single(unit,12,1));std::map<std::uint16_t,std::size_t> seen;std::vector<std::pair<float,float>> starts;run.World().StartNow();
        // 150초 동안 진행하며 적이 처음 나타난 좌표를 순서대로 기록한다.
        run.Step(150,[&] { for (const auto sid:run.World().Enemies()) if (seen.emplace(sid.value,starts.size()).second) starts.emplace_back(KeepIslandSlot::Real(run.Raw(sid),KeepIslandSlot::kX),KeepIslandSlot::Real(run.Raw(sid),KeepIslandSlot::kY));return !run.sections.empty(); });
        // 첫 적 기준의 가로 오프셋을 모으고 모두 같은 높이에서 나왔는지 확인한다.
        std::vector<int> offsets;bool level=true;const auto top=static_cast<float>(run.plan.stage->hiddenRows-8);for (const auto& [x,y]:starts) { offsets.push_back(static_cast<int>(std::lround(x-starts.front().first)));level=level && y>=top && y<top+1; }
        CHECK(offsets==wanted && level && run.sections==std::vector<std::string>{"Succeeded"});CHECK(run.HitPoints(run.World().Temple())==5000-12*static_cast<int>(run.data->units.at(unit).damage));
    }
    // 갈래마다 따로 세므로 번갈아 나와도 한 갈래의 순서는 그대로고, 둘째 갈래는 셋째 값에서 시작한다.
    auto waves=Single("sunBalloon",4,1);waves[0].push_back(waves[0][0]);waves[0][1].path=1;Island run("KeepIsland4",waves);std::map<std::uint16_t,int> columns;const float foot=(static_cast<float>(run.session->Core().types[run.Type("sunBalloon")].footX)-1)/2;run.World().StartNow();
    // 두 갈래의 적이 처음 나타난 열을 갈래 기준 좌표와의 차이로 기록한다.
    run.Step(12,[&] { for (const auto sid:run.World().Enemies()) columns.try_emplace(sid.value,static_cast<int>(std::lround(KeepIslandSlot::Real(run.Raw(sid),KeepIslandSlot::kX)-foot)));return columns.size()==8; });
    // 두 갈래 각각의 기대 시작 열을 흩어짐 오프셋으로 만든다.
    std::multiset<int> seen,expected;for (const auto& [sid,x]:columns) seen.insert(x);for (std::size_t index=0;index<4;++index) for (std::size_t path=0;path<2;++path) expected.insert(run.plan.stage->paths[path].front()[0]+wanted[index+path*2]);CHECK(seen==expected);
}
// 신전이 무너지면 바로 지고 게임이 멈춘다. 전투로 없앤 적은 가치의 25%를 준다. 적의 HP만 난이도와 웨이브를 따른다.
TEST_CASE(KeepIslandSession_LossRewardAndDifficulty) {
    { Island run("KeepIsland1",Single("bulf"));SetRawSquidHitPoints(run.session->Core().pool,run.World().Temple(),1);run.World().StartNow();run.Step(120,[&] { return !run.sections.empty(); });CHECK(run.sections==std::vector<std::string>{"Failed"} && run.pauses==1); }
    const auto wave=Single("bulf").front();std::vector<int> seen;Island run("KeepIsland1",{wave,wave,wave});
    for (int index=0;index<3;++index) { run.World().StartNow();run.Step(0.2);const auto enemies=run.World().Enemies();CHECK(enemies.size()==1);seen.push_back(run.HitPoints(enemies[0]));run.session->World().Destroy(enemies[0],0);run.Step(0.4); } // 웨이브마다 6%씩 는다.
    CHECK((seen==std::vector<int>{800,848,896}) && run.session->Sp(1)==375 && run.World().Waves().Kills()==3);
    // 난이도 다섯 단계마다 첫 적의 HP를 모아 비교한다.
    std::vector<int> levels;for (int difficulty=0;difficulty<5;++difficulty) { Island one("KeepIsland1",Single("bulf"),difficulty);one.World().StartNow();one.Step(0.2);levels.push_back(one.HitPoints(one.World().Enemies().at(0))); }CHECK((levels==std::vector<int>{480,640,800,1000,1200}));
}
// 패배하면 플레이어의 유닛이 신전에서 가까운 순서로 모두 부서지고 폭발이 끝난 뒤에 안내가 한 번 열린다. 그동안 배치와 업그레이드를 막고, 금액은 무너지는 순간의 값이다. (2027-01-01 CP1612: CP-KYIS-8)
TEST_CASE(KeepIslandSession_DefeatWrecksUnitsFirst) {
    Island run("KeepIsland1",Single("bulf"));auto& world=run.World();const auto& temple=run.plan.stage->temple;run.session->SetSp(1,2345);const auto x=static_cast<float>(temple[0]),y=static_cast<float>(temple[1]);
    const auto near=run.Place("sunArcher",x-5,y+2),far=run.Place("sunArcher",x-30,y+20);run.Step(0.2);const auto bridges=world.BridgeCount();
    const auto gone=[&](Sid sid) { return (run.Raw(sid)[11]&3)!=0; };CHECK(!gone(near) && !gone(far) && !world.Collapsing());const auto begin=run.now;run.session->World().Destroy(world.Temple(),0);
    CHECK(world.Collapsing() && world.HidesPlacement(run.Type("sunArcher"),200) && !run.session->KeepIslandUpgradesState()->State(near) && world.Waves().Money()==2345);run.Step(0.5);CHECK(!gone(near) && !gone(far) && run.sections.empty());
    double first=0,last=0;run.Step(9,[&] { if (!first && gone(near)) first=run.now;if (!last && gone(far)) last=run.now;return !run.sections.empty(); }); // 안내가 열릴 때까지 부서진 시각을 적는다.
    CHECK(first>0 && last>first && run.now-last>=1.2 && run.now-begin<4 && run.sections==std::vector<std::string>{"Failed"});CHECK(run.session->Sp(1)==2345 && world.BridgeCount()==bridges);
    for (const auto* name:{"sunFactory","windFactory","rainFactory","thunderFactory","sunArcher"}) CHECK(run.Find(run.Type(name)).empty()); // 워크샾과 아처가 남지 않는다.
    run.Step(1);CHECK(run.sections.size()==1);
    // 한 프레임이 0.1초인 느린 화면에서는 폭발 그림(TYPE 160)이 사라질 때까지 더 기다린다.
    Island slow("KeepIsland1",Single("bulf"));slow.Step(0.2);const auto start=slow.now;slow.session->World().Destroy(slow.World().Temple(),0);bool seen=false;slow.Step(9,[&] { seen=seen || !slow.Find(160).empty();return !slow.sections.empty(); },0.1);
    CHECK(seen && slow.Find(160).empty() && slow.sections.size()==1 && slow.now-start>2.3 && slow.now-start<7.9);
}
// 무한 모드는 웨이브가 시작될 때마다 한 번씩 번호를 알리고 이기지 않으며 HP 상한을 지킨다. (2027-01-01 CP1612: CP-KYIS-9)
TEST_CASE(KeepIslandSession_EndlessWaves) {
    Island run("KeepIsland7",Single("bulf"));auto& world=run.World();std::vector<int> wanted;std::size_t early=0;
    for (int wave=1;wave<=200;++wave) { // 이백 웨이브를 지난다.
        CHECK(world.StartNow());run.Step(0.2);const auto enemies=world.Enemies();CHECK(enemies.size()==1);CHECK(run.HitPoints(enemies.at(0))==static_cast<int>(std::min(1000000.0,800*std::pow(2.0,wave-1))));
        run.session->World().Destroy(enemies.at(0),0);run.Step(0.2);CHECK(world.Waves().Phase()==KeepIslandPhase::Countdown);wanted.push_back(wave);if (wave==20) { run.Step(5);early=run.session->Core().pool.FreeCount(); } // 이때의 빈 번호 수를 끝과 견준다.
    }
    run.Step(5);CHECK(run.started==wanted && run.sections.empty() && run.session->Core().pool.FreeCount()+5>=early); // 객체가 쌓이지 않는다.
}
// 최상위 다리는 지우라는 요청을 거부하고 더스트 데빌이 지나가도 등급이 낮아지지 않는다. 가려진 구역 안의 적은 피해를 받지 않는다.
TEST_CASE(KeepIslandSession_BridgesAndHiddenEnemies) {
    // 시작 시점의 다리 프레임을 저장해 나중에 변화가 없는지 비교한다.
    Island run("KeepIsland1",Single("bulf"));const auto bridges=run.Find(82);std::vector<std::uint8_t> frames;for (const auto sid:bridges) frames.push_back(run.Raw(sid)[36]);
    CHECK(!run.session->World().Destroy(bridges.front(),0) && run.World().Look(bridges.front())->Flat() && !run.World().Look(run.World().Temple()));static_cast<void>(run.Place("windAviary",136,150));run.World().StartNow();run.Step(0.2);
    // 진행한 뒤에도 모든 다리의 프레임이 그대로인지 확인한다.
    const auto enemy=run.World().Enemies().at(0);CHECK(run.World().Protects(enemy));run.Step(60);bool same=true;for (std::size_t index=0;index<bridges.size();++index) same=same && run.Raw(bridges[index])[36]==frames[index];CHECK(same && run.Find(82).size()==bridges.size());
}
// 가격은 메뉴와 덱이 읽는 두 곳이 모두 800이고, 떠나면 원래 400으로 돌아가며 카메라 제한도 풀린다.
TEST_CASE(KeepIslandSession_PriceIsRestored) {
    Island run("KeepIsland1");const auto type=run.Type("thunderFence");CHECK(run.session->HitPoints().TypeCostUnits(type)==800 && run.session->Core().types[type].cost==800);
    run.session->CloseKeepIsland();run.session->CloseKeepIsland();CHECK(run.session->HitPoints().TypeCostUnits(type)==400 && run.session->Core().types[type].cost==400 && run.session->CameraGlobals().HiddenTop()==0);
}
// 업그레이드: 값(20%씩 복리)을 치르고 4초 동안 멈췄다가 최대 HP가 20%씩 복리로, 사거리는 10%씩 3레벨까지만 늘고 HP가 가득 찬다. 최고 레벨 10과 신전은 고를 수 없다. 회수 금액에는 끝난 업그레이드에 들어간 돈이 든다.
TEST_CASE(KeepIslandSession_UnitUpgrade) {
    Island run("KeepIsland1");auto& upgrades=*run.session->KeepIslandUpgradesState();const auto archer=run.Place("sunArcher",131,172);std::int32_t spent=0;run.Step(0.2);
    CHECK(upgrades.State(archer)->reason==KeepIslandUpgradeReason::Money && !upgrades.Request(archer) && !upgrades.State(run.World().Temple()));run.session->SetSp(1,10000);const auto cost=upgrades.State(archer)->cost;const auto maximum=run.session->HitPoints().MaxHitPoints(archer);
    for (int level=2;level<=10;++level) { // 최고 레벨까지 아홉 번 올린다.
        const auto price=static_cast<int>(std::floor(cost*std::pow(1.2,level-2)+0.5));CHECK(upgrades.State(archer)->cost==price && upgrades.Invested(archer)==spent);
        SetRawSquidHitPoints(run.session->Core().pool,archer,5);const auto before=run.session->Sp(1);CHECK(upgrades.Request(archer) && upgrades.Busy(archer) && !upgrades.Request(archer) && run.session->Sp(1)==before-price && (run.Raw(archer)[40]&0x20));run.Step(3.8);CHECK(upgrades.Busy(archer) && upgrades.Invested(archer)==spent);spent+=price;run.Step(0.4);
        CHECK(!upgrades.Busy(archer) && upgrades.Level(archer)==level && run.HitPoints(archer)==static_cast<int>(std::floor(maximum*std::pow(1.2,level-1)+0.5)) && !(run.Raw(archer)[40]&0x20));
    }
    CHECK(upgrades.State(archer)->reason==KeepIslandUpgradeReason::Max && upgrades.Range(archer)==1.2 && upgrades.RangeAt(run.Type("sunArcher"),1,131,172)==1.2 && upgrades.RangeAt(run.Type("sunArcher"),1,132,172)==1 && upgrades.RangeAt(run.Type("sunArcher"),2,131,172)==1);
    // 업그레이드한 유닛은 들어간 돈 전체의 25%를 돌려주고, 간헐천에는 나머지가 쌓인다. 절반보다 적게 남으면 돌려주지 않는다. (2026-12-30 CP1601)
    CHECK(upgrades.Invested(archer)==spent);const auto& hp=run.session->HitPoints();CHECK(hp.Plan(archer,1,true).refund==(cost+spent)/4);
    run.session->World().Destroy(archer,0);CHECK(upgrades.Level(archer)==1 && upgrades.Invested(archer)==0); // 같은 번호를 받은 다음 유닛은 레벨 I이다.
}
// 아크 스파이어: 가운데 기가 가로와 세로로 이어지면 이웃마다 둘 중 낮은 레벨의 피해를 준다. 5%씩만 더해지고 HP는 20%씩 복리다. (2026-12-30 CP1601: AGENTS.md 21차 조정)
TEST_CASE(KeepIslandSession_ArcSpireUsesLowerLevel) {
    Island run("KeepIsland1");auto& upgrades=*run.session->KeepIslandUpgradesState();run.session->SetSp(1,1000000);const auto type=run.Type("thunderFence");
    const auto middle=run.Place("thunderFence",100,200),right=run.Place("thunderFence",112,200),below=run.Place("thunderFence",100,212);const auto maximum=run.session->HitPoints().MaxHitPoints(middle);
    // 적으로 볼 벌프를 가로와 세로의 가운데에 하나씩 놓는다.
    const auto victim=[&](float x,float y) { auto& world=run.session->World();const auto sid=world.Create(run.Type("bulf"),0);run.session->SetObjectOwner(sid,2);world.Pop(sid,x,y,0);return sid; };
    const auto across=victim(106,200),down=victim(100,206);const auto rate=run.session->Core().types[type].damagePerSecond;
    // 첫 방전(1초치)이 두 적에게 준 피해다.
    const auto zap=[&] { for (const auto sid:{across,down}) SetRawSquidHitPoints(run.session->Core().pool,sid,800);run.Step(3,[&] { return run.HitPoints(across)<800; });return std::array{800-run.HitPoints(across),800-run.HitPoints(down)}; };
    const auto raise=[&](Sid sid,int level) { while (upgrades.Level(sid)<level) { CHECK(upgrades.Request(sid));upgrades.Frame(1e9); } }; // 정해진 레벨까지 바로 올린다.
    const auto expect=[&](double scale) { return static_cast<int>(static_cast<double>(rate)*scale); };const auto first=zap();CHECK(expect(1)>0 && first[0]==expect(1) && first[1]==expect(1));
    raise(middle,5);const auto alone=zap();CHECK(alone[0]==expect(1) && alone[1]==expect(1));raise(right,3);raise(below,10);const auto both=zap();CHECK(both[0]==expect(1.1) && both[1]==expect(1.2));
    CHECK(run.session->HitPoints().MaxHitPoints(middle)==static_cast<int>(std::floor(maximum*std::pow(1.2,4)+0.5)));
}
