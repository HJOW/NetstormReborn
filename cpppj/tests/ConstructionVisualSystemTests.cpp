// 실제 Kernel/form/종속 삭제로 건설 표시 몸체를 연결하는 통합 검사다. 게임/장치는 실행하지 않는다.
#include "ConstructionSupport.h"
#include "FormTypeInputs.h" // 실제 Form 생성자의 판본별 TYPE 입력을 사용한다.
#include "o/ConstructionVisualSystem.h"
#include "o/RawConstructionProcess.h"
#include "o/RawContainedLookup.h"
#include "client/ConstructionVisualRenderer.h"

using namespace netstorm::test::construction;
// 이 파일 안에서만 쓰는 도우미다: World.
namespace {
// 통합 장면은 합성 타입 하나에 최대 HP 100을 공급한다. 실제 타입/SHP 로더 검사가 아니다.
std::vector<RiftTypeRecord> Types(OriginalEdition edition) {
    auto types=netstorm::test::MakeFormTypeInputs(edition==OriginalEdition::Patch1078 ? 188U : 171U);
    types[100].flags1=0x10;types[100].maxHitPoints=100;types[100].footX=types[100].footY=1;return types;
}
// 실제 번호 할당과 공통 삭제를 공유하며 장치 경계는 출력/반납을 관찰한다.
struct World {
    // patch: 10.78 패치판의 상태 또는 패치판 검사용 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    bool patch;/* pool: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀. 입력 구성 또는 실행 결과 대조에 사용한다. */ SidPool pool;/* hash: 좌표별 객체 후보를 찾는 공간 해시. 입력 구성 또는 실행 결과 대조에 사용한다. */ SquidHash hash;/* spots: 칸별 점유·통행 비트를 읽는 spot 지도. 입력 구성 또는 실행 결과 대조에 사용한다. */ std::vector<std::uint8_t> spots=std::vector<std::uint8_t>(65536);
    // types: 타입 번호로 속성·플래그를 조회하는 타입 표. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<RiftTypeRecord> types;/* unpop: 객체의 공간 등록을 해제하는 Unpop 처리기. 입력 구성 또는 실행 결과 대조에 사용한다. */ SquidUnpop unpop;/* destroy: 객체 삭제의 전처리·공간 해제·후처리를 실행하는 처리기. 입력 구성 또는 실행 결과 대조에 사용한다. */ RawSquidDestroy destroy;/* kernel: 프로세스 등록과 프레임 실행을 담당하는 커널. 입력 구성 또는 실행 결과 대조에 사용한다. */ Kernel kernel;/* clock: 프레임 판정에 현재 게임 시각을 공급하는 시계. 입력 구성 또는 실행 결과 대조에 사용한다. */ SquidProcessState clock;
    // host: Form이나 프로세스의 등록·통지·수명을 연결하는 호스트. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidProcessHost host;/* random: 원본 FUN_004558c0: 상태 0이면 0x0bad0bad로 바꾼 뒤 상태*0x10003+3의 상위 16비트를 limit로 나눈 나머지를 쓴다 (GameRandom). */ GameRandom random;/* visualState: 표시 생성이 공유하는 전역이다. 실제 월드/클라이언트가 소유하며 경계 뒤 현재 값을 다시 읽는다 (ConstructionVisualState). */ ConstructionVisualState visualState;/* frameState: 현재 프레임 변경과 관련 통지에 사용하는 상태. 입력 구성 또는 실행 결과 대조에 사용한다. */ ConstructionFrameState frameState;
    // colors: 팔레트 색 또는 색 인덱스 변환 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::array<std::uint32_t,12> colors{0,1,2,3,4,5,6,7,8,9,10,11};/* palette: 그림의 색 인덱스를 실제 출력 색으로 바꿀 팔레트. 입력 구성 또는 실행 결과 대조에 사용한다. */ ConstructionFramePalette palette{71,11,colors};
    // released: 해제된. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<ConstructionRelease> released;/* allocations: 할당. 입력 구성 또는 실행 결과 대조에 사용한다. */ std::vector<std::uint32_t> allocations;
    // dirty: 갱신요청. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<ConstructionFrameRect> dirty;/* draws: 그리기. 입력 구성 또는 실행 결과 대조에 사용한다. */ std::vector<std::pair<std::int32_t,std::int32_t>> draws;
    // captures: 캡처. 입력 구성 또는 실행 결과 대조에 사용한다.
    // maximumCalls: 최댓값 호출. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::size_t captures{},maximumCalls{};/* parent: 부착·통지 대상인 부모 객체 또는 부모 SID. 입력 구성 또는 실행 결과 대조에 사용한다. */ Sid parent{};/* system: 원본 복원 몸체를 묶는 호스트 어댑터다. 장치 출력/클라이언트 깊이 정렬은 외부 단계다 (std::unique_ptr<ConstructionVisualSystem>). */ std::unique_ptr<ConstructionVisualSystem> system;
    // 부모와 form은 각각 서버/client 번호에서 실제로 할당한다. 삭제 장면의 자산 효과는 완료 통지만 처리한다.
    explicit World(OriginalEdition edition):patch(edition==OriginalEdition::Patch1078),pool(edition,kCapacity,true),types(Types(edition)),
        unpop(pool,hash,spots),destroy(pool,unpop,types),host(pool,types,kernel,destroy,clock,{},AssetHooks()) {
        parent=pool.Allocate(0);auto raw=pool.AllocatedBytes(parent);
        Put(raw,0,patch ? 0x501dd0 : 0x5058d8);raw[10]=100;raw[11]=0;raw[patch ? 34 : 32]=1;raw[patch ? 35 : 33]=255;raw[patch ? 40 : 35]=1;
        Put(raw,14,Bits(20.5F));Put(raw,18,Bits(21.25F));Put(raw,26,0);visualState.palette=71;frameState.now=2.0;
    }
    // 부모 삭제가 form 삭제와 같은 카운터를 공유하는지 검사한다. 공간 자산 효과는 이 검사의 대상이 아니다.
    SquidDestroyHooks AssetHooks() {
        SquidDestroyHooks hooks;hooks.selected=[] { return Sid{}; };
        hooks.emit=[this](const SquidDestroyEvent& event) {
            if (event.effect==SquidDestroyEffect::PreDestroy) destroy.CompletePreDestroy();
            if (event.effect==SquidDestroyEffect::PostDestroy) destroy.CompletePostDestroy();
        };return hooks;
    }
    // 원본 목록의 32비트 확보 크기를 기록한다. 부착은 system이 실제 host로 대체한다.
    RenderRegistryHooks RegistryHooks() {
        RenderRegistryHooks hooks;hooks.reserve=[this](std::uint32_t bytes) { allocations.push_back(bytes);return true; };
        hooks.releaseArray=[] {};return hooks;
    }
    // 실제 부착이 캡처보다 먼저 끝났고 생성 중 객체가 목록과 Kernel 양쪽에 존재하는지 검사한다.
    ConstructionVisualHooks VisualHooks() {
        ConstructionVisualHooks hooks;hooks.reserve=[](std::uint32_t) { return true; };hooks.createPalette=[] { return 71U; };
        hooks.gradient=[](std::uint32_t,std::array<double,3>,std::array<double,3>,double) {};hooks.buildPalette=[](std::uint32_t) {};
        hooks.releaseParticles=[] {};
        hooks.capture=[this](Sid sid) {
            CHECK(sid==parent && system->Size()>0 && kernel.Size()>0);
            const Sid form{static_cast<std::uint16_t>(Get(pool.Slot(parent),6,2))};
            auto* process=dynamic_cast<ConstructionVisualProcess*>(host.FromForm(form));CHECK(process && pool.Slot(form)[10]==17);
            if (process) CHECK(system->Slots()[process->Registration().slot]==process->Registration().token);
            ++captures;return ConstructionVisualImage{5,7,2,3,std::vector<std::uint8_t>(35,17)};
        };return hooks;
    }
    // HP/dirty/Draw는 호출 인자와 픽셀을 읽기만 한다. kill은 system 내부에서 host에 연결한다.
    ConstructionFrameHooks FrameHooks() {
        ConstructionFrameHooks hooks;hooks.maxHitPoints=[this](Sid sid) { CHECK(sid==parent);++maximumCalls;return 100; };
        hooks.invalidate=[this](ConstructionFrameRect rectangle) { dirty.push_back(rectangle); };
        hooks.draw=[this](const ConstructionFrameDraw& request) {
            CHECK(request.pitch==5 && request.clip.right==5 && request.clip.bottom==7 && request.pixels.size()==35);
            draws.emplace_back(request.x,request.y);
        };return hooks;
    }
    // 시스템을 마지막에 소유해 host/Kernel/팔레트보다 먼저 종료한다.
    void CreateSystem(ConstructionVisualHooks visual,ConstructionFrameHooks frame,RenderRegistryHooks registry) {
        system=std::make_unique<ConstructionVisualSystem>(pool,host,visualState,frameState,palette,random,
            std::move(registry),std::move(visual),std::move(frame),[this](ConstructionRelease kind) { released.push_back(kind); });
    }
    // 기본 관찰 경계를 사용하는 시스템이다.
    void CreateSystem() { CreateSystem(VisualHooks(),FrameHooks(),RegistryHooks()); }
    // 부모 HP의 판본별 폭을 쓴다.
    void Hp(std::uint32_t value) { Put(pool.AllocatedBytes(parent),26,value,patch ? 4 : 2); }
    // 완료 소리/공간 효과는 명시 경계로 남기고 진행/완료/form 몸체만 연결한다.
    ConstructionProcessHooks BuildHooks() {
        ConstructionProcessHooks hooks;hooks.reserve=[] { return true; };hooks.loadSound=[](std::string_view) { return 0U; };
        hooks.reserveSound=[] { return false; };hooks.attachSound=[](Sid,std::uint32_t,std::uint32_t,std::uint32_t) {};
        hooks.refresh=[] {};hooks.maxHitPoints=[](Sid) { return 100; };hooks.updateDisplay=[](Sid) {};
        hooks.playAt=[](float,float,std::string_view,std::uint32_t) {};hooks.readySound=[](std::uint32_t) { return 0U; };hooks.play=[](std::uint32_t) {};
        hooks.unpop=[this](Sid sid,std::uint32_t) { pool.AllocatedBytes(sid)[11]|=4; };
        hooks.repop=[this](Sid sid,std::uint32_t flags) { CHECK(flags==9);pool.AllocatedBytes(sid)[11]&=0xfb; };
        hooks.push=[](float,float,std::uint32_t,std::uint32_t) {};return MakeConstructionVisualSystemHooks(pool,*system,std::move(hooks));
    }
};
// 각 완성 객체는 소유 버퍼 세 개와 객체 자체를 차례로 반납한다.
bool Released(const std::vector<ConstructionRelease>& releases,std::size_t count) {
    if (releases.size()!=count*4) return false;
    // 반복된 네 단계가 모두 같은 원본 순서인지 비교한다.
    for (std::size_t i=0;i<releases.size();i+=4)
        if (releases[i]!=ConstructionRelease::Source || releases[i+1]!=ConstructionRelease::Output ||
            releases[i+2]!=ConstructionRelease::Particles || releases[i+3]!=ConstructionRelease::Object) return false;
    return true;
}
}

