// 번개를 실제 World/Host/Form에 붙여 자연 종료·중단·부모 삭제의 단일 수명을 검사한다.
#include "OriginalInputs.h"
#include "DudeSpawnSupport.h"
#include "client/ThunderProcess.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientChallengeGlobals.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawProcessSummary.h"
#include <algorithm>
#include <array>
#include <string>

namespace { // 입력 팔레트 장치만 명시하고 객체/프로세스 계산은 실제 공통 모듈을 쓴다.
using namespace netstorm::client;using namespace netstorm::o; // 검사 대상 제품의 타입을 직접 사용한다.
// 본래 지면/다리 TYPE를 공유하는 실제 World 처리기를 구성한다.
BridgeConnectState ThunderLinks() { BridgeConnectState value;value.bridgeType=82;value.islandType=94;value.stalagType=95;value.connectorType=155;value.noIslandType=157;return value; }
// 벽시계/표시 모드/팔레트만 외부 입력이며 Kernel과 물리 Form은 실제 제품이다.
struct ThunderScene {
    std::shared_ptr<RawSurfaceStorage> storage=MakeRawSurfaceStorage(netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078).game); // 같은 실제188TYPE/팔레트 자산이다.
    RawSurfaceWorld world{OriginalEdition::Patch1078,storage->types,storage->frames,storage->shapes,ThunderLinks(),97,nullptr,storage}; // 같은 물리 Pool/Host의 짧은 대여다.
    RawWorldCore core=world.Core(); // 각 모듈이 사용하는 실제 참조만 빌린다.
    std::array<ScreenColor,256> palette{};double wall{};bool full{};unsigned reads{},applies{},restores{},destructs{};ProcessId removed{}; // 순수 장치 입력과 효과 관측이다.
    // 현재 화면의 같은 부분 팔레트 장치를 효과에 전달한다.
    PaletteFlashHooks Hooks() {
        return {[this] { return wall; },[this] { return full; },[this](unsigned start,unsigned count,ScreenColor* destination) { ++reads;std::copy_n(palette.data()+start,count,destination); },
            [this](unsigned,unsigned,ScreenColor*) { ++applies; },[this] { ++restores; }};
    }
    // 실제 타입 생성자가 초기화한 void 다리를 부모로 사용한다. 별도 공간 Pop은 필요하지 않다.
    Sid Parent() { return core.factory.Create(82,2); }
    Sid Head(Sid parent) const { const auto raw=core.pool.Slot(parent);return Sid{static_cast<std::uint16_t>(raw[6]|(std::uint16_t(raw[7])<<8))}; } // 실제 부모+6 WORD를 읽어 별도 종속 목록을 만들지 않는다.
    // 실제 TYPE55·flags10으로 등록하며 초기화 직전의 원문 장치 수명도 검사한다.
    ThunderProcess* Attach(Sid parent) {
        auto process=std::make_unique<ThunderProcess>(full,Hooks(),[this](ProcessId id) { ++destructs;removed=id; });CHECK(reads==0);
        return static_cast<ThunderProcess*>(core.processes.Attach(std::move(process),kThunderProcessType,parent,0x10));
    }
};
}

// 메타 번개가 참조하는 현재 참가자 객체는 원문 위치와 현재 기록 변경을 그대로 따른다.
TEST_CASE(ThunderProcess_MetaParticipantObjectUsesCurrentRecord) {
    ClientChallengeGlobals challenge;CHECK(challenge.Prepare({}));
    auto first=challenge.Participant(1);auto second=challenge.Participant(2);
    CHECK(challenge.ParticipantObject(1)==0 && challenge.ParticipantObject(2)==0);
    first[0xb8]=0x34;first[0xb9]=0x12;first[0xba]=0x56;first[0xbb]=0x78;second[0xb8]=0x9a;
    CHECK(challenge.ParticipantObject(1)==0x78561234U && challenge.ParticipantObject(2)==0x9aU);
    first[0xb8]=0;first[0xb9]=0;first[0xba]=0;first[0xbb]=0;
    CHECK(challenge.ParticipantObject(1)==0 && challenge.ParticipantObject(2)==0x9aU);
}

