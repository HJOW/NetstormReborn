// "Twisted Tide" 월드 처리의 본문이다. (2026-12-30 CP1595: 21차 캠페인)
#include "client/KeepIslandWorld.h"
#include "o/RawSquidNeighbors.h"
#include "o/TerrainBuilder.h"
#include <algorithm>
#include <bit>
#include <cmath>
#include <limits>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandSlot, KeepIslandWorld 형식의 함수 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: Round, Balloon.
namespace {
constexpr std::uint32_t kBridge=82,kTemple=124,kGeyser=122; // 다리, 레인 신전, 간헐천의 TYPE 번호다.
constexpr std::uint8_t kHardFrame=0x40; // 프레임 코드의 강화 표시다. 최상위 다리는 이 표시가 있는 조각을 쓴다.
constexpr std::uint8_t kCruiseHeight=44,kGone=3; // 벌룬의 순항 고도와 사라진 상태 비트다.
constexpr double kBurnSeconds=0.6,kFlyerFrameSeconds=0.08; // 신전에 닿은 적이 타다 사라지는 시간과 직접 나는 비행체의 프레임 간격이다.
constexpr std::uint32_t kMovePopFlags=0x40; // 이동 중 다시 놓을 때의 표시다.
constexpr std::uint32_t kDude=70; // 건물에서 나와 돌아다니는 사람의 TYPE 번호다. 배경 인물이라 패배 연출에서 부수지 않는다. (2027-01-01 CP1612: CP-KYIS-8)
constexpr std::uint32_t kExplosion=160; // 폭발과 충돌 그림인 객체의 TYPE 번호다. 한 프레임에 한 장씩만 넘어가므로 화면이 느리면 늦게 사라진다. (2027-01-01 CP1612: CP-KYIS-8)
// 패배 연출의 초다: 신전이 무너진 뒤 첫 유닛까지, 유닛 사이의 최대 간격, 모두 부수는 데 쓰는 최대 시간(많으면 간격을 줄인다), 마지막 폭발이 사라질 때까지, 끝나지 않아도 결과를 알리는 한도다. (2027-01-01 CP1612: CP-KYIS-8)
constexpr double kCollapseDelay=0.6,kCollapseGap=0.15,kCollapseSpan=3,kCollapseSettle=1.2,kCollapseLimit=8;
constexpr std::int32_t kFatalDamage=0x7fffffff; // 어떤 유닛의 HP보다도 큰 피해다.
constexpr int kAirSpawnRows=8; // 가려진 구역의 몇 칸 위에서 공중 적이 나오는지다.
double Round(double value) { return std::floor(value+0.5); } // 다른 판본과 같이 0.5를 올린다.
bool Balloon(std::string_view unit) { return unit=="sunBalloon" || unit=="windBalloon" || unit=="rainBalloon"; } // 원본의 벌룬 이동을 쓰는 적인지다.
}
// 슬롯의 at 위치에서 4바이트를 아래 자리부터 모아 DWORD로 읽는다.
std::uint32_t KeepIslandSlot::Word(std::span<const std::uint8_t> raw,std::size_t at) { std::uint32_t value{};for (std::size_t byte=0;byte<4;++byte) value|=std::uint32_t(raw[at+byte])<<(byte*8);return value; }
float KeepIslandSlot::Real(std::span<const std::uint8_t> raw,std::size_t at) { return std::bit_cast<float>(Word(raw,at)); }
// 값의 아래 바이트부터 width 바이트를 슬롯의 at 위치에 써 넣는다.
void KeepIslandSlot::Put(std::span<std::uint8_t> raw,std::size_t at,std::uint32_t value,std::size_t width) { for (std::size_t byte=0;byte<width;++byte) raw[at+byte]=static_cast<std::uint8_t>(value>>(byte*8)); }
// 칸 목록의 이어지는 점들로 적이 따라가는 이동 경로를 만든다.
KeepIslandRoute BuildKeepIslandRoute(std::span<const KeepIslandCell> cells) {
    KeepIslandRoute route;
    // 이어지는 두 점마다 그 구간의 시작과 끝을 같은 방향으로 넣는다.
    for (std::size_t index=1;index<cells.size();++index) {
        const o::RawPathPoint from{static_cast<float>(cells[index-1][0]),static_cast<float>(cells[index-1][1])},to{static_cast<float>(cells[index][0]),static_cast<float>(cells[index][1])};
        const auto direction=o::RawSquidNeighbors::Direction(from.x,from.y,to.x,to.y);route.points.insert(route.points.end(),{from,to});route.directions.insert(route.directions.end(),{direction,direction});
    }
    return route;
}
// 이웃 연결 모양에 맞는 다리 프레임을 찾되 강화 프레임을 우선한다.
std::uint32_t KeepIslandBridgeFrame(std::span<const o::FrameCode> codes,int mask) {
    const auto side=static_cast<std::uint8_t>(o::TerrainBuilder::Orientation(mask));auto plain=codes.size();
    for (std::size_t index=0;index<codes.size();++index) if (codes[index].side==side) { if (codes[index].flags&kHardFrame) return static_cast<std::uint32_t>(index);plain=std::min(plain,index); } // 같은 글자의 조각 가운데 강화된 것을 먼저 고른다.
    if (plain==codes.size()) throw std::runtime_error("Twisted Tide 다리 조각이 없습니다");return static_cast<std::uint32_t>(plain);
}
// index번째 공중 적의 좌우 어긋남을 -spread~spread 범위에서 고르게 정한다.
int KeepIslandAirOffset(int index,int spread) { return static_cast<int>(std::floor(std::fmod(0.5+index*0.618033988749895,1.0)*(2*spread+1)))-spread; }
// 갈래마다 꺾이는 점 사이를 채워 경로가 지나는 모든 칸을 모은다.
std::set<KeepIslandCell> KeepIslandCells(const std::vector<std::vector<KeepIslandCell>>& paths) {
    std::set<KeepIslandCell> cells;const auto sign=[](int value) { return value>0 ? 1 : value<0 ? -1 : 0; };
    // 갈래의 구간마다 시작 칸부터 끝 칸까지 한 칸씩 넣는다.
    for (const auto& points:paths) for (std::size_t index=1;index<points.size();++index) {
        const auto to=points[index];auto cell=points[index-1];const int stepX=sign(to[0]-cell[0]),stepY=sign(to[1]-cell[1]);if (stepX && stepY) throw std::runtime_error("Twisted Tide 경로가 가로·세로가 아닙니다");
        // 구간의 시작 칸에서 끝 칸까지 한 칸씩 나아가며 집합에 넣는다.
        for (;;cell[0]+=stepX,cell[1]+=stepY) { cells.insert(cell);if (cell==to) break; }
    }
    return cells;
}
KeepIslandWorld::KeepIslandWorld(KeepIslandPlan plan,KeepIslandWorldHooks hooks):plan_(std::move(plan)),hooks_(std::move(hooks)),waves_(*plan_.stage,plan_.data->rules,[this](const auto& spawn) { Spawn(spawn); }) {
    if (!hooks_.pool || !hooks_.now || !hooks_.type || !hooks_.record || !hooks_.frames || !hooks_.create || !hooks_.owner || !hooks_.level || !hooks_.pop || !hooks_.unpop || !hooks_.destroy || !hooks_.hitPoints || !hooks_.ground || !hooks_.rebuildGraph || !hooks_.support || !hooks_.delayFrozen || !hooks_.walk || !hooks_.burn || !hooks_.explode || !hooks_.damage || !hooks_.reward || !hooks_.wreck || !hooks_.money || !hooks_.outcome) throw std::invalid_argument("Twisted Tide 월드의 장치 누락");
}
std::vector<o::Sid> KeepIslandWorld::Enemies() const { std::vector<o::Sid> result;for (const auto& [number,enemy]:enemies_) result.push_back({number});return result; }
const KeepIslandLook* KeepIslandWorld::Look(o::Sid sid) const { const auto found=enemies_.find(sid.value);return found!=enemies_.end() ? found->second.look : IsBridge(sid) ? &plan_.data->rules.bridgeLook : nullptr; }
bool KeepIslandWorld::Protects(o::Sid sid) const {
    if (IsBridge(sid)) return true;const auto found=enemies_.find(sid.value);
    return found!=enemies_.end() && (found->second.burnUntil>=0 || KeepIslandSlot::Real(hooks_.pool->Slot(sid),KeepIslandSlot::kY)<static_cast<float>(HiddenRows()));
}
bool KeepIslandWorld::HidesPlacement(std::uint32_t type,float y) const { return built_ && (Collapsing() || y-static_cast<float>(hooks_.record(type).footY)+1<static_cast<float>(HiddenRows())); }
o::Sid KeepIslandWorld::Place(std::uint32_t type,int x,int y,std::uint32_t owner,std::optional<std::uint32_t> frame,int level) {
    const auto sid=hooks_.create(type);if (!sid.value) throw std::runtime_error("Twisted Tide 시작 배치의 객체 생성 실패");
    if (frame) KeepIslandSlot::Put(hooks_.pool->AllocatedBytes(sid),KeepIslandSlot::kFrame,*frame);
    if (level>0) hooks_.level(sid,static_cast<std::uint32_t>(level)); // 저장한 요새를 읽을 때처럼 놓기 전에 정해, 놓을 때 그 레벨의 그림이 된다.
    hooks_.owner(sid,owner);hooks_.pop(sid,static_cast<float>(x),static_cast<float>(y),0);return sid;
}
void KeepIslandWorld::Build() {
    if (built_) throw std::logic_error("Twisted Tide 배치 중복");const auto& stage=*plan_.stage;const auto& rules=plan_.data->rules;
    // 섬이 아닌 자리의 간헐천은 받침 바위를 먼저 놓는다. 없으면 아랫부분이 평평하게 잘려 보인다.
    for (const auto& [x,y,power]:stage.geysers) { if (!hooks_.ground(x,y)) hooks_.support(static_cast<float>(x-2),static_cast<float>(y-2));const auto sid=Place(kGeyser,x,y,0);KeepIslandSlot::Put(hooks_.pool->AllocatedBytes(sid),KeepIslandSlot::kQuantity,static_cast<std::uint32_t>(power),2); }
    temple_=Place(kTemple,stage.temple[0],stage.temple[1],kPlayer);
    // 자료에 레벨이 있는 워크샾은 그 레벨로 시작한다. 원본의 저장값은 0이 레벨 I이다.
    for (const auto& [name,cell]:stage.workshops) {
        int level=1;for (const auto& [unit,value]:rules.workshopLevels) if (unit==name) level=value; // 자료에 없으면 레벨 I이다.
        Place(hooks_.type(name),cell[0],cell[1],kPlayer,{},level-1);
    }
    auto cells=KeepIslandCells(stage.paths);cells.insert(stage.stubs.begin(),stage.stubs.end()); // 곁가지는 이어 붙인 다리 조각의 남는 팔이다. 모양일 뿐 적은 지나지 않는다.
    const auto linked=[&](int x,int y) { return cells.contains({x,y}) || hooks_.ground(x,y); }; // 이웃 칸이 최상위 다리나 섬이면 잇는다.
    // 섬 지면이 아닌 칸마다 이웃에 맞는 강화 프레임의 다리를 놓는다.
    std::set<KeepIslandCell> open;for (const auto& cell:cells) if (!hooks_.ground(cell[0],cell[1])) open.insert(cell);
    // 섬이 아닌 경로 칸마다 이웃 연결에 맞는 강화 다리를 놓는다.
    for (const auto& [x,y]:open) { const auto mask=(linked(x,y-1) ? 1U : 0U)|(linked(x+1,y) ? 2U : 0U)|(linked(x,y+1) ? 4U : 0U)|(linked(x-1,y) ? 8U : 0U);bridges_.insert(Place(kBridge,x,y,kPlayer,KeepIslandBridgeFrame(hooks_.frames(kBridge).Codes(),static_cast<int>(mask))).value); }
    hooks_.rebuildGraph();last_=hooks_.now();built_=true;
}
void KeepIslandWorld::Frame(double now) {
    if (closed_ || !built_) return;creating_=0;const double seconds=std::max(0.0,now-last_);last_=now;
    for (const auto sid:Enemies()) if (const auto found=enemies_.find(sid.value);found!=enemies_.end()) Step(sid,found->second,now,seconds); // 진행 중 목록이 바뀌므로 번호의 사본을 돈다.
    waves_.Advance(seconds);if (waves_.Finished()) waves_.SettleMoney(hooks_.money());
    if (plan_.stage->endless && waves_.Phase()==KeepIslandPhase::Wave && waves_.Wave()+1!=recorded_) { recorded_=waves_.Wave()+1;if (hooks_.waveStarted) hooks_.waveStarted(recorded_); }
    if (waves_.Phase()==KeepIslandPhase::Lost) RunCollapse(now); // 패배하면 유닛이 모두 부서진 뒤에 알린다(사용자 요청).
    // 승패 안내는 다른 대화창이 열려 있으면 거부되므로 열릴 때까지 매 프레임 다시 요청한다. 이겼을 때는 안내가 떠 있어도 게임이 계속 흐른다.
    if (waves_.Finished() && !reported_ && (!collapse_ || collapse_->done)) { const bool won=waves_.Phase()==KeepIslandPhase::Won;reported_=hooks_.outcome(won ? "Succeeded" : "Failed",!won); }
}
void KeepIslandWorld::RunCollapse(double now) {
    if (!collapse_ || collapse_->done) return;auto& work=*collapse_;if (now>=work.begin+kCollapseLimit) { work.done=true;return; }if (now<work.next) return;
    if (work.queue.empty()) {
        work.queue=Units();if (work.queue.empty()) { work.next=now+kCollapseGap;work.done=now>=work.last+kCollapseSettle && !Exploding();return; }
        work.gap=std::min(kCollapseGap,kCollapseSpan/static_cast<double>(work.queue.size()));
    }
    // 지난 시간만큼 부순다. 이미 다른 폭발에 휩쓸려 사라진 유닛은 건너뛴다.
    while (!work.queue.empty() && work.next<=now) {
        const auto sid=work.queue.front();work.queue.pop_front();if (!Standing(sid)) continue;
        hooks_.damage(sid,kFatalDamage);if (Standing(sid)) hooks_.wreck(sid); // 피해를 받지 않는 상태면 폭발과 함께 지운다.
        work.last=now;work.next+=work.gap;
    }
    if (work.queue.empty()) work.next=now+kCollapseGap; // 남은 유닛이 있는지 잠시 뒤에 다시 본다.
}
bool KeepIslandWorld::Exploding() const {
    for (std::uint32_t number=2;number<hooks_.pool->Capacity();++number) if (const auto raw=hooks_.pool->Slot({static_cast<std::uint16_t>(number)});raw[KeepIslandSlot::kType]==kExplosion && !(raw[KeepIslandSlot::kState]&kGone)) return true; // 모든 슬롯에서 찾는다.
    return false;
}
bool KeepIslandWorld::Standing(o::Sid sid) const {
    const auto raw=hooks_.pool->Slot(sid);const std::uint32_t type=raw[KeepIslandSlot::kType];
    return !(raw[KeepIslandSlot::kState]&kGone) && raw[KeepIslandSlot::kOwner]==kPlayer && type!=kDude && type!=kBridge && sid!=temple_ && hooks_.record(type).maxHitPoints>0;
}
std::deque<o::Sid> KeepIslandWorld::Units() const {
    std::vector<std::pair<double,std::uint16_t>> list;
    // 월드의 모든 슬롯에서 플레이어 유닛만 모은다.
    for (std::uint32_t number=2;number<hooks_.pool->Capacity();++number) {
        const o::Sid sid{static_cast<std::uint16_t>(number)};if (!Standing(sid)) continue;const auto raw=hooks_.pool->Slot(sid);
        const double x=double(KeepIslandSlot::Real(raw,KeepIslandSlot::kX))-plan_.stage->temple[0],y=double(KeepIslandSlot::Real(raw,KeepIslandSlot::kY))-plan_.stage->temple[1];list.emplace_back(std::sqrt(x*x+y*y),sid.value);
    }
    std::sort(list.begin(),list.end());std::deque<o::Sid> result;for (const auto& item:list) result.push_back({item.second});return result; // 거리, 번호 순서다.
}
void KeepIslandWorld::Spawn(const KeepIslandSpawn& spawn) {
    const auto& data=*plan_.data;const auto& stage=*plan_.stage;const auto& base=data.units.at(spawn.unit);const auto& tier=data.tiers[static_cast<std::size_t>(spawn.tier)];const auto type=hooks_.type(spawn.unit);const auto& record=hooks_.record(type);
    const auto& cells=stage.paths[static_cast<std::size_t>(spawn.path)];const auto route=BuildKeepIslandRoute(cells);const bool balloon=Balloon(spawn.unit);
    const float footX=(static_cast<float>(record.footX)-1)/2,footY=(static_cast<float>(record.footY)-1)/2; // 공중 유닛은 발자국의 가운데를 맞춘다.
    Enemy enemy;enemy.air=base.air;enemy.walks=!base.air || balloon;enemy.speed=base.speed*tier.speed;enemy.damage=static_cast<std::int32_t>(Round(base.damage*tier.damage));enemy.value=static_cast<std::int32_t>(std::floor(base.value*tier.value));enemy.look=&tier.look;enemy.begin=hooks_.now();
    enemy.start=base.air ? o::RawPathPoint{static_cast<float>(cells.front()[0]+KeepIslandAirOffset(airborne_.try_emplace(spawn.path,spawn.path*2).first->second++,data.rules.spawn.airSpread))+footX,static_cast<float>(std::max(4,stage.hiddenRows-kAirSpawnRows))} : route.points.front();
    enemy.end=base.air ? o::RawPathPoint{static_cast<float>(stage.temple[0])-3.5F+footX,static_cast<float>(stage.temple[1])-3.5F+footY} : route.points.back();
    const auto sid=hooks_.create(type);if (!sid.value) { waves_.EnemyArrived();return; } // 객체 번호가 바닥나면 이 적만 건너뛴다. 남은 수를 되돌려 웨이브가 끝나지 않는 일을 막는다.
    enemies_.insert_or_assign(sid.value,enemy);hooks_.owner(sid,kEnemy);if (balloon) hooks_.pool->AllocatedBytes(sid)[KeepIslandSlot::kHeight]=kCruiseHeight;
    hooks_.pop(sid,enemy.start.x,enemy.start.y,0);const double hitPoints=base.hp*tier.hp*data.rules.difficultyHp[static_cast<std::size_t>(plan_.difficulty)]*KeepIslandStageWaveHp(stage,waves_.Wave(),data.rules),limit=stage.endless ? stage.endless->hpLimit : std::numeric_limits<std::int32_t>::max();
    hooks_.hitPoints(sid,static_cast<std::int32_t>(std::clamp(Round(hitPoints),1.0,limit)));/* 무한 모드에서는 32비트를 넘지 않게 상한을 둔다. */if (!enemy.walks) return;
    const std::array<o::RawPathPoint,2> straight{enemy.start,enemy.end};hooks_.walk(sid,base.air ? std::span<const o::RawPathPoint>(straight) : std::span<const o::RawPathPoint>(route.points),route.directions,static_cast<float>(enemy.speed),[this,sid] { Arrive(sid); });
}
void KeepIslandWorld::Step(o::Sid sid,Enemy& enemy,double now,double seconds) {
    const auto raw=hooks_.pool->Slot(sid);if (raw[KeepIslandSlot::kState]&kGone) { Gone(sid);return; } // 관문을 거치지 않고 사라진 적도 한 번만 집계한다.
    if (enemy.burnUntil>=0) { if (now>=enemy.burnUntil) hooks_.destroy(sid);return; }
    if (enemy.walks) { if (seconds>0 && !enemy.air) static_cast<void>(hooks_.delayFrozen(sid,seconds));return; }
    const double length=std::hypot(enemy.end.x-enemy.start.x,enemy.end.y-enemy.start.y),ratio=std::min(1.0,(now-enemy.begin)*enemy.speed/length);if (ratio>=1) { Arrive(sid);return; }
    const auto frame=KeepIslandSlot::Word(raw,KeepIslandSlot::kFrame);const auto& frames=hooks_.frames(raw[KeepIslandSlot::kType]);const auto run=frames.Run(frames.Codes()[frame].side);const auto from=enemy.start,to=enemy.end;hooks_.unpop(sid);
    if (run.count>1) KeepIslandSlot::Put(hooks_.pool->AllocatedBytes(sid),KeepIslandSlot::kFrame,static_cast<std::uint32_t>(run.first+static_cast<int>(std::floor(now/kFlyerFrameSeconds))%run.count)); // 현재 방향 글자의 프레임만 차례로 돌린다.
    hooks_.pop(sid,static_cast<float>(from.x+(to.x-from.x)*ratio),static_cast<float>(from.y+(to.y-from.y)*ratio),kMovePopFlags);
}
void KeepIslandWorld::Arrive(o::Sid sid) {
    const auto found=enemies_.find(sid.value);if (closed_ || found==enemies_.end() || found->second.burnUntil>=0) return;const auto amount=found->second.damage;found->second.burnUntil=hooks_.now()+kBurnSeconds;
    hooks_.burn(sid);hooks_.explode(sid);if (temple_.value && !(hooks_.pool->Slot(temple_)[KeepIslandSlot::kState]&kGone)) hooks_.damage(temple_,amount);
}
bool KeepIslandWorld::Destroying(o::Sid sid) {
    if (closed_) return false;if (IsBridge(sid)) return true;
    if (enemies_.contains(sid.value)) Gone(sid);else if (sid==temple_ && sid.value) {
        const bool over=waves_.Finished();waves_.TempleLost();waves_.SettleMoney(hooks_.money()); // 무너지는 순간의 금액이다.
        if (!over) collapse_=Collapse{last_,last_+kCollapseDelay,last_,kCollapseGap,{},false}; // 여기서부터 패배 연출이다.
    }
    return false;
}
void KeepIslandWorld::Gone(o::Sid sid) {
    creating_=sid.value;const auto enemy=enemies_.at(sid.value);enemies_.erase(sid.value);if (enemy.burnUntil>=0) { waves_.EnemyArrived();return; } // 이어지는 삭제 보상 판정에서도 적으로 남긴다.
    waves_.EnemyKilled();if (waves_.Phase()==KeepIslandPhase::Lost) return; /* 진 뒤의 처치는 수입이 없다. */ if (const auto reward=static_cast<std::int32_t>(std::floor(enemy.value*plan_.data->rules.killRewardPercent/100.0))) hooks_.reward(static_cast<float>(reward));
}
}