// 두 판본/생성 방식에서 실제 client form·Kernel 실행·현재 카메라 Draw·자기 삭제와 빈 칸 재사용을 검사한다.
TEST_CASE(ConstructionVisualSystem_AttachRunDrawKillAndReuse) {
    // 공유 팔레트/실제 체인은 판본마다 준비한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        World world(edition);world.CreateSystem();
        // 즉시/일반 건설은 같은 Kernel/소멸 경로를 사용한다.
        for (const bool instant:{false,true}) {
            auto* process=world.system->Add(world.parent,instant);const auto form=process->Form();const auto token=process->Registration().token;
            CHECK(form.value>=5 && form.value<world.pool.Layout().serverFirst && process->Parent()==world.parent);
            CHECK(world.host.FromForm(form)==process && world.kernel.Size()==1 && process->Registration().form==form.value);
            CHECK(process->Registration().slot==0 && process->Registration().zOrder==-1 && process->Fields().visual.instant==instant);
            CHECK((world.pool.Slot(form)[11]&12)==8 && Get(world.pool.Slot(form),16,2)==world.parent.value);
            world.Hp(50);world.kernel.RunFrame();CHECK(process->Fields().visual.lastTime==world.frameState.now && !world.dirty.empty());
            CHECK(process->Registration().left==process->Fields().visual.left && process->Registration().right==process->Fields().visual.right);
            world.draws.clear();world.system->Draw();CHECK(world.draws.size()==1 && world.draws[0]==std::make_pair(326,230));
            world.frameState.now+=0.1;world.frameState.cameraX=4.0F;world.frameState.cameraY=5.0F;world.kernel.RunFrame();world.draws.clear();world.system->Draw();
            CHECK(world.draws.size()==1 && world.draws[0]==std::make_pair(322,225));
            world.pool.AllocatedBytes(world.parent)[world.patch ? 40 : 35]=0;world.kernel.RunFrame();
            CHECK(world.kernel.Size()==0 && world.system->Size()==0 && world.system->Slots()[0]==0 && (world.pool.Slot(form)[11]&1));
            CHECK(world.system->Slots().size()==40 && world.visualState.palette==71 && token!=0);
            world.pool.AllocatedBytes(world.parent)[world.patch ? 40 : 35]=1;world.frameState.cameraX=world.frameState.cameraY=0;
        }
        CHECK(Released(world.released,2) && world.allocations==std::vector<std::uint32_t>{160});
    }
}

