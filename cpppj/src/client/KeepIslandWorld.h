// 21차 캠페인 "Twisted Tide"의 스테이지를 월드에 놓고 적·피해·수입·승패를 처리한다.
// 사용: KeepIslandWorld world(plan,hooks); world.Build(); 뒤에 프레임마다 world.Frame(게임 초)를 부른다. 승패가 나면 대본의 Succeeded/Failed 안내를 한 번 연다.
// 월드의 다른 부분은 IsEnemy(적인가)·Protects(피해를 막는가)·HidesPlacement(놓을 수 없는가)만 물어 본다. 다른 미션에는 이 객체가 없다. (2026-12-30 CP1595: 21차 캠페인)
#pragma once
#include "client/KeepIslandWaves.h"
#include "o/RawPathRuntime.h"
#include "o/SidPool.h"
#include <set>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 KeepIslandSlot, KeepIslandRoute, KeepIslandWorldHooks 등 형식이 있다.
namespace netstorm::client {
// 10.78 슬롯 50바이트에서 이 캠페인이 읽고 쓰는 자리다. 비정렬 필드는 이 도우미로만 다룬다.
struct KeepIslandSlot {
    static constexpr std::size_t kType=10,kState=11,kQuantity=12,kX=14,kY=18,kScreenX=22,kScreenY=24,kHeight=30,kOwner=34,kFrame=36,kExtra=40; // TYPE, 상태, 수량, 좌표, 화면 좌표, 고도, 소유자, 프레임, 추가 상태의 위치다.
    static std::uint32_t Word(std::span<const std::uint8_t> raw,std::size_t at); // DWORD를 읽는다.
    static float Real(std::span<const std::uint8_t> raw,std::size_t at); // float를 읽는다.
    static void Put(std::span<std::uint8_t> raw,std::size_t at,std::uint32_t value,std::size_t width=4); // width바이트를 쓴다.
};
struct KeepIslandRoute { std::vector<o::RawPathPoint> points;std::vector<std::int32_t> directions; }; // 이동용 점과 각 점의 방향(0 북·2 동·4 남·6 서)이다.
KeepIslandRoute BuildKeepIslandRoute(std::span<const KeepIslandCell> cells); // 자료의 경로점을 편다. 꺾이는 곳은 같은 점을 새 방향으로 한 번 더 넣어 제자리에서 돈다.
// 이웃 연결 비트(1 북·2 동·4 남·8 서)에 맞는 강화된 다리 조각의 프레임 번호다. 원본과 같은 방향 글자 표로 고르고, 강화 조각이 없는 글자(이웃이 하나도 없는 P)는 같은 글자의 첫 조각을 쓴다.
// 숫자 표를 손으로 옮겨 적었을 때 막다른 끝과 세 갈래 조각이 뒤바뀌어 다리가 붙어만 있는 것처럼 보였다. (2026-12-30 CP1597: 사용자 제보로 바꿈)
std::uint32_t KeepIslandBridgeFrame(std::span<const o::FrameCode> codes,int mask);
// 갈래마다 따로 세는 순번(0부터)으로 공중 적의 시작 위치를 가로로 옮기는 칸 수(-spread~spread)다. 황금비 순서라 앞뒤 적이 멀리 떨어지고 한쪽에 몰리지 않는다.
// 난수를 쓰지 않아 네 판본과 다시 하기에서 같은 자리에 나온다. (2026-12-30 CP1598: 한 줄로만 내려오던 것을 사용자 요청으로 퍼뜨림)
int KeepIslandAirOffset(int index,int spread);
std::set<KeepIslandCell> KeepIslandCells(const std::vector<std::vector<KeepIslandCell>>& paths); // 모든 갈래가 지나는 칸이다. 합쳐지는 칸은 한 번만 든다.
// 세션의 실제 장치다. waveStarted만 빼고 모두 필요하다.
struct KeepIslandWorldHooks {
    o::SidPool* pool{}; // 실제 객체 풀이다.
    std::function<double()> now; // 게임 시각(초)이다.
    std::function<std::uint32_t(std::string_view)> type; // 유닛 이름의 TYPE 번호다.
    std::function<const o::RiftTypeRecord&(std::uint32_t)> record; // 현재 TYPE 기록이다.
    std::function<const o::RiftTypeFrames&(std::uint32_t)> frames; // TYPE의 프레임 자료다.
    std::function<o::Sid(std::uint32_t)> create; // 객체를 만든다. 아직 월드에는 없다.
    std::function<void(o::Sid,std::uint32_t)> owner,level; // 소유자와 저장 레벨(0이 레벨 I)을 정한다.
    std::function<void(o::Sid,float,float,std::uint32_t)> pop; // 월드에 놓는다. 마지막은 재등록 표시다.
    std::function<void(o::Sid)> unpop,destroy; // 자리에서 떼기와 지우기다.
    std::function<void(o::Sid,std::int32_t)> hitPoints; // 현재 HP를 정한다.
    std::function<bool(int,int)> ground; // 그 칸이 섬 지면인지다.
    std::function<void()> rebuildGraph; // 다리 연결망을 다시 만든다.
    std::function<void(float,float)> support; // 섬이 아닌 간헐천 밑에 받침 바위를 놓는다.
    std::function<bool(o::Sid,double)> delayFrozen; // 얼어 있으면 경로를 이 초만큼 미루고 참을 돌려준다.
    std::function<void(o::Sid,std::span<const o::RawPathPoint>,std::span<const std::int32_t>,float,std::function<void()>)> walk; // 정해진 경로의 이동을 시작한다.
    std::function<void(o::Sid)> burn,explode; // 불을 붙이기와 건물이 터질 때의 폭발·파편·소리다.
    std::function<void(o::Sid,std::int32_t)> damage; // 신전에 피해를 준다.
    std::function<void(float)> reward; // 플레이어에게 스톰 파워를 준다.
    std::function<void(o::Sid)> wreck; // 폭발과 함께 객체를 지운다. 피해를 받지 않는 상태의 유닛에 쓴다. (2027-01-01 CP1612: CP-KYIS-8)
    std::function<double()> money; // 플레이어의 현재 스톰파워다. (2027-01-01 CP1612: CP-KYIS-8)
    std::function<void(int)> waveStarted; // 무한 모드에서 웨이브가 시작될 때 그 번호(1부터)를 받는다. 최고 기록을 저장하는 쪽이 연결하며 없어도 된다. (2027-01-01 CP1612: CP-KYIS-9)
    std::function<bool(std::string_view,bool)> outcome; // 승패 안내를 연다. 둘째는 게임을 멈출지다. 다른 창이 열려 있어 거부되면 거짓이다.
};
// 스테이지 하나의 월드 처리다.
class KeepIslandWorld {
public:
    static constexpr std::uint32_t kPlayer=1,kEnemy=2; // 플레이어와 적의 소유자 번호다.
    KeepIslandWorld(KeepIslandPlan plan,KeepIslandWorldHooks hooks); // 계획과 장치를 보관한다. 아직 월드를 바꾸지 않는다.
    void Build(); // 간헐천·신전·워크샾·최상위 다리 순서로 놓는다. 한 번만 부른다.
    void Frame(double now); // 게임 시각까지 진행한다. 일시 정지 중에는 시각이 그대로라 아무 일도 하지 않는다.
    bool StartNow() { return waves_.StartNow(); } // 카운트다운을 건너뛰고 다음 웨이브를 시작한다. 카운트다운이 아니면 거짓이다.
    void Close() { closed_=true;enemies_.clear();bridges_.clear(); } // 월드를 떠날 때 더 진행하지 않게 한다. 여러 번 불러도 된다.
    bool Destroying(o::Sid sid); // 모든 삭제 앞의 관문이다. 참이면 삭제를 거부한다(최상위 다리). 적과 신전은 집계한 뒤 그대로 삭제하게 둔다.
    const KeepIslandPlan& Plan() const { return plan_; } // 시작 계획이다.
    const KeepIslandWaves& Waves() const { return waves_; } // 웨이브 진행이다. 화면·메뉴·시험이 읽는다.
    void TestSkipSpawns() { if (waves_.Phase()==KeepIslandPhase::Wave) waves_.Advance(200); } // 검사 전용: 이번 웨이브의 적을 모두 바로 내보낸다. (2027-01-01 CP1612)
    bool Collapsing() const { return collapse_.has_value(); } // 신전이 무너져 패배 연출이 시작됐는지다. 이때부터 건설과 업그레이드를 받지 않고 삭제 보상도 없다. (2027-01-01 CP1612: CP-KYIS-8)
    o::Sid Temple() const { return temple_; } // 지킬 신전이다.
    int HiddenRows() const { return plan_.stage->hiddenRows; } // 가려진 위쪽 칸 수다.
    std::vector<o::Sid> Enemies() const; // 지금 살아 있는 적이다.
    std::size_t BridgeCount() const { return bridges_.size(); } // 최상위 다리의 수다.
    const KeepIslandLook* Look(o::Sid sid) const; // 적과 최상위 다리의 겉모습이다. 그 밖의 객체는 nullptr이다.
    bool IsEnemy(o::Sid sid) const { return sid.value && (sid.value==creating_ || enemies_.contains(sid.value)); } // 적인지다. 만드는 중이거나 지우는 중인 적도 포함한다.
    bool IsBridge(o::Sid sid) const { return bridges_.contains(sid.value); } // 최상위 다리인지다.
    bool Protects(o::Sid sid) const; // 피해와 사격을 막는 객체인지다: 최상위 다리, 가려진 구역 안의 적, 신전에 닿아 타는 적.
    bool HidesPlacement(std::uint32_t type,float y) const; // 가려진 구역에 걸치는 배치인지다. 패배 연출 중에는 어디든 막는다. y는 발자국의 아래쪽 칸이다.
private:
    // 살아 있는 적 하나다: 직접 나는지·세션의 이동을 쓰는지, 속도, 신전 피해, 가치, 겉모습, 날아가는 시작/끝, 나온 시각, 타서 사라질 시각(음수면 아직 아님)이다.
    struct Enemy { bool air{},walks{};double speed{};std::int32_t damage{},value{};const KeepIslandLook* look{};o::RawPathPoint start{},end{};double begin{},burnUntil{-1}; };
    o::Sid Place(std::uint32_t type,int x,int y,std::uint32_t owner,std::optional<std::uint32_t> frame={},int level=0); // 객체를 만들어 소유자·프레임·레벨을 정하고 놓는다.
    void Spawn(const KeepIslandSpawn& spawn); // 적 하나를 경로 시작점(지상) 또는 가려진 구역 위쪽의 좌우로 퍼진 자리(공중)에 내보낸다.
    std::map<int,int> airborne_; // 갈래마다 다음 공중 적의 순번이다. 가로로 퍼진 시작 위치를 고른다. 갈래끼리 좌우로 똑같이 움직이지 않게 갈래 번호의 두 배에서 시작한다. (2026-12-30 CP1598)
    void Step(o::Sid sid,Enemy& enemy,double now,double seconds); // 적 하나의 프레임이다: 사라진 적 정리, 타는 시간, 얼림, 직접 나는 비행체의 이동.
    void Arrive(o::Sid sid); // 신전에 닿은 적이다. 폭발하고 불이 붙은 채 잠시 뒤 사라지며 신전에 피해를 준다.
    void Gone(o::Sid sid); // 적 하나를 목록에서 빼고 전투로 파괴됐으면 가치의 정해진 비율을 준다.
    // 패배 연출의 진행이다: 신전이 무너진 시각, 다음에 부수거나 다시 살필 시각, 마지막으로 부순 시각, 유닛 사이의 간격, 가까운 순서로 부술 유닛, 폭발까지 끝났는지다. (2027-01-01 CP1612: CP-KYIS-8)
    struct Collapse { double begin{},next{},last{},gap{};std::deque<o::Sid> queue;bool done{}; };
    void RunCollapse(double now); // 연출 한 프레임이다. 신전에서 가까운 유닛부터 간격을 두고 부수고 마지막 폭발이 사라지면 끝낸다. 부수는 동안 새로 나온 유닛도 이어서 부순다.
    bool Exploding() const; // 폭발 그림이 아직 남아 있는지다. 화면이 느린 기기에서 폭발이 끝나기 전에 패배 창이 뜨는 것을 막는다.
    bool Standing(o::Sid sid) const; // 아직 서 있는 플레이어의 건물이나 유닛인지다. HP가 없는 지형·효과, 배경 인물, 다리, 신전은 아니다.
    std::deque<o::Sid> Units() const; // 남아 있는 플레이어 유닛이다. 신전에서 가까운 순서이고 거리가 같으면 번호가 작은 것이 먼저라 네 판본의 순서가 같다.
    std::optional<Collapse> collapse_;int recorded_{}; // 패배 연출(지기 전에는 빈 값)과 무한 모드에서 마지막으로 알린 웨이브 번호다.
    KeepIslandPlan plan_;KeepIslandWorldHooks hooks_;KeepIslandWaves waves_; // 계획, 장치, 웨이브 진행이다.
    std::map<std::uint16_t,Enemy> enemies_;std::set<std::uint16_t> bridges_;o::Sid temple_{}; // 살아 있는 적, 최상위 다리, 신전이다.
    std::uint16_t creating_{};double last_{};bool built_{},closed_{},reported_{}; // 만들거나 지우는 중인 적, 지난 프레임의 시각, 배치·종료·안내 여부다.
};
}
