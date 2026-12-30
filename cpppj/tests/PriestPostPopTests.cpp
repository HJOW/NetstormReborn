// 사제 postPop prefix를 세 실제 PE 관찰과 실제 최대 HP/ProcessHost 합성으로 검사한다.
#include "FormTypeInputs.h" // 공통 ProcessForm 생성이 읽는 원문 내장 생성자 주소를 입력에 명시한다.
#include "RawSceneSupport.h"
#include "o/RawPriestPostPop.h"
#include "o/SquidFactory.h"
#include <cstdio>

using namespace netstorm::o;
using namespace netstorm::test::rawscene;
// 이 파일 안에서만 쓰는 도우미다: PrefixScene.
namespace {
// 판본마다 두 x87 정밀도로 얻은 독립 관찰 수다.
constexpr std::size_t kRowsPerEdition=2392;
// 새 fixture만 읽으며 실행 때 원본 PE와 Python은 필요 없다.
const std::vector<std::vector<std::string>>& Fixture() {
    static const auto fixture=LoadFixture(NETSTORM_PRIESTPOSTPOP_FIXTURE);return fixture.rows;
}
// PriestPostPop 검사에서 같은 풀·상태·처리기를 조립해 입력과 결과를 대조하는 자료형이다.
struct PrefixScene {
    // pool: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀. 입력 구성 또는 실행 결과 대조에 사용한다.
    SidPool pool;
    // rng: 원본 FUN_004558c0: 상태 0이면 0x0bad0bad로 바꾼 뒤 상태*0x10003+3의 상위 16비트를 limit로 나눈 나머지를 쓴다 (GameRandom).
    GameRandom rng;
    // store: 패치판이 플레이어별 SP를 32개의 9칸 DWORD 배열에 흩뿌려 보관하는 방식이다 (ScrambledSpStore).
    ScrambledSpStore store;
    // bookkeeping: 객체 종류·소유자별 등록 목록과 개수를 관리하는 장부. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidPostPopState bookkeeping;
    // hpState: 보상 계산이 읽거나 갱신하는 판본별 전역과 AI 지갑이다. 패치 주소/CD 주소는 괄호에 둔다 (SquidRewardState).
    SquidRewardState hpState;
    // state: 검사 입력과 실행 뒤 결과를 보관할 상태.
    PriestPostPopState state;
    // types: 타입 번호로 속성·플래그를 조회하는 타입 표. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<RiftTypeRecord> types;
    // hp: 객체의 HP를 조회·변경하는 처리기 또는 HP 값. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::unique_ptr<SquidReward> hp;
    // events: 발생한 이벤트 또는 이벤트 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::string> events;
    // storage: 등록 대상의 실제 저장소. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::uint32_t> storage;
    // found: 찾은 여부. 입력 구성 또는 실행 결과 대조에 사용한다.
    // allocated: 할당된 여부. 입력 구성 또는 실행 결과 대조에 사용한다.
    // patch: 10.78 패치판의 상태 또는 패치판 검사용 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    bool found{},allocated{},patch{};
    // 콘솔 전용 입력 SID와 읽기만 하는 HP 모듈을 준비한다.
    explicit PrefixScene(OriginalEdition edition):pool(edition,kCapacity,false),store(rng,[] { return 1U; }),
        types(::netstorm::test::MakeFormTypeInputs(edition==OriginalEdition::Patch1078 ? 188 : 171)),patch(edition==OriginalEdition::Patch1078) {
        // 실제 client 영역에서 관찰 SID까지 할당한다.
        for (std::uint16_t id=5;id<=kSource.value;++id) CHECK(pool.Allocate(2)==Sid{id});
    }
    // 입력만 공급하고 기대 출력이나 원본 분기는 계산하지 않는다.
    void Prepare(const std::vector<std::string>& row) {
        CHECK(row.size()==19);events.clear();
        found=Number(row[10])!=0;allocated=Number(row[11])!=0;hpState.priestQuarterHp=Number(row[9])!=0;
        types[kPriestType].maxHitPoints=std::stoi(row[8]);types[kPriestType].flags1=0x00069012;types[kPriestType].flags2=0x00210000;
        hp=std::make_unique<SquidReward>(pool,types,bookkeeping,hpState,patch ? &store : nullptr);
        storage.clear();
        // 미사용 저장소도 비교할 수 있도록 입력 전체를 따로 보관한다.
        for (const auto& value:Split(row[14],',')) storage.push_back(Number(value));
        const auto capacity=Number(row[12]);CHECK(capacity<=storage.size());
        state.priests.entries.assign(storage.begin(),storage.begin()+capacity);state.priests.count=Number(row[13]);
        // 원본 실행기에 공급한 9칸의 비영 상태다.
        for (std::size_t i=0;i<state.ownerState.size();++i) state.ownerState[i]=0xabc000+static_cast<std::uint32_t>(i);
        auto raw=pool.AllocatedBytes(kSource);std::fill(raw.begin(),raw.end(),std::uint8_t{});
        Put(raw,0,patch ? kPatchPriestVtable : kCdPriestVtable);raw[10]=kPriestType;raw[11]=static_cast<std::uint8_t>(Number(row[4]));
        raw[patch ? 34 : 32]=static_cast<std::uint8_t>(Number(row[6]));raw[patch ? 40 : 35]=static_cast<std::uint8_t>(Number(row[5]));
        Put(raw,12,Number(row[7]),2);Put(raw,14,std::bit_cast<std::uint32_t>(20.75f));Put(raw,18,std::bit_cast<std::uint32_t>(21.9f));
        Put(raw,26,42,patch ? 4 : 2);
    }
    // 검색 시점의 목록 개수와 확보/생성 인자만 기록한다. 최대 HP는 실제 복원 함수를 사용한다.
    PriestPostPopHooks Hooks() {
        return {
            [this](Sid sid,std::uint32_t event) {
                events.push_back("F:"+std::to_string(sid.value)+':'+std::to_string(event)+':'+std::to_string(state.priests.count));return found;
            },
            [this] { events.push_back("A:40");return allocated; },
            [this](Sid sid,std::uint32_t event,float payload) {
                events.push_back("R:"+std::to_string(sid.value)+':'+std::to_string(event)+':'+std::to_string(std::bit_cast<std::uint32_t>(payload)));
            }
        };
    }
    // 용량 뒤의 입력 저장소는 C++에서 접근하지 않으므로 원래 값 그대로 비교한다.
    std::string List() {
        std::copy(state.priests.entries.begin(),state.priests.entries.end(),storage.begin());
        std::string result=std::to_string(state.priests.count)+':';
        // 전체 저장소를 원본 관찰과 같은 순서로 기록한다.
        for (std::size_t i=0;i<storage.size();++i) { if (i) result+=',';result+=std::to_string(storage[i]); }
        return result;
    }
    // 0과 범위 밖 소유자 처리에서 엉뚱한 칸이 변경되지 않았는지도 확인한다.
    std::string Owners() const {
        std::string result;
        // 칸 0부터 전 소유자까지 읽는다.
        for (auto value:state.ownerState) { if (!result.empty()) result+=',';result+=std::to_string(value); }
        return result;
    }
    // 호출 순서를 원본 대체 경계의 기록 형식으로 만든다.
    std::string Events() const {
        std::string result;
        // 사건 사이에만 구분자를 넣는다.
        for (const auto& value:events) { if (!result.empty()) result+=';';result+=value; }
        return result.empty() ? "-" : result;
    }
};
// 각 판본은 자신의 독립 원본 출력과 비교한다. float payload는 비트 단위로 검사한다.
void Replay(const char* edition) {
    PrefixScene scene(std::string_view(edition)=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072);
    CHECK(Fixture().size()==3*kRowsPerEdition);std::size_t count=0;int failures=0;
    // 입력마다 새 HP 타입 표를 연결하되 실제 prefix 몸체는 동일하게 사용한다.
    for (const auto& row:Fixture()) {
        if (row[1]!=edition) continue;
        scene.Prepare(row);RawPriestPostPop prefix(scene.pool,*scene.hp,scene.state,scene.Hooks());prefix.Prefix(kSource,Number(row[3]));
        const bool same=scene.List()==row[15] && scene.Owners()==row[16] && scene.Events()==row[17] && Hex(scene.pool.Slot(kSource))==row[18];
        CHECK(same);
        if (!same) {
            std::printf("  %s postPop 행 %zu: 기대 %s / 실제 %s\n",edition,count,row[17].c_str(),scene.Events().c_str());
            if (++failures>=6) break;
        }
        ++count;
    }
    CHECK(failures==0 && count==kRowsPerEdition && !scene.store.Initialized());
}
}
// 10.78의 목록/할당 분기와 signed HP 계산을 독립 관찰과 대조한다.
TEST_CASE(priest_postpop_patch_prefix_x86) { Replay("originals"); }
// CD의 inline 목록과 소유자 쓰기 helper도 실제 관찰과 대조한다.
TEST_CASE(priest_postpop_cd_prefix_x86) { Replay("originalCD"); }
// 추가 10.37 PE의 관찰은 별도 판본으로 재생한다.
TEST_CASE(priest_postpop_1037_prefix_x86) { Replay("original1037"); }