// Kernel 등록 직후 Form 생성이 실패해도 원래 예외를 돌리고 등록 칸을 재사용한다.
TEST_CASE(ConstructionVisualSystem_FormCreationFailureCleansUnattachedProcess) {
    // 두 판본 모두 실패 객체를 반납한 뒤 같은 Kernel/표시 슬롯에 정상 부착할 수 있어야 한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        World world(edition);world.CreateSystem();const auto formType=world.clock.processFormType;
        world.clock.processFormType=4;bool rejected=false; // Host의 TYPE 사본 대신 실제 공유 번호를 생성자 없는 TYPE4로 바꾼다.
        try { static_cast<void>(world.system->Add(world.parent,false)); }
        catch (const std::logic_error& error) { rejected=std::string_view(error.what())=="Factory의 선택된 원문 진단 장치 미연결"; }
        CHECK(rejected && world.kernel.Size()==0 && world.system->Size()==0 && world.system->Slots().size()==40 && world.system->Slots()[0]==0);
        CHECK(Get(world.pool.Slot(world.parent),6,2)==0);
        world.clock.processFormType=formType;auto* process=world.system->Add(world.parent,false);
        CHECK(process && world.kernel.Size()==1 && world.system->Size()==1 && process->Registration().slot==0);
        CHECK(Throws([&] { world.host.DiscardUnattached(*process); }) && world.kernel.Size()==1 && world.system->Size()==1); // 정상 Form의 공통 삭제 경로를 우회하지 못한다.
    }
}

