// 실제 원본 0x25a 관찰·HP 변경·원본 생성자/ProcessForm/Kernel 합성을 검사한다.
#include "FormTypeInputs.h" // 공통 ProcessForm 생성이 읽는 원문 내장 생성자 주소를 입력에 명시한다.
#include "RawSceneSupport.h"
#include "o/RawPriestRegen.h"
#include "o/SquidFactory.h"
#include <limits>

using namespace netstorm::o;
using namespace netstorm::test::rawscene;
// 이 파일 안에서만 쓰는 도우미다: RegenScene.
namespace {
// 원본/Python/Ghidra 없이 읽는 독립 기계어 관찰이다.
const auto& Fixture() { static const auto data=LoadFixture(NETSTORM_PRIESTREGEN_FIXTURE);return data.rows; }
// PriestRegen 검사에서 같은 풀·상태·처리기를 조립해 입력과 결과를 대조하는 자료형이다.
struct RegenScene {
    // pool: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀. 입력 구성 또는 실행 결과 대조에 사용한다.
    SidPool pool;
    // random: 원본 FUN_004558c0: 상태 0이면 0x0bad0bad로 바꾼 뒤 상태*0x10003+3의 상위 16비트를 limit로 나눈 나머지를 쓴다 (GameRandom).
    GameRandom random;
    // store: 패치판이 플레이어별 SP를 32개의 9칸 DWORD 배열에 흩뿌려 보관하는 방식이다 (ScrambledSpStore).
    ScrambledSpStore store;
    // book: 등록 목록과 개수의 장부. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidPostPopState book;
    // hpMode: 보상 계산이 읽거나 갱신하는 판본별 전역과 AI 지갑이다. 패치 주소/CD 주소는 괄호에 둔다 (SquidRewardState).
    SquidRewardState hpMode;
    // types: 타입 번호로 속성·플래그를 조회하는 타입 표. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<RiftTypeRecord> types;
    // spots: 칸별 점유·통행 비트를 읽는 spot 지도. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::uint8_t> spots=std::vector<std::uint8_t>(65536);
    // hp: 객체의 HP를 조회·변경하는 처리기 또는 HP 값. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::unique_ptr<SquidReward> hp;
    // priest: 사제 상태를 조회·변경하는 처리기 또는 사제 경로 여부. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::unique_ptr<RawPriestState> priest;
    // regen: 사제 HP 회복과 SP 갱신을 처리하는 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::unique_ptr<RawPriestRegen> regen;
    // mode: 동작 분기를 선택하는 모드. 입력 구성 또는 실행 결과 대조에 사용한다.
    PriestHitPointMode mode;
    // state: 검사 입력과 실행 뒤 결과를 보관할 상태.
    PriestRegenState state;
    // patch: 10.78 패치판의 상태 또는 패치판 검사용 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    // occupied: 점유 여부. 입력 구성 또는 실행 결과 대조에 사용한다.
    // auditChange: 감사 변경 여부. 입력 구성 또는 실행 결과 대조에 사용한다.
    bool patch,occupied{},auditChange{};
    // events: 발생한 이벤트 또는 이벤트 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    // after: 후속. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::string events,after;
    // afterOwner: 후속 소유자. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::uint8_t afterOwner{};
    // measurement: 측정. 입력 구성 또는 실행 결과 대조에 사용한다.
    double measurement{};
    // 관찰의 client SID를 실제 풀에서 할당한다.
    explicit RegenScene(OriginalEdition edition):pool(edition,kCapacity,false),store(random,[] { return 1U; }),
        types(::netstorm::test::MakeFormTypeInputs(edition==OriginalEdition::Patch1078 ? 188 : 171)),patch(edition==OriginalEdition::Patch1078) {
        // 각 관찰이 같은 SID와 stale 슬롯 내용으로 시작한다.
        for (std::uint16_t id=5;id<=kSource.value;++id) CHECK(pool.Allocate(2)==Sid{id});
    }
    // 외부 호출 순서에 구분자를 붙인다.
    void Event(std::string value) { if (!events.empty()) events+=';';events+=value; }
    // 기록 대체는 호출 시점의 현재 raw 값을 관찰한다.
    void Record(char marker,Sid sid) {
        const auto raw=pool.Slot(sid);
        Event(std::string(1,marker)+':'+std::to_string(sid.value)+':'+std::to_string(priest->CurrentHitPoints(sid))+':'+
            std::to_string(raw[patch ? 34 : 32])+':'+std::to_string(Get(raw,14))+':'+std::to_string(Get(raw,18)));
        if (marker=='V' && after!="-") {
            auto target=pool.AllocatedBytes(sid);Put(target,26,static_cast<std::uint32_t>(std::stoi(after)),patch ? 4 : 2);
            target[patch ? 34 : 32]=afterOwner;
        }
    }
    // StateOracle와 같은 U/R 호출 기록이며 여기서 외부 raw 변화는 V에만 공급한다.
    PriestHitPointHooks Space() {
        // 각 가상 공간 진입 시 HP/좌표를 읽는다.
        const auto record=[this](char marker,Sid sid,std::uint32_t flags) {
            const auto raw=pool.Slot(sid);
            Event(std::string(1,marker)+':'+std::to_string(sid.value)+':'+std::to_string(flags)+':'+
                std::to_string(priest->CurrentHitPoints(sid))+':'+std::to_string(Get(raw,14))+':'+std::to_string(Get(raw,18)));
        };
        return {[record](Sid sid,std::uint32_t flags) { record('U',sid,flags); },
            [record](Sid sid,std::uint32_t flags) { record('R',sid,flags); }};
    }
    // 실제 공간/표시가 아직 없는 경계를 독립 실행기의 입력과 같은 방식으로 공급한다.
    PriestRegenHooks Hooks() {
        return {[this](Sid sid) { Record('V',sid); },[this](Sid sid) { Record('D',sid); },
            [this](std::uint32_t type) { Event("F:"+std::to_string(type));return 0x12345678U; },
            [this](Sid sid,std::uint32_t shape) { Event("O:"+std::to_string(sid.value)+':'+std::to_string(shape)+":0:0");return occupied; },
            [this](Sid sid) { Record('N',sid); },
            [this] { Event("A");if (auditChange) { state.patch.observedSequence=state.patch.sequence;state.patch.remaining=1; } },
            [this] { Event("M");return measurement; }};
    }
    // fixture는 입력만 공급한다. HP 계산/분기 기대값은 준비 코드에 없다.
    void Prepare(const std::vector<std::string>& row) {
        CHECK(row.size()==31);events.clear();auto& type=types[kPriestType];
        type.maxHitPoints=std::stoi(row[1]);type.flags1=0x69012;type.flags2=0x210000;hpMode.priestQuarterHp=Number(row[2])!=0;
        hp=std::make_unique<SquidReward>(pool,types,book,hpMode,patch ? &store : nullptr);
        auto raw=pool.AllocatedBytes(kSource);std::fill(raw.begin(),raw.end(),std::uint8_t{0xab});
        Put(raw,0,patch ? kPatchPriestVtable : kCdPriestVtable);raw[10]=kPriestType;raw[11]=0;
        Put(raw,26,Number(row[3]),patch ? 4 : 2);raw[patch ? 34 : 32]=static_cast<std::uint8_t>(Number(row[6]));
        raw[patch ? 40 : 35]=static_cast<std::uint8_t>(Number(row[7]));Put(raw,14,Number(row[8]));Put(raw,18,Number(row[9]));
        priest=std::make_unique<RawPriestState>(pool,*hp,types,spots);mode.authority=Number(row[4])!=0;
        mode.recoveryAllowed.fill(false);mode.recoveryAllowed[Number(row[6])]=Number(row[5])!=0;
        state.neutralBlocked=Number(row[10])!=0;state.modeBlocked=Number(row[11])!=0;occupied=Number(row[12])!=0;
        random.SetState(Number(row[15]));state.patch={0,std::stoi(row[16]),std::stoi(row[17]),Number(row[18]),Number(row[19]),Number(row[20]),static_cast<std::int16_t>(std::stoi(row[21]))};
        measurement=std::stod(row[22]);after=row[23];afterOwner=static_cast<std::uint8_t>(Number(row[24]));auditChange=Number(row[25])!=0;
        regen=std::make_unique<RawPriestRegen>(pool,*hp,*priest,mode,Space(),random,state,Hooks());
    }
    // 추적 sequence는 signed 판단 뒤 raw DWORD의 출력 비트로 비교한다.
    std::string Tracking() const {
        const auto& t=state.patch;
        return std::to_string(t.sample)+','+std::to_string(static_cast<std::uint32_t>(t.sequence))+','+
            std::to_string(static_cast<std::uint32_t>(t.observedSequence))+','+std::to_string(t.changedSample)+','+
            std::to_string(t.remaining)+','+std::to_string(t.gate)+','+std::to_string(t.sentinel);
    }
};
// 해당 판본의 반환 float 비트/사건/전역 난수/추적/raw 슬롯 전체를 재생한다.
void Replay(std::string_view edition) {
    RegenScene scene(edition=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072);std::size_t count=0;
    // 입력마다 원본 관찰과 같은 독립 초기 상태를 만든다.
    for (const auto& row:Fixture()) {
        if (row[0]!=edition) continue;
        scene.Prepare(row);const auto before=netstorm::test::FailureCount();
        const auto result=scene.regen->Handle(kSource,kPriestRegenEvent,Number(row[13]),std::bit_cast<float>(Number(row[14])));
        CHECK(std::bit_cast<std::uint32_t>(result)==Number(row[26]));CHECK((scene.events.empty() ? "-" : scene.events)==row[27]);
        CHECK((scene.patch ? scene.Tracking() : "-")==row[28]);CHECK(scene.random.State()==Number(row[29]));
        CHECK(Hex(scene.pool.Slot(kSource))==row[30]);
        if (netstorm::test::FailureCount()!=before) {
            std::printf("회복 %s 행 %zu: 기대 %s / 실제 %s\n",std::string(edition).c_str(),count,row[27].c_str(),scene.events.c_str());break;
        }
        ++count;
    }
    CHECK(count==1513 && !scene.store.Initialized());
}
}
// 패치 전용 난수/추적과 실제 HP setter를 원본 전체 회복 분기에 대조한다.
TEST_CASE(priest_regen_patch_x86) { Replay("originals"); }
// CD signed WORD 및 중립 helper의 다른 명령 구현을 대조한다.
TEST_CASE(priest_regen_cd_x86) { Replay("originalCD"); }
// 추가 10.37 관찰을 독립 PE 근거로 재생한다.
TEST_CASE(priest_regen_1037_x86) { Replay("original1037"); }