// raw 타입/가상 표/목록 오류와 누락된 효과를 효과 전에 거부한다.
// 단위862 교정: PATCH 실제 접두는 원문처럼 사전 검사 없이 도달 장치만 요구하므로 같은 입력을 명시 Validate로 거부하는지 확인한다.
// CD는 기존 구성/접두 사전 계약을 그대로 검사한다. fixture 입력/기대값은 바꾸지 않았다.
TEST_CASE(priest_postpop_prefix_rejects_invalid_bindings_before_effects) {
    // 두 판본의 보호 정책을 각 계약 위치에서 확인한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        PrefixScene scene(edition);scene.Prepare(Fixture().front());
        auto hooks=scene.Hooks();hooks.reserveRegular={};
        if (scene.patch) { RawPriestPostPop deferred(scene.pool,*scene.hp,scene.state,{});RawPriestPostPop partial(scene.pool,*scene.hp,scene.state,hooks);CHECK(&deferred.Pool()==&scene.pool && &partial.Pool()==&scene.pool); } // PATCH 구성은 도달 전 장치를 요구하지 않는다.
        else {
            CHECK(Throws([&] { RawPriestPostPop invalid(scene.pool,*scene.hp,scene.state,{}); }));
            CHECK(Throws([&] { RawPriestPostPop invalid(scene.pool,*scene.hp,scene.state,hooks); }));
        }
        SidPool other(edition,kCapacity,false);
        CHECK(Throws([&] { RawPriestPostPop invalid(other,*scene.hp,scene.state,scene.Hooks()); }));
        RawPriestPostPop prefix(scene.pool,*scene.hp,scene.state,scene.Hooks());
        // 실패 입력은 raw 슬롯·목록·소유자 칸과 호출 기록을 바꾸지 않아야 한다.
        const auto reject=[&](Sid sid) {
            const auto before=Hex(scene.pool.Slot(kSource)),list=scene.List(),owners=scene.Owners();
            CHECK(Throws([&] { if (scene.patch) prefix.Validate(sid);else prefix.Prefix(sid,1); }));
            CHECK(Hex(scene.pool.Slot(kSource))==before && scene.List()==list && scene.Owners()==owners && scene.events.empty());
        };
        reject(Sid{0});reject(Sid{51});scene.pool.AllocatedBytes(kSource)[10]=82;reject(kSource);
        scene.pool.AllocatedBytes(kSource)[10]=kPriestType;Put(scene.pool.AllocatedBytes(kSource),0,kVtable);reject(kSource);
        Put(scene.pool.AllocatedBytes(kSource),0,scene.patch ? kPatchPriestVtable : kCdPriestVtable);
        scene.state.priests.count=5;reject(kSource);
    }
}