// Start는 표시를 먼저 붙이고 그 뒤 HP 진행을 붙인다. 완료의 abstract 해제 뒤 다음 Kernel 순회에서 표시가 종료된다.
TEST_CASE(ConstructionVisualSystem_StartRunsBothProcessesToCompletion) {
    // 두 판본과 기본 10초/지정 8초 건설을 같은 실제 커널로 실행한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        World world(edition);world.CreateSystem();RawContainedLookup contained(world.pool,[&](Sid form,std::uint32_t flags) {
            auto* process=world.host.FromForm(form);CHECK(process);if (process) world.host.Kill(*process,flags);
        });
        // 표시 타입 17과 HP 진행 타입 30의 생성 순서도 검사한다.
        for (const auto duration:{0.0F,8.0F}) {
            ConstructionProcessState state;state.now=2.0;
            auto hooks=MakeContainedConstructionHooks(world.pool,contained,world.BuildHooks());
            RawConstructionProcess build(world.pool,world.types,state,std::move(hooks),&world.host);build.Start(world.parent,duration);
            auto* visual=dynamic_cast<ConstructionVisualProcess*>(world.kernel.Get(1));auto* progress=dynamic_cast<ConstructionProcess*>(world.kernel.Get(2));
            CHECK(world.kernel.Size()==2 && visual && progress);if (!visual || !progress) return;
            CHECK(visual->Fields().visual.instant==(duration==0.0F) && Get(world.pool.Slot(progress->Form()),4,2)==visual->Form().value);
            const auto end=duration==0.0F ? 12.0 : 10.0;world.frameState.now=state.now=6.0;world.kernel.RunFrame();
            CHECK(Get(world.pool.Slot(world.parent),26,world.patch ? 4 : 2)==(duration==0.0F ? 40U : 50U));
            world.frameState.now=state.now=end;world.kernel.RunFrame();CHECK(world.kernel.Size()==1 && world.system->Size()==1);
            CHECK(!(world.pool.Slot(world.parent)[world.patch ? 40 : 35]&1));world.kernel.RunFrame();
            CHECK(world.kernel.Size()==0 && world.system->Size()==0 && Get(world.pool.Slot(world.parent),6,2)==0);
            world.Hp(0);world.pool.AllocatedBytes(world.parent)[world.patch ? 40 : 35]=1;
        }
        CHECK(Released(world.released,2));
    }
}

// 실제 contained 조회가 가장 최근 표시만 지우며 다른 표시/Regular/부모 링크는 보존한다.
TEST_CASE(ConstructionVisualSystem_ContainedRemovalPreservesOtherProcesses) {
    World world(OriginalEdition::Patch1078);world.CreateSystem();auto* first=world.system->Add(world.parent,false);const auto firstForm=first->Form();
    auto* second=world.system->Add(world.parent,true);const auto secondForm=second->Form();auto* regular=world.host.AddRegular(world.parent,1,1.0F);
    RawContainedLookup contained(world.pool,[&](Sid sid,std::uint32_t flags) { CHECK(flags==0);world.host.Kill(*world.host.FromForm(sid),flags); });
    CHECK(contained.Find(world.parent,17)==secondForm);static_cast<void>(contained.Find(world.parent,17,0,true));
    CHECK(world.kernel.Size()==2 && world.system->Size()==1 && world.system->Slots()[0]!=0 && world.system->Slots()[1]==0);
    CHECK((world.pool.Slot(secondForm)[11]&1) && Get(world.pool.Slot(regular->Form()),4,2)==firstForm.value);
    static_cast<void>(contained.Find(world.parent,17,0,true));CHECK(world.kernel.Size()==1 && world.system->Size()==0 && Released(world.released,2));
    world.host.Kill(*regular,0);CHECK(Get(world.pool.Slot(world.parent),6,2)==0);
}