// 빠진 외부 효과/풀/미지원 사건과 잘못된 vtable은 회복 부작용 전에 거부한다.
TEST_CASE(priest_regen_binding_and_dispatch_guards) {
    RegenScene scene(OriginalEdition::Patch1078);scene.Prepare(Fixture().front());
    auto hooks=scene.Hooks();hooks.patchAudit={};
    CHECK(Throws([&] { RawPriestRegen invalid(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,hooks); }));
    SidPool other(OriginalEdition::Patch1078,kCapacity,false);
    CHECK(Throws([&] { MakePriestRegenHandler(other,*scene.regen); }));
    const auto before=Hex(scene.pool.Slot(kSource));const auto rng=scene.random.State();const auto tracking=scene.Tracking();
    auto handler=MakePriestRegenHandler(scene.pool,*scene.regen);
    CHECK(Throws([&] { handler(kSource,0x25b,0,1); }));
    CHECK(Hex(scene.pool.Slot(kSource))==before && scene.random.State()==rng && scene.Tracking()==tracking && scene.events.empty());
    auto fallback=MakePriestRegenHandler(scene.pool,*scene.regen,[](Sid,std::uint32_t,std::uint32_t,float) { return 3.0f; });
    CHECK(fallback(kSource,0x25b,0,1)==3.0f);
    Put(scene.pool.AllocatedBytes(kSource),0,kVtable);const auto wrong=Hex(scene.pool.Slot(kSource));
    CHECK(Throws([&] { scene.regen->Handle(kSource,kPriestRegenEvent,0,1); }));CHECK(Hex(scene.pool.Slot(kSource))==wrong && scene.random.State()==rng);
    CHECK(handler(kSource,0x25b,0,2)==2);
}

