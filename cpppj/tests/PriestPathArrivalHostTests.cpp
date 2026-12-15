// 실제 사제/Path/Host가 보간→가상 Halt/Arrival→Path삭제/공간접두/cleanup까지 같은 저장소에서 실행한다.
#include "CarrierArrivalSupport.h"
#include "o/RawPriestArrival.h"
#include "o/RawPriestHalt.h"
#include "o/RawPriestPostPopTail.h"
#include "o/RawPriestForcefield.h"
#include "o/RawPathProcess.h"
#include "o/RawContainedLookup.h"
#include "o/SquidPop.h"
#include "o/SquidUnpop.h"

using namespace netstorm::test::carrierarrival;
// HP200/owner1/비포획/지면6의 실제 사제 VT를 사용하며 선택하지 않은 큰 하위효과는 거부한다.
TEST_CASE(rawPriestArrival_real_path_step_parent_halt_arrival_cleanup_same_host) {
    // 양 판본은 자체 실제 풀/Kernel/시계/사제 후처리/현재 경로를 사용한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        ArrivalScene scene(edition,"{\"boss\":1,\"controlled\":0,\"depth\":1,\"genus\":2162688,\"helper\":0,\"owner\":1,\"path\":1,\"reply\":1001,\"scene\":0}");const bool patch=edition==OriginalEdition::Patch1078;scene.hash.Reset();scene.types[158].flags1=16;scene.types[158].constructorAddress=TypeConstructorAddress(edition,158);scene.types[158].group=0;
        // 경로 Host가 생성하는 네 Form에도 보호 PE의 실제 생성자 메타데이터를 공급한다.
        for (const auto type:{1U,2U,3U,6U}) scene.types[type].constructorAddress=TypeConstructorAddress(edition,type);
        // 실제 사제 생성자에 같은 시작HP/owner/표시억제 입력만 준비한다.
        // Native용 슬롯은 Allocate의 void4를 지웠으므로 같은 풀을 재설정하고 실제5..49 할당 뒤 Factory.Create로 부모50을 만든다.
        SquidFactory factory(scene.pool,scene.types);scene.pool.Reset();for (std::uint16_t sid=5;sid<50;++sid) CHECK(scene.pool.Allocate(2)==Sid{sid});CHECK(factory.Create(158,2)==Sid{50});auto raw=scene.pool.AllocatedBytes(Sid{50});Put(raw,26,200,patch ? 4 : 2);raw[patch ? 34 : 32]=1;raw[patch ? 40 : 35]=0x80;Put(raw,patch ? 36 : 34,0,patch ? 4 : 1);scene.frames[158]=RiftTypeFrames({{'C','P',1,0},{'C','P',2,0}});
        // 전체 보간 구간의 ceil/floor 지면을 같은 spot6으로 준비한다.
        for (int y=20;y<=24;++y) for (int x=20;x<=24;++x) scene.spots[y*256+x]=6;
        SquidPostPop post(scene.pool,scene.types,scene.book);SquidPop pop(scene.pool,scene.hash,scene.spots,nullptr,&post);SquidUnpop unpop(scene.pool,scene.hash,scene.spots);RawSquidDestroy destroy(scene.pool,unpop,scene.types);Kernel kernel(32);SquidProcessState clock;clock.now=0;clock.boss=true;SquidDestroyHooks deletion;
        deletion.selected=[] { return Sid{}; };deletion.emit=ArrivalForbidden<void,const SquidDestroyEvent&>();SquidProcessHost host(scene.pool,scene.types,kernel,destroy,clock,{},deletion);RawPathProcessState pathState{clock};RawContainedLookup lookup(scene.pool,ArrivalForbidden<void,Sid,std::uint32_t>());RawCarrierCheck check(scene.pool,scene.types,scene.spots,ArrivalForbidden<bool,Sid>());PriestHaltState haltState;haltState.boss=true;PriestHaltHooks haltHooks;
        haltHooks.unpop=[&](Sid sid,std::uint32_t flags) { unpop.Unpop(sid,scene.types[158],flags); };haltHooks.pop=[&](Sid sid,float x,float y,std::uint32_t flags) { CHECK(pop.Pop(sid,scene.types[158],1,1,x,y,flags)==RawPopResult::Registered); };haltHooks.carrierPickup=ArrivalForbidden<std::uint32_t,Sid>();haltHooks.nuggetTransfer=ArrivalForbidden<std::uint32_t,Sid>();RawPriestHalt halt(scene.pool,scene.hash,scene.types,scene.spots,check,*scene.priest,*scene.reward,haltState,std::move(haltHooks));PriestPostPopState priestBook;RawPriestPostPop prefix(scene.pool,*scene.reward,priestBook,MakePriestPostPopProcessHooks(host));CarrierPostPopState carrierState;
        RawCarrierPostPop carrier(scene.pool,scene.types,carrierState,MakeCarrierPostPopHooks(scene.pool,post,[&](Sid sid) { static_cast<void>(check.Check(sid)); },ArrivalForbidden<void,float,float,std::uint8_t>()));PriestForcefieldState shieldState;RawPriestForcefield shield(scene.pool,scene.hash,scene.types,shieldState);std::uint32_t shieldQueries=0;PriestPostPopTailHooks tailHooks;
        tailHooks.fall=ArrivalForbidden<void,Sid>();tailHooks.ensureShield=ArrivalForbidden<void,Sid>();tailHooks.clearShield=[&](Sid sid) { CHECK(sid==Sid{50});CHECK(shield.Find(sid)==Sid{});++shieldQueries; };RawPriestPostPopTail tail(scene.pool,prefix,carrier,*scene.priest,scene.frames,scene.spots,std::move(tailHooks));post.SetPriestPostPop(&tail);
        CHECK(pop.Pop(Sid{50},scene.types[158],1,1,20.75F,21.9F,0)==RawPopResult::Registered);scene.actualPath=[&](Sid sid)->RawPathRuntime* { const auto form=lookup.Find(sid,54);auto* process=form.value ? dynamic_cast<RawPathProcess*>(host.FromForm(form)) : nullptr;return process ? &process->Runtime() : nullptr; };
        // 일반 사제 Arrival는 owner1이라 원본 중립 분기에서 현재 섬/임의귀환 효과를 자연 생략한다.
        CanonPlacementTerrainState terrainState;std::vector<PriestPlainCanonType> plain(scene.types.size());CanonPlacementTerrainHooks terrainHooks;terrainHooks.candidatePermission=ArrivalForbidden<bool,const CanonPlacementQuery&,Sid>();terrainHooks.shapePermission=ArrivalForbidden<bool,const CanonPlacementQuery&,const CanonPlacementCell&>();terrainHooks.finishRelations=ArrivalForbidden<bool,const CanonPlacementQuery&,CanonPlacementTerrainState&>();RawCanonPlacementTerrain terrain(scene.pool,scene.types,plain,scene.hash.Entries(0),terrainState,std::move(terrainHooks));std::vector<std::uint8_t> islandBytes(RawIslandRuntime::kBytes);FortFinishOwnerState modes;SquidPostPopList residences;std::uint32_t revision=0,ownerChanged=0;IslandRuntimeHooks islandHooks;
        islandHooks.setResidenceOwner=ArrivalForbidden<void,Sid,std::uint32_t>();islandHooks.assertion=ArrivalForbidden<void,IslandRuntimeAssertion>();RawIslandRuntime islands(scene.pool,scene.hash,islandBytes,modes,residences,revision,ownerChanged,std::move(islandHooks));PriestArrivalState arrivalState;PriestArrivalHooks arrivalHooks;arrivalHooks.destroy=ArrivalForbidden<void,Sid,std::uint32_t>();arrivalHooks.neutralReturn=ArrivalForbidden<void,Sid>();RawPriestArrival arrival(scene.pool,*scene.priest,*scene.reward,terrain,islands,*scene.footprint,*scene.create,*scene.arrival,arrivalState,std::move(arrivalHooks));std::vector<SquidDisplayShape> shapes(scene.types.size());shapes[158].loaded=true;shapes[158].frameCount=2;shapes[158].frames={{1,1,0,0,0,0},{1,1,0,0,0,0}};std::uint32_t halts=0,arrivals=0,cleanups=0;RawPathProcessHooks hooks;
        // 패치 cleanup은귀환장소0이어도contained를조회하므로같은Pool의기존실제FindContained를연결한다.
        PathCleanupHooks finalCleanupHooks;finalCleanupHooks.reserveShared=ArrivalForbidden<bool>();finalCleanupHooks.addShared=ArrivalForbidden<void,Sid,std::uint32_t,float>();
        finalCleanupHooks.contained=[&](Sid sid,std::uint32_t mask,std::uint32_t kind,std::uint32_t index) { return scene.carrier->FindContained(sid,mask,kind,index); };
        finalCleanupHooks.graphFor=ArrivalForbidden<std::uint32_t,Sid>();finalCleanupHooks.ritual=ArrivalForbidden<void,Sid,Sid,std::uint32_t>();finalCleanupHooks.refund=ArrivalForbidden<void,std::uint32_t,std::uint32_t>();finalCleanupHooks.destroy=ArrivalForbidden<void,Sid,std::uint32_t>();RawPathCleanup pathCleanup(scene.pool,scene.hash,scene.types,scene.cleanupState,std::move(finalCleanupHooks));
        hooks.unpop=[&](Sid sid,std::uint32_t flags) { CHECK(sid==Sid{50});unpop.Unpop(sid,scene.types[158],flags); };hooks.pop=[&](Sid sid,RawPathPoint point,std::uint32_t flags) { CHECK(sid==Sid{50});CHECK(pop.Pop(sid,scene.types[158],1,1,point.x,point.y,flags)==RawPopResult::Registered); };hooks.repop=[&](Sid sid,std::uint32_t flags) { const auto current=scene.pool.Slot(sid);CHECK(pop.Pop(sid,scene.types[158],1,1,std::bit_cast<float>(Get(current,14)),std::bit_cast<float>(Get(current,18)),flags)==RawPopResult::Registered); };
        hooks.halt=[&](Sid sid) { ++halts;return halt.Halt(sid); };hooks.arrival=[&](Sid sid,std::uint32_t first,std::uint32_t second) { ++arrivals;return arrival.Arrival(sid,first,second); };hooks.soundId=ArrivalForbidden<std::uint32_t,Sid>();hooks.stepSound=ArrivalForbidden<void,Sid,float,float,std::uint32_t>();hooks.clearBlocked=ArrivalForbidden<void,Sid,RawPathPoint,std::uint32_t,std::uint32_t>();hooks.cleanup=[&](RawPathRuntime& current,Sid parent,std::uint32_t flags) { CHECK(parent==Sid{50} && flags==0x10);++cleanups;pathCleanup.AfterSpatial(current,parent); };
        // span 입력의 수명을 유지하는 실제 두 점/방향/시각 배열이며 이전 입력 비트는 그대로다.
        auto owned=std::make_unique<RawPathProcess>(scene.pool,scene.hash,scene.types,scene.frames,shapes,scene.spots,pathState,std::move(hooks),true);const std::array<RawPathPoint,2> pathPoints{{{20.75F,21.9F},{21.75F,21.9F}}};const std::array<std::int32_t,2> pathDirections{{2,2}};const std::array<double,2> pathTimes{{0,0}};owned->Runtime().SetPath(pathPoints,pathDirections,pathTimes);owned->Runtime().SetMoveAwayDepth(1);owned->Prepare(0,1,90);auto* process=RawPathProcess::Attach(host,std::move(owned),Sid{50},0x10);CHECK(process);const auto form=process->Form();CHECK(scene.actualPath(Sid{50})==&process->Runtime());
        clock.now=0.5;process->RunFrame();process->RunFrame();CHECK(std::bit_cast<float>(Get(scene.pool.Slot(Sid{50}),14))==21.25F);CHECK(arrivals==0 && cleanups==0);clock.now=1;process->RunFrame();CHECK(std::bit_cast<float>(Get(scene.pool.Slot(Sid{50}),14))==21.75F);CHECK(std::bit_cast<float>(Get(scene.pool.Slot(Sid{50}),18))==21.9F);CHECK(halts==4 && arrivals==1 && cleanups==1);CHECK(!host.FromForm(form) && !lookup.Find(Sid{50},54).value && (scene.pool.Slot(form)[11]&1));CHECK(scene.actualPath(Sid{50})==nullptr && kernel.Size()==0);CHECK(shieldQueries>=5 && scene.book.depth==0 && scene.effects.empty());kernel.Clear();
    }
}