// 부모가 지워질 때 공통 종속 삭제→Kernel 소멸→버퍼/등록 제거→form 반납을 모두 거친다.
TEST_CASE(ConstructionVisualSystem_ParentDestructionReleasesAllVisuals) {
    // 부모의 공간 Unpop은 별도 복원 범위이므로 이미 void인 부모의 공통 삭제를 실행한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        World world(edition);world.CreateSystem();const auto first=world.system->Add(world.parent,false)->Form();const auto second=world.system->Add(world.parent,true)->Form();
        world.pool.AllocatedBytes(world.parent)[11]|=4;world.destroy.Destroy(world.parent,0,world.host.Hooks());
        CHECK(world.kernel.Size()==0 && world.system->Size()==0 && world.system->Slots()[0]==0 && world.system->Slots()[1]==0);
        CHECK((world.pool.Slot(first)[11]&1) && (world.pool.Slot(second)[11]&1) && (world.pool.Slot(world.parent)[11]&1));
        CHECK(world.destroy.PreDepth()==0 && world.destroy.PostDepth()==0 && Released(world.released,2));
    }
}

// 어댑터가 먼저 끝나도 살아 있는 host/Kernel에 dangling system 참조나 form을 남기지 않는다.
TEST_CASE(ConstructionVisualSystem_ShutdownDeletesRemainingForms) {
    World world(OriginalEdition::Patch1078);world.CreateSystem();const auto first=world.system->Add(world.parent,false)->Form();const auto second=world.system->Add(world.parent,true)->Form();
    world.system.reset();CHECK(world.kernel.Size()==0 && Get(world.pool.Slot(world.parent),6,2)==0 && Released(world.released,2));
    CHECK((world.pool.Slot(first)[11]&1) && (world.pool.Slot(second)[11]&1) && world.visualState.palette==71);
}

// 부착 전/후 실패는 기존 표시를 보존하고 새 Kernel/form/표시 칸을 정리한다.
TEST_CASE(ConstructionVisualSystem_FailedCreationRollsBackRegistrationAndForm) {
    World world(OriginalEdition::Patch1078);bool failObject=false,failCapture=false;auto hooks=world.VisualHooks();auto capture=hooks.capture;
    hooks.reserve=[&](std::uint32_t bytes) { return !(failObject && bytes==136); };
    hooks.capture=[&](Sid sid) { if (failCapture) throw std::runtime_error("캡처 실패 입력");return capture(sid); };
    world.CreateSystem(hooks,world.FrameHooks(),world.RegistryHooks());auto* alive=world.system->Add(world.parent,false);const auto form=alive->Form();
    failObject=true;CHECK(Throws([&] { world.system->Add(world.parent,false); }));failObject=false;
    failCapture=true;CHECK(Throws([&] { world.system->Add(world.parent,false); }));failCapture=false;
    world.visualState.processType=100;CHECK(Throws([&] { world.system->Add(world.parent,false); }));world.visualState.processType=17;
    CHECK(world.kernel.Size()==1 && world.system->Size()==1 && world.host.FromForm(form)==alive && world.system->Slots()[1]==0);
    CHECK(Get(world.pool.Slot(world.parent),6,2)==form.value);auto* next=world.system->Add(world.parent,true);CHECK(next->Registration().slot==1 && world.system->Size()==2);
}

// 캡처 중 Kernel/Draw 호출은 아직 생성 중인 객체를 실행하지 않고, 중첩 생성 거부 뒤 다음 생성은 정상이다.
TEST_CASE(ConstructionVisualSystem_CreationReentrySkipsIncompleteBuffers) {
    World world(OriginalEdition::Patch1078);auto hooks=world.VisualHooks();auto capture=hooks.capture;
    hooks.capture=[&](Sid sid) {
        const auto calls=world.maximumCalls;const auto draws=world.draws.size();world.kernel.RunFrame();world.system->Draw();
        CHECK(world.maximumCalls==calls && world.draws.size()==draws);
        std::array<RenderCollectionEntry,1> work{};CHECK(world.system->Collect({-1000,-1000,1000,1000},work,1)==0);
        CHECK(Throws([&] { world.system->Add(world.parent,false); }));return capture(sid);
    };world.CreateSystem(hooks,world.FrameHooks(),world.RegistryHooks());world.system->Add(world.parent,false);world.kernel.RunFrame();
    CHECK(world.maximumCalls==1 && world.system->Size()==1);
}