// 확보 실패에서는 HP assert도 읽지 않지만 목록과 소유자 상태 쓰기는 계속 진행한다.
TEST_CASE(priest_postpop_allocation_failure_skips_hp_lookup_and_creation) {
    PrefixScene scene(OriginalEdition::Patch1078);auto row=Fixture().front();
    row[3]="1";row[5]="0";row[6]="1";row[7]="43905";row[10]="0";row[11]="0";row[12]="4";row[13]="0";
    scene.Prepare(row);scene.hpState.debugAsserts=true;scene.types[kPriestType].flags1=0;
    scene.hp=std::make_unique<SquidReward>(scene.pool,scene.types,scene.bookkeeping,scene.hpState,&scene.store);
    CHECK(Throws([&] { scene.hp->TypeHitPoints(kPriestType); }));
    RawPriestPostPop prefix(scene.pool,*scene.hp,scene.state,scene.Hooks());prefix.Prefix(kSource,1);
    CHECK(scene.state.priests.count==1 && scene.state.priests.entries[0]==kSource.value && scene.state.ownerState[1]==0);
    CHECK(scene.Events()=="F:50:602:1;A:40");
    // 이미 있으면 확보/HP 조회도 하지 않는다.
    scene.events.clear();scene.found=true;prefix.Prefix(kSource,1);CHECK(scene.Events()=="F:50:602:1" && scene.state.priests.count==1);
}