// 독립 값형 입력을 반대로 둬도 실제 현재 권한이 중립 귀환/Carrier 위임을 선택한다.
TEST_CASE(PriestArrival_CurrentAuthorityOverridesStaleSnapshot) {
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) for (const bool currentValue:{false,true}) { // 두 판본의 같은 실제 HP/Carrier/섬 모듈이다.
        ArrivalScene scene(edition,"{\"boss\":0,\"controlled\":0,\"depth\":1,\"genus\":2162688,\"helper\":0,\"owner\":0,\"path\":0,\"reply\":1000,\"scene\":0}");
        const bool patch=edition==OriginalEdition::Patch1078;auto raw=scene.pool.AllocatedBytes(Sid{50});Put(raw,26,200,patch ? 4 : 2);raw[patch ? 34 : 32]=0;scene.types[158].maxHitPoints=200; // 전체 HP의 중립 사제를 명시 입력으로 만든다.
        CanonPlacementTerrainState terrainState;std::vector<PriestPlainCanonType> plain(scene.types.size());CanonPlacementTerrainHooks terrainHooks; // 이 HP 분기에서는 지역/배치 순회를 실행하지 않는다.
        terrainHooks.candidatePermission=ArrivalForbidden<bool,const CanonPlacementQuery&,Sid>();terrainHooks.shapePermission=ArrivalForbidden<bool,const CanonPlacementQuery&,const CanonPlacementCell&>();terrainHooks.finishRelations=ArrivalForbidden<bool,const CanonPlacementQuery&,CanonPlacementTerrainState&>();
        RawCanonPlacementTerrain terrain(scene.pool,scene.types,plain,scene.hash.Entries(0),terrainState,std::move(terrainHooks));std::vector<std::uint8_t> islandBytes(RawIslandRuntime::kBytes);FortFinishOwnerState modes;SquidPostPopList residences;std::uint32_t revision{},changed{};IslandRuntimeHooks islandHooks; // 같은 Pool의 실제 읽기 본체다.
        islandHooks.setResidenceOwner=ArrivalForbidden<void,Sid,std::uint32_t>();islandHooks.assertion=ArrivalForbidden<void,IslandRuntimeAssertion>();RawIslandRuntime islands(scene.pool,scene.hash,islandBytes,modes,residences,revision,changed,std::move(islandHooks));
        bool current=!currentValue;PriestArrivalState state;state.boss=!currentValue; // 생성 뒤 owner 변경도 현재 조회에 반영한다.
        const auto bind=[]<class State>(State& selected,const bool& value) { if constexpr (requires { selected.sharedBoss=&value; }) selected.sharedBoss=&value; }; // 수정 전에도 컴파일해 실제 반환 실패를 확인한다.
        bind(state,current);std::uint32_t returns{};PriestArrivalHooks hooks;hooks.destroy=ArrivalForbidden<void,Sid,std::uint32_t>();hooks.neutralReturn=[&](Sid sid) { CHECK(sid==Sid{50});++returns; }; // 중립 귀환 요청만 관측한다.
        RawPriestArrival arrival(scene.pool,*scene.priest,*scene.reward,terrain,islands,*scene.footprint,*scene.create,*scene.arrival,state,std::move(hooks));current=currentValue;
        CHECK(arrival.Arrival(Sid{50},7,8)==(currentValue ? 1001U : 1000U));CHECK(returns==(currentValue ? 1U : 0U));
    }
}