// Draw 콜백이 현재 객체를 지우고 목록을 40→80칸으로 늘려도 해제된 span/객체를 재사용하지 않는다.
TEST_CASE(ConstructionVisualSystem_DrawDeletionAndListGrowth) {
    World world(OriginalEdition::Patch1078);auto hooks=world.FrameHooks();bool changed=false;std::size_t draws=0;ConstructionVisualProcess* first=nullptr;
    hooks.draw=[&](const ConstructionFrameDraw& request) {
        CHECK(request.pixels.size()==35);++draws;if (changed) return;changed=true;world.host.Kill(*first,0);
        // 이미 지난 슬롯 0은 다음 Draw, 이후 슬롯은 같은 Draw에서 제출되는 어댑터 순서다.
        for (std::size_t i=0;i<41;++i) world.system->Add(world.parent,false);
    };world.CreateSystem(world.VisualHooks(),hooks,world.RegistryHooks());first=world.system->Add(world.parent,false);world.system->Draw();
    CHECK(draws==41 && world.system->Size()==41 && world.system->Slots().size()==80 && world.allocations==std::vector<std::uint32_t>({160,320}));
    world.system->Draw();CHECK(draws==82 && Released(world.released,1));world.system.reset();CHECK(world.kernel.Size()==0 && Released(world.released,42));
}

// 실제 프레임이 갱신한 영역을 선별하고 signed 깊이로 정렬해 현재 카메라 Draw에 제출한다.
TEST_CASE(RenderCollection_VisibleConstructionSubmission) {
    // 두 판본에서 같은 host/Kernel/collector/그리기 경로를 실행한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        World world(edition);world.CreateSystem();auto* first=world.system->Add(world.parent,false);
        world.pool.AllocatedBytes(world.parent)[world.patch ? 35 : 33]=7;auto* second=world.system->Add(world.parent,false);
        world.pool.AllocatedBytes(world.parent)[world.patch ? 35 : 33]=0;auto* third=world.system->Add(world.parent,false);
        world.Hp(50);world.kernel.RunFrame();std::array<RenderCollectionEntry,3> work{};
        const RenderWorldRect view{20,20,22,23};
        CHECK(netstorm::client::DrawVisibleConstruction(*world.system,view,work)==3 && world.draws.size()==3);
        CHECK(work[0].token==second->Registration().token && work[1].token==third->Registration().token && work[2].token==first->Registration().token);
        CHECK(work[0].depth==7 && work[1].depth==0 && work[2].depth==-1 && work[0].kind==3);
        world.draws.clear();CHECK(netstorm::client::DrawVisibleConstruction(*world.system,{100,100,110,110},work)==0 && world.draws.empty());
        const auto right=first->Registration().right/world.visualState.scaleX;
        CHECK(netstorm::client::DrawVisibleConstruction(*world.system,{right,20,right+1,23},work)==0 && world.draws.empty());
        world.frameState.cameraX=4;world.frameState.cameraY=5;
        CHECK(netstorm::client::DrawVisibleConstruction(*world.system,view,std::span(work).first(2))==2 && world.draws.size()==2);
        CHECK(work[0].token==second->Registration().token && work[1].token==first->Registration().token && world.draws[0]==std::make_pair(322,225));
        world.draws.clear();CHECK(netstorm::client::DrawVisibleConstruction(*world.system,view,work,false)==3);
        CHECK(work[0].token==first->Registration().token && work[1].token==second->Registration().token && work[2].token==third->Registration().token);
    }
}

// 수집 후 삭제된 토큰은 건너뛰고 재사용된 슬롯의 새 객체를 이전 목록에 섞지 않는다.
TEST_CASE(RenderCollection_SnapshotDeletionAndReuse) {
    World world(OriginalEdition::Patch1078);world.CreateSystem();auto* first=world.system->Add(world.parent,false);auto* second=world.system->Add(world.parent,false);
    std::array<RenderCollectionEntry,3> work{};CHECK(world.system->Collect({20,20,22,23},work,3)==2);const auto oldToken=work[0].token;
    world.host.Kill(*first,0);auto* replacement=world.system->Add(world.parent,false);
    CHECK(replacement->Registration().slot==0 && replacement->Registration().token!=oldToken);
    world.system->DrawCollected(std::span(work).first(2));CHECK(world.draws.size()==1 && work[1].token==second->Registration().token);
    world.draws.clear();work[0].kind=2;CHECK(Throws([&] { world.system->DrawCollected(std::span(work).first(1)); }));CHECK(world.draws.empty());
}