// 실제 사제 생성자→공통/사제 소유자→prefix→ProcessForm/Kernel의 부착·중복 방지·재예약을 검사한다.
TEST_CASE(priest_postpop_prefix_binds_real_process_host_and_owner) {
    // 실제 두 슬롯 배치와 server/client 생성 경로를 각각 합성한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) for (const bool server:{false,true}) {
        const bool patch=edition==OriginalEdition::Patch1078;SidPool pool(edition,32768,server);
        std::vector<RiftTypeRecord> types=::netstorm::test::MakeFormTypeInputs(patch ? 188 : 171);auto& type=types[kPriestType];
        type.constructorAddress=TypeConstructorAddress(edition,kPriestType);type.flags1=0x00069012;type.flags2=0x00210000;type.maxHitPoints=200;
        SquidFactory factory(pool,types);const auto priest=factory.Create(kPriestType,server ? 0U : 2U);
        SquidPostPopState bookkeeping;SquidOwnerMode mode;mode.battle=true;PriestOwnerState ownerState{1,1,1};
        SquidOwner owner(pool,types,bookkeeping,mode);
        RawPriestOwner setOwner(pool,mode,ownerState,{[&](Sid sid,std::uint32_t player) { owner.Set(sid,player); },[](Sid) {}});
        setOwner.Set(priest,1);
        // 공간 Pop이 아직 사제 전용 효과를 지원하지 않으므로 여기서는 위치/void 준비만 명시적으로 한다.
        pool.AllocatedBytes(priest)[11]=0;GameRandom rng;ScrambledSpStore store(rng,[] { return 1U; });SquidRewardState hpState;
        SquidReward hp(pool,types,bookkeeping,hpState,patch ? &store : nullptr);
        SquidHash hash;std::vector<std::uint8_t> spots(65536);SquidUnpop unpop(pool,hash,spots);RawSquidDestroy destroy(pool,unpop,types);
        Kernel kernel;SquidProcessState processState;processState.now=11.5;std::vector<float> payloads;
        SquidProcessHost host(pool,types,kernel,destroy,processState,
            [&](Sid sid,std::uint32_t event,std::uint32_t count,float payload) {
                CHECK(sid==priest && event==kPriestRegenEvent && count==0);payloads.push_back(payload);return 2.0f;
            });
        PriestPostPopState state;state.priests.entries.resize(2);state.ownerState.fill(17);
        RawPriestPostPop prefix(pool,hp,state,MakePriestPostPopProcessHooks(host));const auto beforeFree=pool.FreeCount();
        prefix.Prefix(priest,1);auto* regen=host.FindEvent(priest,kPriestRegenEvent);CHECK(regen!=nullptr);
        CHECK(state.priests.count==1 && state.priests.entries[0]==priest.value && state.ownerState[1]==0 && state.ownerState[0]==17);
        CHECK(kernel.Size()==1 && pool.FreeCount()==beforeFree-1 && regen->Parent()==priest);
        CHECK(regen->Payload()==8.25f && regen->Time()==11.5 && regen->Count()==0);
        CHECK(pool.Slot(regen->Form())[10]==46 && (pool.Slot(regen->Form())[11]&8)!=0);
        CHECK(Get(pool.Slot(priest),6,2)==regen->Form().value && Get(pool.Slot(regen->Form()),16,2)==priest.value);
        // 중복 Pop은 추가 form을 만들지 않고 로컬 상태만 다시 초기화한다.
        state.ownerState[1]=99;prefix.Prefix(priest,0x801);
        CHECK(host.FindEvent(priest,kPriestRegenEvent)==regen && kernel.Size()==1 && state.priests.count==1 && state.ownerState[1]==0);
        kernel.RunFrame();CHECK(payloads==std::vector<float>({8.25f}) && regen->Count()==1 && regen->Time()==13.5);
        kernel.RunFrame();CHECK(payloads.size()==1);
        // 원본 HP 모드가 바뀌어도 기존 예약은 덮지 않으며, 삭제 뒤 재생성할 때 새 값이 반영된다.
        hpState.priestQuarterHp=true;prefix.Prefix(priest,1);CHECK(regen->Payload()==2.0f);
        host.Kill(*regen,0x10);CHECK(kernel.Size()==0 && host.FindEvent(priest,kPriestRegenEvent)==nullptr && Get(pool.Slot(priest),6,2)==0);
        prefix.Prefix(priest,0x40);CHECK(kernel.Size()==0);
        prefix.Prefix(priest,1);regen=host.FindEvent(priest,kPriestRegenEvent);
        CHECK(regen && regen->Payload()==8.0f && kernel.Size()==1 && state.priests.count==1);
        host.Kill(*regen,0x10);CHECK(kernel.Size()==0 && pool.FreeCount()==beforeFree && !store.Initialized());
    }
}