// 참가자에 기록한 실제 부모를 읽어 번개 Form을 붙이고 같은 부모 삭제로 회수한다.
TEST_CASE(ThunderProcess_MetaParticipantObjectOwnsRealForm) {
    ThunderScene scene;ClientChallengeGlobals challenge;CHECK(challenge.Prepare({}));
    const auto parent=scene.Parent();auto record=challenge.Participant(3);
    record[0xb8]=static_cast<std::uint8_t>(parent.value);record[0xb9]=static_cast<std::uint8_t>(parent.value>>8);
    auto* process=scene.Attach(Sid{static_cast<std::uint16_t>(challenge.ParticipantObject(3))});CHECK(process!=nullptr);if (!process) return;
    const auto form=process->Form();const auto id=scene.core.kernel.Find(*process);
    CHECK(process->Parent()==parent && SquidForms(scene.core.pool).Parent(form)==parent && scene.Head(parent)==form);
    scene.core.destroy.Destroy(parent,0x10,scene.core.processes.Hooks());
    CHECK(scene.core.kernel.Get(id)==nullptr && scene.destructs==1 && (scene.core.pool.Slot(form)[11]&1));
}

// 실제 Form에 붙은 번개가 연결되고 자연 종료하는지와 요약 출력을 검사한다.
TEST_CASE(ThunderProcess_RealFormNaturalEndAndSummary) {
    ThunderScene scene;const auto parent=scene.Parent();auto* process=scene.Attach(parent);CHECK(process!=nullptr);if (!process) return;
    const auto form=process->Form();const auto id=scene.core.kernel.Find(*process);CHECK(id!=0 && scene.reads==2);CHECK(process->Parent()==parent);CHECK(scene.core.pool.Slot(form)[10]==55);
    CHECK(SquidForms(scene.core.pool).Parent(form)==parent);CHECK(scene.Head(parent)==form);
    std::string summary;ProcessSummaryHooks hooks;
    hooks.slot=[&](auto slot) { return reinterpret_cast<ProcessSummaryHandle>(scene.core.kernel.Get(slot)); };
    hooks.form=[](auto token) { return static_cast<SquidProcess*>(reinterpret_cast<BaseProcess*>(token))->Form().value; };
    hooks.parent=[](auto token) { return std::int32_t(static_cast<SquidProcess*>(reinterpret_cast<BaseProcess*>(token))->Parent().value); };
    hooks.open=[](auto path,auto mode) { CHECK(path=="procSumm.txt" && mode=="wb");return ProcessSummaryHandle{1}; };
    hooks.write=[&](auto,std::string_view row) { summary+=row; };hooks.close=[](auto) {};
    WriteRawProcessSummary(scene.core.pool,scene.core.types,hooks);CHECK(summary.find(std::string(ProcessSummaryTypeName(55)))!=std::string::npos);
    scene.wall=1.0;scene.core.kernel.RunFrame();CHECK(scene.core.kernel.Get(id)==nullptr);CHECK(scene.destructs==1 && scene.removed==id);CHECK(scene.applies==0 && scene.restores==0);
    CHECK(scene.core.pool.Slot(form)[11]&1);CHECK(scene.Head(parent).value==0);
}

// 번개를 취소하면 화면 복구와 파괴가 한 번만 일어나는지 검사한다.
TEST_CASE(ThunderProcess_RealFormCancelRestoresCurrentScreenOnce) {
    ThunderScene scene;scene.full=true;const auto parent=scene.Parent();auto* process=scene.Attach(parent);CHECK(process!=nullptr);if (!process) return;
    const auto form=process->Form();scene.core.kernel.RunFrame();CHECK(scene.applies==1 && scene.restores==0);
    scene.core.processes.Kill(*process,0x10);CHECK(scene.destructs==1 && scene.restores==1);CHECK(scene.core.kernel.Size()==0);CHECK(scene.core.pool.Slot(form)[11]&1);CHECK(scene.Head(parent).value==0);
}