// 원본 작은 구간 정렬의 두 동률 항목 순서를 유지하고 비유한 좌표는 그리기 전에 거부한다.
TEST_CASE(RenderCollection_SmallTiesAndInvalidSortCoordinates) {
    World world(OriginalEdition::Patch1078);world.CreateSystem();auto* first=world.system->Add(world.parent,false);auto* second=world.system->Add(world.parent,false);
    std::array<RenderCollectionEntry,2> work{};const RenderWorldRect view{20,20,22,23};
    CHECK(netstorm::client::DrawVisibleConstruction(*world.system,view,work)==2);
    CHECK(work[0].token==first->Registration().token && work[1].token==second->Registration().token);
    world.draws.clear();Put(world.pool.AllocatedBytes(world.parent),14,0x7fc00000);
    CHECK(Throws([&] { netstorm::client::DrawVisibleConstruction(*world.system,view,work); }));CHECK(world.draws.empty());
}

// 실제 건설 표시도 9항목 동률에서 판본별 원본 CRT 순서로 제출한다.
TEST_CASE(DrawSort_ConstructionUsesNativeTieOrder) {
    const auto rows=LoadFixture(NETSTORM_DRAWSORT_FIXTURE).rows;
    // 실제 host/Kernel의 토큰은 원본 관찰과 같은 1~9 순서로 만들어진다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        World world(edition);world.CreateSystem();
        // 같은 부모의 같은 깊이/좌표를 갖는 표시 객체를 9개 등록한다.
        for (int index=0;index<9;++index) world.system->Add(world.parent,false);
        std::array<RenderCollectionEntry,9> work{};
        CHECK(netstorm::client::DrawVisibleConstruction(*world.system,{20,20,22,23},work)==9 && world.draws.size()==9);bool found=false;
        // 원본 저장 관찰의 동률 행에서 최종 토큰만 읽는다. 기대 정렬은 계산하지 않는다.
        for (const auto& row:rows) {
            if (row[0]!=(world.patch ? "originals" : "originalCD") || row[1]!="Sort" || !row[2].starts_with("9,0,")) continue;found=true;
            // 원본 16바이트 항목의 +8 DWORD 토큰을 같은 출력 위치와 비교한다.
            for (std::size_t index=0;index<work.size();++index) {
                std::array<std::uint8_t,4> bytes{};
                // 원본 토큰을 little endian으로 읽는다.
                for (std::size_t byte=0;byte<bytes.size();++byte) bytes[byte]=static_cast<std::uint8_t>(std::stoul(row[4].substr(index*32+16+byte*2,2),nullptr,16));
                CHECK(work[index].token==Get(bytes,0));
            }
        }
        CHECK(found);
    }
}

// 서로 다른 풀이나 누락된 장치 경계는 생성 전에 거부한다. 캡처 중 취소된 객체도 다시 접근하지 않는다.
TEST_CASE(ConstructionVisualSystem_RejectsForeignPoolAndHandlesCaptureCancellation) {
    World world(OriginalEdition::Patch1078);World other(OriginalEdition::Patch1078);auto frame=world.FrameHooks();frame.draw={};
    CHECK(Throws([&] { world.CreateSystem(world.VisualHooks(),frame,world.RegistryHooks()); }));
    CHECK(Throws([&] { ConstructionVisualSystem invalid(other.pool,world.host,world.visualState,world.frameState,world.palette,world.random,
        world.RegistryHooks(),world.VisualHooks(),world.FrameHooks(),[](ConstructionRelease) {}); }));
    auto visual=world.VisualHooks();bool cancel=true;visual.capture=[&](Sid) {
        if (cancel) { const Sid form{static_cast<std::uint16_t>(Get(world.pool.Slot(world.parent),6,2))};world.host.Kill(*world.host.FromForm(form),0); }
        return ConstructionVisualImage{5,7,2,3,std::vector<std::uint8_t>(35,17)};
    };world.CreateSystem(visual,world.FrameHooks(),world.RegistryHooks());CHECK(Throws([&] { world.system->Add(world.parent,false); }));
    CHECK(world.kernel.Size()==0 && world.system->Size()==0 && world.system->Slots()[0]==0);
    cancel=false;world.system->Add(world.parent,false);CHECK(world.kernel.Size()==1 && world.system->Size()==1);
    CHECK(Throws([&] { MakeConstructionVisualSystemHooks(other.pool,*world.system,{}); }));
}

