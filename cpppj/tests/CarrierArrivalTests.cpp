#include "o/RawGameAuxState.h"
// 실제 Carrier 도착의 내용물/현재경로/깊이/다이스/끝 회피 검색을 두 PE에 대조한다.
#include "CarrierArrivalSupport.h"

using namespace netstorm::test::carrierarrival;
// 새 공유 권한 결선만 제공한다. 이전 코드와 같은 검사 실행본에서도 값형 필드를 몰래 교정하지 않는다.
template<class State> void BindCurrentArrivalBoss(State& state,const bool& boss) {
    if constexpr (requires { state.sharedBoss=&boss; }) state.sharedBoss=&boss;
}
// 모든 기대값은 actual PE 반환/요청/부모전체raw이며 하위 큰효과는 명시 경계다.
TEST_CASE(rawCarrierArrival_native_queries_depth_authority_dais_and_obstacles) {
    const auto fixture=LoadFixture(NETSTORM_CARRIERARRIVAL_FIXTURE);std::size_t checked=0;
    // 두 판본의 각 고유 입력을 자체 실제 풀/hash/HP/contained/Graph helper에 연결한다.
    for (const auto& row:fixture.rows) {
        CHECK(row.size()==5);const auto edition=row[0]=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072;ArrivalScene scene(edition,row[1]);const auto result=scene.arrival->Arrival(Sid{50},0,0);CHECK(result==Number(row[2]));CHECK(scene.Effects()==row[3]);CHECK(Hex(scene.pool.Slot(Sid{50}))==row[4]);++checked;
    }
    CHECK(checked==406);
}
// 같은 원문에 현재 getter를 연결하고 반대 값의 예전 bool 표가 분기를 결정하지 않음을 확인한다.
TEST_CASE(CarrierChoice_ArrivalUsesCurrentOwnerAi) {
    std::size_t checked{},queries{}; // 원문 재생 수와 실제 현재 Player 조회 수다.
    // 생성 뒤 현재 값을 바꿔도 매 조회에서 같은 현재 저장소를 사용해야 한다.
    for (const auto& row:LoadFixture(NETSTORM_CARRIERARRIVAL_FIXTURE).rows) {
        std::uint32_t brain{}; // 생성 시0이며 실제 도착 직전에 원문 Player 입력으로 바꾼다.
        ArrivalScene scene(row[0]=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072,row[1],[&](std::uint32_t owner) { CHECK(owner>0 && owner<9);++queries;return brain!=0; });
        scene.state.controlledOwners[scene.Value("owner")]=scene.Value("controlled")==0;brain=scene.Value("controlled") ? 0x12345678U : 0U;
        CHECK(scene.arrival->Arrival(Sid{50},0,0)==Number(row[2]));CHECK(scene.Effects()==row[3]);CHECK(Hex(scene.pool.Slot(Sid{50}))==row[4]);++checked;
    }
    CHECK(checked==406 && queries>0);
}


// 같은 capture DWORD의0/음수 비0를 실제 건강한 동맹 사제 pickup 경로가 즉시 읽는다.
TEST_CASE(GameAux_CaptureDwordControlsActualAlliedPickup) {
    bool checked{};
    for (const auto& row:LoadFixture(NETSTORM_CARRIERARRIVAL_FIXTURE).rows) { // 기존 Native의 정상사제장면을 실제 하위 입력으로 쓰며 결과를 강제하지 않는다.
        if (row[0]!="originals") continue;RawGameAuxState owner;ArrivalScene scene(OriginalEdition::Patch1078,row[1]);if (scene.Value("scene")!=1) continue;scene.state.sharedAllowAlliedPickup=&owner.AllowAnyCapture();scene.state.allowAlliedPickup=true;
        scene.types[158].flags2=0;scene.types[150].flags2=0x200000;auto actor=scene.pool.AllocatedBytes(Sid{50});actor[34]=2;auto candidate=scene.pool.AllocatedBytes(Sid{60});candidate[34]=1;Put(candidate,26,200);scene.types[150].maxHitPoints=200;std::fill(scene.spots.begin(),scene.spots.end(),std::uint8_t{6});scene.state.alliances[2*9+1]=1;CHECK(!scene.priest->GroundImmobile(Sid{60}));
        owner.AllowAnyCapture()=0;CHECK(scene.arrival->PickupCandidate(Sid{50},20.0F,21.0F).first==Sid{});owner.AllowAnyCapture()=-7;CHECK(scene.arrival->PickupCandidate(Sid{50},20.0F,21.0F).first==Sid{60});CHECK(owner.AllowAnyCapture()==-7 && scene.state.allowAlliedPickup);checked=true;break;
    }
    CHECK(checked);
}

// 두 판본의 같은 Native406입력에서 낡은 bool이 아닌 현재 권한을 매 도착 분기에 사용한다.
TEST_CASE(CarrierArrival_CurrentAuthorityOverridesStaleSnapshot) {
    std::size_t checked{}; // 같은 실제 하위 몸체로 재생한 기존 원본 입력 수다.
    for (const auto& row:LoadFixture(NETSTORM_CARRIERARRIVAL_FIXTURE).rows) { // 기대값과 원시 객체는 새로 합성하지 않는다.
        ArrivalScene scene(row[0]=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072,row[1]);
        bool current=!scene.state.boss; // 생성 뒤 현재 권한이 바뀌는 순서를 명시 입력으로 만든다.
        BindCurrentArrivalBoss(scene.state,current);scene.state.boss=!scene.state.boss;current=scene.Value("boss")!=0;
        CHECK(scene.arrival->Arrival(Sid{50},0,0)==Number(row[2]));CHECK(scene.Effects()==row[3]);CHECK(Hex(scene.pool.Slot(Sid{50}))==row[4]);++checked;
    }
    CHECK(checked==406);
}

// 실제 도착의 Player 조회 효과가 권한을 반납하면 바로 뒤 서버 전용 너겟 생성을 실행하지 않는다.
TEST_CASE(CarrierArrival_RequeriesAuthorityAfterCurrentPlayerEffect) {
    bool checked{}; // 선택한 기존 PATCH 입력의 실제 자원 도착 경로 실행 여부다.
    for (const auto& row:LoadFixture(NETSTORM_CARRIERARRIVAL_FIXTURE).rows) { // 합성 게임을 실행하지 않고 기존 helper의 같은 raw 위치만 사용한다.
        if (row[0]!="originals") continue;
        bool current=true;std::uint32_t queries{}; // 효과 직후 같은 장기 bool이 false로 바뀌는 외부 입력이다.
        ArrivalScene scene(OriginalEdition::Patch1078,row[1],[&](std::uint32_t) { ++queries;current=false;return true; });
        if (scene.Value("scene") || scene.Value("owner")!=1 || scene.Value("helper") || scene.Value("depth")) continue;
        scene.types[158].flags2=0x10000;scene.Add(Sid{60},122,20.75F,21.9F,1);scene.types[122].flags2=0x10000000;
        Put(scene.pool.AllocatedBytes(Sid{60}),12,600,2);scene.state.boss=true;BindCurrentArrivalBoss(scene.state,current);
        CHECK(scene.arrival->Arrival(Sid{50},0,0)==1000);CHECK(!current && queries==1);CHECK(scene.Effects()=="-");checked=true;break;
    }
    CHECK(checked);
}