// 부모가 삭제되면 번개 프로세스와 Form도 함께 반납되는지 검사한다.
TEST_CASE(ThunderProcess_ParentDestroyReleasesSameProcess) {
    ThunderScene scene;scene.full=true;const auto parent=scene.Parent();auto* process=scene.Attach(parent);CHECK(process!=nullptr);if (!process) return;
    const auto form=process->Form();const auto id=scene.core.kernel.Find(*process);scene.core.destroy.Destroy(parent,0x10,scene.core.processes.Hooks());
    CHECK(scene.core.kernel.Get(id)==nullptr);CHECK(scene.destructs==1 && scene.restores==1);CHECK((scene.core.pool.Slot(parent)[11]&1) && (scene.core.pool.Slot(form)[11]&1));
}

// 명령의 signed 밝기가 실제 Form 생성자를 거쳐 같은 팔레트 계산에 도달한다.
TEST_CASE(IssueCommands_ThunderBrightnessUsesActualFormPalette) {
    ThunderScene scene;scene.full=true;const auto parent=scene.Parent();ScreenColor observed{};
    for (auto& color:scene.palette) { color.red=100;color.green=120;color.blue=140; } //구별되는 원래 채널을 명시 입력한다.
    auto hooks=scene.Hooks();hooks.applyPalette=[&](unsigned start,unsigned count,ScreenColor* colors) { CHECK(start==228 && count==18);++scene.applies;observed=colors[0]; };
    auto process=std::make_unique<ThunderProcess>(true,std::move(hooks),[&](ProcessId) { ++scene.destructs; },-17);
    auto* attached=scene.core.processes.Attach(std::move(process),kThunderProcessType,parent,0x10);CHECK(attached!=nullptr);if (!attached) return;
    scene.core.kernel.RunFrame();CHECK(scene.applies==1 && observed.red==83 && observed.green==103 && observed.blue==123);
    scene.core.processes.Kill(*attached,0x10);CHECK(scene.destructs==1 && scene.restores==1);
}

// 현재 Client FrameTime/Kernel과 checking owner를 빌린 같은 프로세스의 자연 종료/정리를 확인한다.
TEST_CASE(PaletteFrameChecking_ActualClientClockKernelAndFormRetirement) {
    ClientOptions options;options.gameDirectory=::netstorm::test::PatchRoot();options.noAudio=true;Client client(std::move(options));const auto clock=client.FrameClockOwner();clock->wall=4.0;clock->game=0;
    auto storage=MakeRawSurfaceStorage(netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078).game);storage->BindChecking(RawCheckingFlag{client.GameplayGlobals()->AiDebug().Checking()});storage->Processes().BindDevices(client.ProcessKernelOwner(),clock);
    RawSurfaceWorld world(OriginalEdition::Patch1078,storage->types,storage->frames,storage->shapes,ThunderLinks(),97,nullptr,storage);auto core=world.Core();const auto parent=core.factory.Create(82,2);unsigned reads{},applies{},restores{},destroyed{};
    auto process=std::make_unique<ThunderProcess>(true,PaletteFlashHooks{[clock] { return clock->wall; },[] { return true; },[&](auto,auto count,auto colors) { ++reads;std::fill_n(colors,count,ScreenColor{10,20,30,99}); },[&](auto,auto,auto) { ++applies; },[&] { ++restores; }},[&](ProcessId) { ++destroyed; });
    auto* attached=core.processes.Attach(std::move(process),kThunderProcessType,parent,0x10);CHECK(attached!=nullptr && reads==2);if (!attached) return;const auto form=attached->Form();const auto id=client.GetKernel().Find(*attached);CHECK(id!=0 && &core.kernel==&client.GetKernel());client.Pause(true);
    client.GameplayGlobals()->AiDebug().Checking()=(-2147483647-1);clock->wall=4.125;client.GetKernel().RunFrame();CHECK(applies==1 && restores==0 && destroyed==0 && client.GetKernel().Get(id)!=nullptr && client.Paused() && clock->game==0);
    client.GameplayGlobals()->AiDebug().Checking()=-1;clock->wall=4.51;client.GetKernel().RunFrame();CHECK(restores==1 && destroyed==1 && !client.GetKernel().Get(id) && (core.pool.Slot(form)[11]&1) && core.pool.Slot(parent)[6]==0 && core.pool.Slot(parent)[7]==0); // 종료 전에 initialized0을 써 파괴 시 중복 복구하지 않는다.
    client.Pause(false);CHECK(clock.get()==client.FrameClockOwner().get() && storage->Checking().Read()==0xffffffffU);
}