// 실제 건설 두 프로세스가 UI/묶음/자산/미리보기와 한 번 정렬되며 공통 분배에서 원래 출력 버퍼를 그린다.
TEST_CASE(DrawSubmission_ActualConstructionMergesWithOtherKinds) {
    using namespace netstorm::client;
    // 두 판본의 실제 form/Kernel/가시 수집/Draw를 같은 혼합 목록에 연결한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        World world(edition);std::vector<std::string> drawn;const std::uint8_t* firstPixels=nullptr;
        auto frame=world.FrameHooks();const auto draw=frame.draw;
        frame.draw=[&](const ConstructionFrameDraw& request) { draw(request);drawn.push_back(request.pixels.data()==firstPixels ? "C1" : "C2"); };
        world.CreateSystem(world.VisualHooks(),frame,world.RegistryHooks());auto* first=world.system->Add(world.parent,false);
        firstPixels=first->Fields().visual.output.data();world.pool.AllocatedBytes(world.parent)[world.patch ? 35 : 33]=7;
        auto* second=world.system->Add(world.parent,false);world.Hp(50);world.kernel.RunFrame();
        std::array<RenderCollectionEntry,2> members{{{0,0,77,20,0,0},{0,0,78,100,4,2}}};std::int32_t count=2;
        const std::array<DrawGroupView,1> groups{{{500,members,&count}}};DrawCollectionHooks collect;
        collect.ui=[](auto,auto output,auto limit) { CHECK(limit==10);output[0]={0,0,99,30,2,0};return 1; };
        collect.groups=[&](auto,auto,bool& covered)->std::span<const DrawGroupView> { covered=true;return groups; };
        collect.objects=[](auto,auto output,auto limit) { CHECK(limit==6);output[0]={0,0,103,5,0,0};return 1; };
        collect.preview=[](auto,auto output,auto limit) { CHECK(limit==5);output[0]={0,0,104,-30,4,2};return 1; };
        DrawDispatchHooks dispatch;
        dispatch.ui=[&](auto token) { drawn.push_back("U"+std::to_string(token)); };
        dispatch.sprite=[&](const auto& entry) { drawn.push_back("S"+std::to_string(entry.token)); };
        dispatch.group=[&](auto token) { CHECK(token==500);return groups[0]; };
        dispatch.preview=[&](const auto& entry) { CHECK(entry.tail==2);drawn.push_back("P"+std::to_string(entry.token)); };
        std::array<RenderCollectionEntry,10> work{};DrawCollectionRequest request{{0,0,500,500},{20,20,22,23},{19,19,24,24},0,17};
        const auto result=DrawVisibleScene(*world.system,request,work,collect,{},dispatch);
        CHECK(result.count==6 && result.backgroundCovered && world.draws.size()==2);
        CHECK(drawn==std::vector<std::string>({"U99","S77","S78","C2","S103","C1","P104"}));
        CHECK(work[2].token==second->Registration().token && work[4].token==first->Registration().token);
        drawn.clear();world.draws.clear();CHECK(DrawVisibleScene(*world.system,request,work,collect,{},dispatch,false).count==6);
        CHECK(drawn==std::vector<std::string>({"U99","C1","C2","S77","S78","S103","P104"}));
        drawn.clear();world.draws.clear();request.dirtyFlags=4;
        const auto uiOnly=DrawVisibleScene(*world.system,request,work,collect,{},dispatch);
        CHECK(uiOnly.count==1 && !uiOnly.backgroundCovered && drawn==std::vector<std::string>({"U99"}) && world.draws.empty());
    }
}

// 앞선 종류의 Draw가 건설 토큰을 삭제해도 현재 슬롯의 새 토큰을 이전 목록에 섞지 않는다.
TEST_CASE(DrawSubmission_ConstructionDeletionDuringMixedDispatch) {
    using namespace netstorm::client;World world(OriginalEdition::Patch1078);world.CreateSystem();
    auto* first=world.system->Add(world.parent,false);const auto old=first->Registration().token;ConstructionVisualProcess* replacement=nullptr;
    DrawCollectionHooks collect;collect.ui=[](auto,auto output,auto) { output[0]={0,0,99,30,2,0};return 1; };
    DrawDispatchHooks dispatch;dispatch.ui=[&](auto) { world.host.Kill(*first,0);replacement=world.system->Add(world.parent,false); };
    std::array<RenderCollectionEntry,2> work{};
    CHECK(DrawVisibleScene(*world.system,{{},{20,20,22,23},{20,20,22,23},0,0},work,collect,{},dispatch).count==2);
    CHECK(world.draws.empty() && replacement && replacement->Registration().token!=old && work[1].token==old && Released(world.released,1));
    world.system->DrawToken(replacement->Registration().token);CHECK(world.draws.size()==1);
}