TEST_CASE(priest_regen_current_type_uses_global_numerator_with_same_actor) { // 실제 회복 처리기는 Actor158을 유지하며 증분의 현재 TYPE만74/75로 바꾼다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) { // 두 판본 모두 기존 Setter/표시/후처리 본체를 사용한다.
        RegenScene scene(edition);scene.Prepare(Fixture().front());scene.types[158].maxHitPoints=200;scene.types[74].maxHitPoints=60;scene.types[74].flags1=16;scene.types[75].maxHitPoints=120;scene.types[75].flags1=16;scene.hpMode.priestQuarterHp=false;
        scene.hp=std::make_unique<SquidReward>(scene.pool,scene.types,scene.book,scene.hpMode,scene.patch ? &scene.store : nullptr);scene.priest=std::make_unique<RawPriestState>(scene.pool,*scene.hp,scene.types,scene.spots);
        auto raw=scene.pool.AllocatedBytes(kSource);Put(raw,26,20,scene.patch ? 4 : 2);raw[scene.patch ? 34 : 32]=1;raw[scene.patch ? 40 : 35]=0;scene.mode.authority=true;scene.mode.recoveryAllowed.fill(true);scene.state.neutralBlocked=true;scene.state.patch.remaining=0;scene.after="-";scene.auditChange=false;
        std::uint32_t currentType=74;scene.state.sharedPriestType=&currentType;RawPriestRegen regen(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,scene.Hooks());
        regen.Handle(kSource,kPriestRegenEvent,0,8.25F);CHECK(scene.priest->CurrentHitPoints(kSource)==30 && raw[10]==158);
        currentType=75;regen.Handle(kSource,kPriestRegenEvent,0,8.25F);CHECK(scene.priest->CurrentHitPoints(kSource)==50 && raw[10]==158);
    }
}