// Native00492240의 데이터 전용 정리는 지정한1..8 DWORD만 쓰고 사제 목록/count와0번을 보존한다.
TEST_CASE(PriestOwnerState_DataOnlyResetKeepsListSlotZeroAndInvalidDiagnostics) {
    PriestPostPopState state;state.priests.entries={50,50,60,99};state.priests.count=3;state.ownerState.fill(0x77777777U);std::array<std::uint32_t,kPlayerCount+1> shared{};state.sharedOwnerState=&shared;
    for (std::size_t index=0;index<shared.size();++index) shared[index]=static_cast<std::uint32_t>(0x1000+index); // 예약0번과 실제1..8번을 독립 입력으로 구별한다.
    const auto fallback=state.ownerState;const auto entries=state.priests.entries;auto expected=shared;const PriestPostPopState& current=state;
    CHECK(&state.OwnerState()==&shared && &current.OwnerState()==&shared);ResetPriestOwnerState(state.OwnerState(),1);expected[1]=0;ResetPriestOwnerState(state.OwnerState(),8);expected[8]=0;
    CHECK(shared==expected && state.ownerState==fallback && state.priests.entries==entries && state.priests.count==3 && shared[0]==0x1000U);
    std::vector<std::uint32_t> diagnosed; // 범위 밖 진단이 배열 쓰기와 다른 실제 효과임을 관측한다.
    for (const auto player:{0U,9U,0xffffffffU}) { ResetPriestOwnerState(state.OwnerState(),player,[&](auto invalid) { diagnosed.push_back(invalid); });CHECK(shared==expected); } // 원문은 진단이 복귀해도 무효 칸을 쓰지 않는다.
    CHECK((diagnosed==std::vector<std::uint32_t>{0,9,0xffffffffU}));CHECK(Throws([&] { ResetPriestOwnerState(state.OwnerState(),0); }));CHECK(shared==expected && state.ownerState==fallback && state.priests.entries==entries && state.priests.count==3);
}

// 실제 PostPop의 예약 효과 뒤 같은 공유표를 선택하고 독립 fallback을 사후 동기화하지 않는다.
TEST_CASE(PriestOwnerState_PostPopWritesCurrentSharedTableAfterEffects) {
    PrefixScene scene(OriginalEdition::Patch1078);auto row=Fixture().front();row[3]="1";row[5]="0";row[6]="1";row[7]="43905";row[10]="1";row[12]="4";row[13]="0";scene.Prepare(row);
    std::array<std::uint32_t,kPlayerCount+1> first{},second{};first.fill(31);second.fill(41);scene.state.sharedOwnerState=&first;const auto fallback=scene.state.ownerState;auto hooks=scene.Hooks();
    hooks.findRegular=[&](Sid sid,std::uint32_t event) { CHECK(sid==kSource && event==kPriestRegenEvent && scene.state.priests.count==1);scene.state.sharedOwnerState=&second;return true; };
    RawPriestPostPop body(scene.pool,*scene.hp,scene.state,std::move(hooks));body.Prefix(kSource,1);
    CHECK(std::all_of(first.begin(),first.end(),[](auto value) { return value==31; }) && second[1]==0 && second[0]==41 && scene.state.ownerState==fallback);
    CHECK(scene.state.priests.count==1 && scene.state.priests.entries[0]==kSource.value && &scene.state.OwnerState()==&second);
}