// 실제 생성자와 Regular/Kernel을 연결해 HP 회복과 절반 경계의 재등록 호출을 확인한다.
TEST_CASE(priest_regen_binds_factory_postpop_process_and_kernel) {
    // 두 판본의 server/client 생성자를 각각 확인한다.
    for (auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) for (bool server:{false,true}) {
        const bool patch=edition==OriginalEdition::Patch1078;SidPool pool(edition,32768,server);
        std::vector<RiftTypeRecord> types=::netstorm::test::MakeFormTypeInputs(patch ? 188 : 171);auto& type=types[kPriestType];
        type.constructorAddress=TypeConstructorAddress(edition,kPriestType);type.flags1=0x69012;type.flags2=0x210000;type.maxHitPoints=200;
        SquidFactory factory(pool,types);const auto sid=factory.Create(kPriestType,server ? 0U : 2U);
        auto raw=pool.AllocatedBytes(sid);raw[11]=0;raw[patch ? 34 : 32]=1;Put(raw,26,80,patch ? 4 : 2);
        Put(raw,14,std::bit_cast<std::uint32_t>(20.75f));Put(raw,18,std::bit_cast<std::uint32_t>(21.9f));
        GameRandom random;ScrambledSpStore store(random,[] { return 1U; });SquidPostPopState book;SquidRewardState hpMode;
        SquidReward hp(pool,types,book,hpMode,patch ? &store : nullptr);std::vector<std::uint8_t> spots(65536,6);
        RawPriestState priest(pool,hp,types,spots);PriestHitPointMode mode;mode.recoveryAllowed.fill(true);PriestRegenState state;
        int unpops=0,repops=0,refreshes=0,damageables=0,audits=0;
        RawPriestRegen regen(pool,hp,priest,mode,{[&](Sid s,std::uint32_t flags) { CHECK(s==sid && flags==0);++unpops; },
            [&](Sid s,std::uint32_t flags) { CHECK(s==sid && flags==0);++repops; }},random,state,
            {[&](Sid s) { CHECK(s==sid);++refreshes; },[&](Sid s) { CHECK(s==sid);++damageables; },
            [](std::uint32_t) { return 1U; },[](Sid,std::uint32_t) { return false; },[](Sid) {},[&] { ++audits; },[] { return 0.0; }});
        SquidHash hash;SquidUnpop unpop(pool,hash,spots);RawSquidDestroy destroy(pool,unpop,types);
        Kernel kernel;SquidProcessState processState;processState.now=11.5;
        SquidProcessHost host(pool,types,kernel,destroy,processState,MakePriestRegenHandler(pool,regen));
        PriestPostPopState list;list.priests.entries.resize(2);RawPriestPostPop prefix(pool,hp,list,MakePriestPostPopProcessHooks(host));
        const auto free=pool.FreeCount();prefix.Prefix(sid,1);auto* regular=host.FindEvent(sid,kPriestRegenEvent);
        CHECK(regular && regular->Payload()==8.25f && regular->Time()==11.5 && kernel.Size()==1);
        kernel.RunFrame();CHECK(priest.CurrentHitPoints(sid)==113 && regular->Count()==1 && regular->Time()==19.75);
        CHECK(unpops==1 && repops==1 && refreshes==1 && damageables==1);kernel.RunFrame();CHECK(regular->Count()==1);
        // 원본 예약 시각에 맞춰 최대 HP까지 진행하고 가득 찬 뒤에도 예약이 계속되는지 확인한다.
        for (int tick=0;tick<4;++tick) { processState.now=regular->Time();kernel.RunFrame(); }
        CHECK(priest.CurrentHitPoints(sid)==200 && regular->Count()==5 && regular->Payload()==8.25f);
        CHECK(refreshes==4 && damageables==4 && unpops==1 && repops==1 && audits==(patch ? 5 : 0));
        host.Kill(*regular,0x10);CHECK(kernel.Size()==0 && pool.FreeCount()==free && !store.Initialized());
    }
}
// 같은 SP 몸체가 중립 효과에서 다시 회전하면 audit 직후 사본 대신 최종 현재 offset을 읽어야 한다.
TEST_CASE(priest_regen_reads_current_store_after_neutral_effect) {
    RegenScene scene(OriginalEdition::Patch1078);auto row=Fixture().front();
    row[1]="200";row[2]="0";row[3]="200";row[4]="1";row[5]="1";row[6]="0";
    row[10]="0";row[11]="0";row[12]="0";row[18]="19";row[19]="0";row[20]="0";row[21]="-1";row[23]="-";
    scene.Prepare(row);scene.store.BindTrackingOffset(scene.state.patch.sequence);scene.store.Initialize();
    scene.store.Set(1,std::bit_cast<std::uint32_t>(1234.5F));auto hooks=scene.Hooks();bool rotateNeutral=false;
    hooks.patchAudit=[&] { scene.store.Rotate(); };
    hooks.neutralAction=[&](Sid) { if (rotateNeutral) scene.store.Rotate(); };
    hooks.spReads=BindPriestRegenSpStore(scene.store,scene.state.patch);
    RawPriestRegen regen(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,std::move(hooks));
    regen.Handle(kSource,kPriestRegenEvent,0,8.25F);
    CHECK(scene.state.patch.changedSample==19 && scene.store.Offset()==static_cast<std::uint32_t>(scene.state.patch.sequence));
    rotateNeutral=true;regen.Handle(kSource,kPriestRegenEvent,0,8.25F);
    CHECK(scene.store.Offset()!=static_cast<std::uint32_t>(scene.state.patch.sequence));
    CHECK(scene.state.patch.changedSample==scene.state.patch.sample);
    CHECK(scene.store.Get(1)==std::bit_cast<std::uint32_t>(1234.5F));
    CHECK(&scene.store.TrackingOffsetCurrent()==&scene.state.patch.sequence);
}
// 공통 시작의 같은 추적 DWORD를 실제 회복/회전이 직접 갱신하고 Session 지역 사본을 쓰지 않는지 확인한다.
TEST_CASE(priest_regen_uses_shared_startup_tracking_without_session_copy) {
    RegenScene scene(OriginalEdition::Patch1078);auto row=Fixture().front();row[1]="200";row[2]="0";row[3]="200";row[4]="1";row[5]="1";row[6]="0";row[10]="0";row[11]="0";row[12]="0";row[18]="19";row[19]="0";row[20]="0";row[21]="-1";row[23]="-";scene.Prepare(row);
    std::int32_t sharedTracking{};scene.store.BindTrackingOffset(sharedTracking);scene.store.Initialize();scene.state.patch.sequence=-300;scene.store.Set(1,std::bit_cast<std::uint32_t>(1234.5F));auto hooks=scene.Hooks();hooks.patchAudit=[&] { scene.store.Rotate(); };hooks.spReads=BindPriestRegenSpStore(scene.store);
    RawPriestRegen regen(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,std::move(hooks));const auto previous=sharedTracking;regen.Handle(kSource,kPriestRegenEvent,0,8.25F);
    CHECK(sharedTracking==previous+3 && scene.store.Offset()==static_cast<std::uint32_t>(sharedTracking) && scene.state.patch.sequence==-300 && scene.state.patch.changedSample==19);CHECK(scene.store.Get(1)==std::bit_cast<std::uint32_t>(1234.5F)); // 실제 추적 DWORD와 SP만 함께 회전하고 독립 fixture 필드는 건드리지 않는다.
}
// 원본의 observed→측정→첫 포인터→signed WORD 읽기 순서와 측정 안의 lazy 초기화를 확인한다.
TEST_CASE(priest_regen_reads_store_after_measurement_in_original_order) {
    RegenScene scene(OriginalEdition::Patch1078);auto row=Fixture().front();
    row[1]="200";row[2]="0";row[3]="200";row[4]="0";row[16]="-3";row[18]="19";row[19]="1";row[20]="0";row[21]="-1";
    scene.Prepare(row);scene.store.BindTrackingOffset(scene.state.patch.sequence);auto hooks=scene.Hooks();std::string order;
    const auto reads=BindPriestRegenSpStore(scene.store,scene.state.patch);
    hooks.patchAudit=[] {}; // 독립 경계 입력으로 초기화 전 상태를 측정까지 유지한다.
    hooks.measurement=[&] { order+='M';scene.store.Initialize();return 7000.0; };
    hooks.spReads=PriestRegenSpReads{
        [&] { order+='O';return reads.observedSequence(); },
        [&] { order+='P';return reads.firstPool(); },
        [&] { order+='S';return reads.firstPermutation(); }};
    RawPriestRegen regen(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,std::move(hooks));
    CHECK(!scene.store.Initialized());regen.Handle(kSource,kPriestRegenEvent,0,8.25F);
    CHECK(order=="OMPS" && scene.store.Initialized() && scene.state.patch.remaining==0);
    CHECK(scene.state.patch.changedSample==19 && scene.store.FirstPoolCurrent()==scene.store.Pools().data());
}
// NULL 배열이어도 WORD를 읽고, 미연결/다른 추적 주소/부분 getter는 부작용 전에 거부한다.
TEST_CASE(priest_regen_store_binding_and_independent_word_read) {
    RegenScene scene(OriginalEdition::Patch1078);scene.Prepare(Fixture().front());
    CHECK(Throws([&] { static_cast<void>(BindPriestRegenSpStore(scene.store,scene.state.patch)); }));
    PriestRegenPatchState other;scene.store.BindTrackingOffset(other.sequence);
    CHECK(Throws([&] { static_cast<void>(BindPriestRegenSpStore(scene.store,scene.state.patch)); }));
    auto hooks=scene.Hooks();hooks.spReads=PriestRegenSpReads{};
    CHECK(Throws([&] { RawPriestRegen invalid(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,hooks); }));
    std::string order;scene.state.patch.remaining=0;scene.mode.authority=false;
    hooks.patchAudit=[] {};hooks.spReads=PriestRegenSpReads{
        [&] { order+='O';return scene.state.patch.sequence; },
        [&]()->const std::uint32_t* { order+='P';return nullptr; },
        [&] { order+='S';return std::int16_t{-1}; }};
    RawPriestRegen regen(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,std::move(hooks));
    regen.Handle(kSource,kPriestRegenEvent,0,8.25F);CHECK(order=="OPS");
    CHECK(scene.state.patch.changedSample==scene.state.patch.sample);
}

// 네 추적 조건은 지역 fixture 사본을 건드리지 않고 같은 장기 진단 주소에 쓰며 정상 입력은 보존한다.
TEST_CASE(priest_regen_shared_diagnostic_writes_at_each_native_condition) {
    for (int condition=0;condition<5;++condition) { // 불일치·측정·NULL 배열·signed WORD와 조건 없는 입력을 각각 분리한다.
        RegenScene scene(OriginalEdition::Patch1078);auto row=Fixture().front();row[1]="200";row[3]="200";row[4]="0";row[16]="0";row[17]="3";row[18]="12345";row[19]="0";row[20]="1";row[21]="0";scene.Prepare(row);
        std::uint32_t diagnostic=0x13579bdfU;scene.state.patch.sharedChangedSample=&diagnostic;auto hooks=scene.Hooks();hooks.patchAudit=[] {}; // 추적 관문만 독립 입력으로 공급한다.
        if (condition==0) scene.state.patch.observedSequence=4;
        if (condition==1) { scene.state.patch.remaining=1;hooks.measurement=[] { return 7001.0; }; }
        if (condition==2) scene.state.patch.gate=0;
        if (condition==3) scene.state.patch.sentinel=-1;
        RawPriestRegen regen(scene.pool,*scene.hp,*scene.priest,scene.mode,scene.Space(),scene.random,scene.state,std::move(hooks));regen.Handle(kSource,kPriestRegenEvent,0,8.25F);
        CHECK(scene.state.patch.changedSample==12345U && &scene.state.patch.ChangedSample()==&diagnostic);
        CHECK(diagnostic==(condition==4 ? 0x13579bdfU : scene.state.patch.sample));CHECK(scene.state.patch.sample<=8U);
    }
}
