// 이동/도착은 실제 raw 공간 효과를 호출하고, 자기 삭제 뒤에는 shared watch만 읽는다.
#include "o/RawPathProcess.h"
#include "o/RawPathArrivalParent.h" // 원문 도착/범위 진단과 수명 경계를 공유한다.
#include "o/RawPathHaltParent.h" // 패치의 현재 진단 복귀를 실제 수명 감시와 연결한다.
#include "o/RawPathSearch.h"
#include "o/RawProcessRemoval.h"
#include "o/RawBalloonFrame.h"
#include "o/RawBulfFrame.h"
#include "o/RawWalkerFrame.h"
#include <algorithm>
#include <bit>
#include <cmath>
#include <stdexcept>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawPathProcess 형식의 함수 본문이 있다.
namespace netstorm::o {
// 부착 전/중의 공유 버퍼 작성도 생성 당시의 같은 SID 풀만 사용한다.
const SidPool& RawPathProcess::Pool() const { return pool_; }
// 이 파일 안에서만 쓰는 도우미다: Read, Cell.
namespace {
// 원본 좌표 거의 올림 배율과 사제 프레임의 각도 주기다.
constexpr float kCellBias=0.9999F;
constexpr double kStepAngle=45.0;
// 원본의 정렬되지 않은 raw 필드를 바이트 순서대로 읽는다.
std::uint32_t Read(std::span<const std::uint8_t> raw,std::size_t offset,std::size_t width=4) {
    std::uint32_t value=0;
    // 정렬/호스트 엔디언에 의존하지 않는다.
    for (std::size_t i=0;i<width;++i) value|=static_cast<std::uint32_t>(raw[offset+i])<<(8*i);
    return value;
}
// 원본 _ftol의 int 좌표를 유효 spot 인덱스로 바꾼다.
int Cell(float value,bool biased) {
    const double adjusted=static_cast<double>(value)+(biased ? kCellBias : 0.0);
    if (!std::isfinite(adjusted) || adjusted<0 || adjusted>=256) throw std::out_of_range("경로 지도 좌표");
    return static_cast<int>(adjusted);
}
}
// 필수 하위 가상 효과를 확인한다. 아직 없는 실제 BFS는 Init에서만 명시적으로 진단한다.
RawPathProcess::RawPathProcess(SidPool& pool,const SquidHash& hash,std::span<const RiftTypeRecord> types,
    std::span<const RiftTypeFrames> frames,std::span<const SquidDisplayShape> shapes,std::span<const std::uint8_t> spots,
    RawPathProcessState& state,RawPathProcessHooks hooks,bool priest,bool flying,bool worm,bool balloon,bool dude,bool bulf,bool walker)
    :pool_(pool),hash_(hash),types_(types),frames_(frames),shapes_(shapes),spots_(spots),state_(state),hooks_(std::move(hooks)),priest_(priest),flying_(flying),worm_(worm),balloon_(balloon),dude_(dude),walker_(walker),bulf_(bulf),runtime_(pool.Edition(),priest,0,flying,worm,balloon,dude,bulf,walker) {
    if (types.size()!=frames.size() || types.size()!=shapes.size() || spots.size()!=65536 || !hooks_.unpop || !hooks_.repop || !hooks_.pop || !hooks_.halt || !hooks_.arrival || !hooks_.soundId || !hooks_.stepSound || !hooks_.clearBlocked || !hooks_.cleanup)
        throw std::invalid_argument("경로 월드 연결 누락");
}
// 원본 stack deadFlag가 하는 자기 삭제 관찰을 수명 안전하게 보존한다.
RawPathProcess::~RawPathProcess() { *alive_=false; }
// 직접 부착도 이 모듈의 동일 풀 계약을 확인한다.
RawPathProcess* RawPathProcess::Attach(SquidProcessHost& host,std::unique_ptr<RawPathProcess> process,Sid parent,std::uint32_t flags,Sid form) {
    if (!process || &host.Pool()!=&process->pool_) throw std::invalid_argument("경로 부착 풀 불일치");
    if (process->priest_ && process->pool_.Slot(parent)[10]!=process->state_.priestType) throw std::invalid_argument("사제 경로 부모 타입");
    if (process->dude_ && process->pool_.Slot(parent)[10]!=process->state_.dudeType) throw std::invalid_argument("Dude24 경로 부모 타입");
    if (process->worm_) { const auto kind=process->pool_.Slot(parent)[10];if (kind!=process->state_.sunWalkerType && kind!=process->state_.emptyType) throw std::invalid_argument("웜40의 실제 sunWalker/empty 부착 검사"); }
    const auto type=process->MovementType();
    // 실제48af50은 새 비행 프로세스를 부착하기 전에 기존39를 모두 제거한다.
    if (process->flying_ || process->balloon_ || process->walker_) RemoveAttachedProcesses(host,parent,type);
    return static_cast<RawPathProcess*>(host.Attach(std::move(process),type,parent,flags,form));
}
// 서로 다른 실제 가상 표의 종류를 번호만으로 대체하지 않는다.
std::uint32_t RawPathProcess::MovementType() const { return walker_ ? state_.walkerProcess : bulf_ ? state_.bulfProcess : dude_ ? state_.dudeProcess : balloon_ ? state_.balloonProcess : worm_ ? state_.wormProcess : flying_ ? state_.flyProcess : priest_ ? state_.priestProcess : state_.teleportProcess; }
// +0x14 원본 base 통지는 빈 몸체이며 현재 이미지의 번호만 같은 base 필드에 기록한다.
void RawPathProcess::OnAttached() { runtime_.SetAttachment(Form(),Parent()); }
// 같은 풀의 raw 좌표다.
RawPathPoint RawPathProcess::Position(Sid sid) const { const auto raw=pool_.Slot(sid);return {std::bit_cast<float>(Read(raw,14)),std::bit_cast<float>(Read(raw,18))}; }
// CD는 frame BYTE만 읽는다.
std::int32_t RawPathProcess::Frame(Sid sid) const { const auto raw=pool_.Slot(sid);return pool_.Edition()==OriginalEdition::Patch1078 ? std::bit_cast<std::int32_t>(Read(raw,36)) : raw[34]; }
// 프레임 바꾸기는 raw 폭대로만 쓰고 가상 Pop은 호출자가 순서를 보존한다.
void RawPathProcess::SetFrame(Sid sid,std::int32_t frame) {
    auto raw=pool_.AllocatedBytes(sid);const auto value=static_cast<std::uint32_t>(frame);
    if (pool_.Edition()==OriginalEdition::Cd1072) { raw[34]=static_cast<std::uint8_t>(value);return; }
    // 패치 frame은 네 바이트 전체다.
    for (std::size_t i=0;i<4;++i) raw[36+i]=static_cast<std::uint8_t>(value>>(8*i));
}
// 원본은 좌표 범위만 검사하지 않고 실제 표면 번호가0이면 Pop/검색/current 쓰기를 모두 건너뛴다.
void RawPathProcess::InitializePath(Sid parent,RawPathPoint destination,RawPathPoint start,std::uint32_t flags) {
    if (flying_ || balloon_) { runtime_.InitializeFlight(Position(parent),destination,balloon_ ? 44 : 0,balloon_ ? pool_.Slot(parent)[30] : 0);return; }
    if (!RawPathSurfaceAt(hash_,start).value) return;
    if (!hooks_.search) throw std::logic_error("실제 Path BFS 미복원 경계");
    if ((pool_.Slot(parent)[11]&4)!=0) hooks_.pop(parent,start,0);
    hooks_.search(runtime_,parent,start,destination,(bulf_ || walker_) ? 1U : flags);runtime_.ResetCurrent();
}
// 외부 타입 속도는 mutable 원본 속성을 매 호출에서 읽어 공급해야 한다.
void RawPathProcess::Prepare(float speedOverride,float speed,float turningSpeed) {
    if (speed==0 || turningSpeed==0) throw std::invalid_argument("경로 타입 속도0");
    // 패치0048a200만 nonzero override를 사용하며 CD0047e710은 항상 현재 타입 속도를 사용한다.
    const auto effective=pool_.Edition()==OriginalEdition::Patch1078 && speedOverride!=0 ? speedOverride : speed;
    runtime_.Prepare(state_.clock.Now(),state_.clock.Now(),effective,turningSpeed,runtime_.Direction(0));
}
// 클라이언트 범위는 현재 풀 판본의 실제 serverFirst다.
bool RawPathProcess::MayMutate() const { return state_.clock.Boss() || (Form().value>4 && Form().value<pool_.Layout().serverFirst); }
// 패치는 두 현재 SID의 범위 진단 후 항상참이며 CD의 기존 호스트 검사는 유지한다.
bool RawPathProcess::Robust() const {
    if (pool_.Edition()==OriginalEdition::Patch1078) {
        PathBaseRobustHooks effects;effects.form=[this] { return Read(runtime_.Bytes(),4); };effects.parent=[this] { return Read(runtime_.Bytes(),8); };effects.capacity=[this] { return static_cast<std::uint32_t>(pool_.Capacity()); };effects.assertion=hooks_.assertion;
        return RunPathBaseRobust(effects);
    }
    return Host() && Host()->IsRegistered(Pid(),this) && Form().value!=0 && (pool_.Slot(Form())[11]&3)==0 && Parent().value!=0 && (pool_.Slot(Parent())[11]&3)==0;
}
// callback 자체가 this를 지우면 돌아온 코드가 객체 필드를 읽지 않는다.
bool RawPathProcess::Halt() {
    if (pool_.Edition()==OriginalEdition::Patch1078) {
        const auto watch=alive_;PathHaltParentHooks effects; // 자기 삭제 뒤에도 진단/수명 조회의 복사본만 남긴다.
        effects.parent=[this] { return Parent(); };effects.halt=hooks_.halt;effects.alive=[watch] { return *watch; };effects.assertion=hooks_.assertion;
        effects.forcedStop=[this](Sid parent) { return (pool_.Slot(parent)[40]&0x20U)!=0; };effects.mayKill=[this] { return MayMutate(); };effects.kill=[this] { Host()->Kill(*this,0); };
        effects.boss=[this] { return state_.clock.Boss(); };effects.carrier=[this](Sid parent) { return (types_[pool_.Slot(parent)[10]].flags2&0x30000U)!=0; };effects.hasTargets=[this] { return runtime_.TargetB()!=0 || runtime_.TargetA()!=0; };
        effects.retarget=[this](Sid parent) { if (!hooks_.retarget) throw std::logic_error("실제 운반 재탐색 몸체 미복원 경계");hooks_.retarget(runtime_,parent); };
        effects.armWatch=[this] { runtime_.SetDeathWatchToken(1); };effects.clearWatch=[this] { runtime_.SetDeathWatchToken(0); }; // 원문 지역 watch의 활성 의미만 raw 필드에도 남긴다.
        return RunPathHaltParent(state_.checking,effects);
    }
    const auto watch=alive_;const auto parent=Parent();auto result=hooks_.halt(parent);
    if (!*watch) { if (result!=12) throw std::logic_error("경로 Halt 자기 삭제 반환값");return true; }
    if (result==10 && (pool_.Slot(parent)[pool_.Edition()==OriginalEdition::Patch1078 ? 40 : 35]&0x20)!=0) result=11;
    if (result==11) { if (MayMutate()) Host()->Kill(*this,0);return true; }
    const auto type=pool_.Slot(parent)[10];
    if (state_.clock.Boss() && (types_[type].flags2&0x30000)!=0 && (runtime_.TargetA()!=0 || runtime_.TargetB()!=0)) {
        if (!hooks_.retarget) throw std::logic_error("실제 운반 재탐색 몸체 미복원 경계");
        hooks_.retarget(runtime_,parent);if (!*watch) return true;
    }
    return result!=10;
}
// 길 밖 검사는 타입 허용→ceil/floor spot6→권한→실제 일반 finder 순서다.
bool RawPathProcess::GroundStop(RawPathPoint point) {
    const auto type=pool_.Slot(Parent())[10];const auto count=pool_.Edition()==OriginalEdition::Patch1078 ? 5U : 4U;
    if (std::find(state_.groundTypes.begin(),state_.groundTypes.begin()+count,type)==state_.groundTypes.begin()+count) return false;
    const int cx=Cell(point.x,true),cy=Cell(point.y,true),fx=Cell(point.x,false),fy=Cell(point.y,false);
    if ((spots_[cy*256+cx]&6)!=0 && (spots_[fy*256+fx]&6)!=0) return false;
    if (MayMutate()) {
        RawSquidFinder finder(pool_,hash_,types_);
        auto candidate=finder.Begin({cx-1,cy-1,cx+1,cy+1},1);
        // 원본 finder 순서 그대로 주변의 gDAIS(0x400000)만 확인한다.
        while (candidate.value!=0) { if ((types_[pool_.Slot(candidate)[10]].flags2&0x400000)!=0) return false;candidate=finder.Next(); }
        Host()->Kill(*this,0);return true;
    }
    return false;
}
// 추가 shape finder는 해당 정수 칸의 실제 일반 hash를 읽는다.
bool RawPathProcess::Blocked(RawPathPoint point) const { return PathArrivalBlocked(pool_,hash_,types_,spots_,state_.BlockingGenus(),point); }
// type54은 사망/HP 이동 불가가 아니라 원본 Regular0x5105 존재를 먼저 검사한다.
void RawPathProcess::RunFrame() {
    if (!Host()) throw std::logic_error("미부착 경로 RunFrame");
    if (walker_) {
        const auto parent=Parent();const auto watch=alive_; // 같은 실제 경로 수명만 관찰한다.
        RunWalkerFrame(pool_,parent,runtime_,state_.clock.Now(),frames_,state_.windWalkerType,state_.rainWalkerType,state_.windWalkerCounter,
            {[this,parent] { return (types_[pool_.Slot(parent)[10]].flags2&0x10000U) && Host()->FindEvent(parent,0x5105); },
             [this] { return Halt(); },
             [this,parent] { return runtime_.Step(state_.clock.Now(),Position(parent),state_.observation,[this,parent] { const auto point=Position(parent);hooks_.stepSound(parent,point.x,point.y,hooks_.soundId(parent)); },hooks_.observationStamp ? hooks_.observationStamp() : 0); },
             [this](RawPathPoint point) { return GroundStop(point); },[this] { Arrive(); },hooks_.unpop,hooks_.pop},watch);
        return;
    }
    if (bulf_) {
        const auto parent=Parent();const auto watch=alive_; // 같은 실제 부모/경로의 수명을 효과 뒤 확인한다.
        RunBulfFrame(pool_,parent,runtime_,frames_,shapes_,
            {[this,parent] { return (types_[pool_.Slot(parent)[10]].flags2&0x10000U) && Host()->FindEvent(parent,0x5105); },
             [this] { return Halt(); },
             [this,parent] { return runtime_.Step(state_.clock.Now(),Position(parent),state_.observation,[this,parent] { const auto point=Position(parent);hooks_.stepSound(parent,point.x,point.y,hooks_.soundId(parent)); },hooks_.observationStamp ? hooks_.observationStamp() : 0); },
             [this] { Arrive(); },hooks_.unpop,hooks_.pop,hooks_.bulfRandom,hooks_.bulfSound},watch);
        return;
    }
    if (balloon_) {
        const auto parent=Parent();const auto watch=alive_; //가상 효과가 자신을 지운 뒤에는 watch만 읽는다.
        RunBalloonFrame(pool_,parent,runtime_,state_.clock.Now(),state_.balloonType,
            {[this] { return Halt(); },[this,parent] { return runtime_.Step(state_.clock.Now(),Position(parent),state_.observation,[this,parent] { const auto point=Position(parent);hooks_.stepSound(parent,point.x,point.y,hooks_.soundId(parent)); }); },
             [this] { Arrive(); },hooks_.unpop,hooks_.pop,[this](float x,float y) { if (!hooks_.balloonFlame) throw std::logic_error("벌룬 화염 음향 미연결");hooks_.balloonFlame(x,y); }},watch);
        return;
    }
    const auto parent=Parent();const auto type=pool_.Slot(parent)[10];
    if ((priest_ || worm_ || dude_) && (types_[type].flags2&0x10000)!=0 && Host()->FindEvent(parent,0x5105)) return;
    if (runtime_.Finished() || Halt()) return;
    if (flying_) { if (runtime_.NextFrame()>state_.clock.Now()) return;runtime_.SetNextFrame(state_.clock.Now()+0.019999999552965164); } // 48af90의 예약 경계이며 Halt는 예약 전에도 실행한다.
    const auto watch=alive_;
    const auto sample=runtime_.Step(state_.clock.Now(),Position(parent),state_.observation,[this,parent] {
        const auto position=Position(parent);hooks_.stepSound(parent,position.x,position.y,hooks_.soundId(parent));
    },hooks_.observationStamp ? hooks_.observationStamp() : 0);
    if (!*watch) return;
    if (sample.finished) { Arrive();return; }
    if (!(priest_ || worm_ || dude_)) {
        const auto current=Position(parent);
        if (sample.position.x!=current.x || sample.position.y!=current.y) { hooks_.unpop(parent,0);hooks_.pop(parent,sample.position,0x40); }
        return;
    }
    if (GroundStop(sample.position) || !*watch || (pool_.Slot(parent)[11]&1)!=0) return;
    const auto current=Position(parent);const auto originalFrame=Frame(parent);auto nextFrame=originalFrame;
    if (originalFrame<0 || static_cast<std::size_t>(originalFrame)>=shapes_[type].frames.size()) throw std::out_of_range("경로 SHP 프레임");
    const auto& shape=shapes_[type].frames[originalFrame];
    const float footX=static_cast<float>(static_cast<double>(current.x)+shape.walkStepX),footY=static_cast<float>(static_cast<double>(current.y)+shape.walkStepY);
    const auto direction=runtime_.Direction(runtime_.Current());
    if (std::fmod(static_cast<double>(sample.angle),kStepAngle)==0) {
        const double dx=static_cast<double>(sample.position.x)-current.x,dy=static_cast<double>(sample.position.y)-current.y;
        const double hx=static_cast<double>(footX)-current.x,hy=static_cast<double>(footY)-current.y;
        if (hx*hx+hy*hy<dx*dx+dy*dy) {
            if (direction<0 || direction>15) throw std::out_of_range("경로 프레임 글자");
            const auto run=frames_[type].Run(static_cast<std::uint8_t>('A'+direction));
            if (run.count==0) throw std::out_of_range("경로 프레임 구간0");
            nextFrame=((originalFrame-run.first)+1)%run.count+run.first;
            if (nextFrame<0 || static_cast<std::size_t>(nextFrame)>=frames_[type].Codes().size()) throw std::out_of_range("경로 다음 프레임");
        }
    }
    if (nextFrame!=originalFrame) { hooks_.unpop(parent,0);SetFrame(parent,nextFrame);hooks_.pop(parent,sample.position,0x40); }
}
// 도착이 부모·Form·프로세스 자신을 지워도 after-call은 watch와 보존한 외부 효과만 사용한다.
void RawPathProcess::Arrive() {
    if (pool_.Edition()==OriginalEdition::Patch1078) {
        const auto watch=alive_; // 실제 객체 소멸 뒤에도 이 관찰과 복사한 장치는 유효하다.
        if (priest_ || worm_ || dude_) { RawPathAnimation animation(pool_,frames_,{hooks_.unpop,hooks_.repop});animation.Stop(Parent()); }if (!*watch) return;
        PathArrivalParentHooks effects;effects.alive=[watch] { return *watch; };effects.assertion=hooks_.assertion;
        effects.parent=[this] { const auto value=Read(runtime_.Bytes(),8);if (value>0xffffU) throw std::out_of_range("도착 현재 부모의 물리 SID 폭");return Sid{static_cast<std::uint16_t>(value)}; };
        effects.validAlive=[this](Sid parent) { return parent.value>0 && parent.value<pool_.Capacity() && !(pool_.Slot(parent)[11]&3U); };
        effects.step=[this,current=effects.parent] { const auto parent=current();return runtime_.Step(state_.clock.Now(),Position(parent),state_.observation,[this,parent] { const auto position=Position(parent);hooks_.stepSound(parent,position.x,position.y,hooks_.soundId(parent)); },hooks_.observationStamp ? hooks_.observationStamp() : 0).position; };
        effects.unpop=[call=hooks_.unpop](Sid parent) { call(parent,0); };effects.pop=[call=hooks_.pop](Sid parent,RawPathPoint point) { call(parent,point,0); };
        effects.robust=[this] { static_cast<void>(Robust()); };effects.blocked=[this](RawPathPoint point) { return Blocked(point); };effects.halt=[this] { return Halt(); };effects.finished=[this](bool finished) { runtime_.SetFinished(finished); };
        effects.deadOrFree=[this](Sid parent) { return (pool_.Slot(parent)[11]&3U)!=0; };effects.watchPresent=[this] { return runtime_.DeathWatchToken()!=0; };effects.armWatch=[this] { runtime_.SetDeathWatchToken(1); };effects.clearWatch=[this] { runtime_.SetDeathWatchToken(0); };
        effects.arrival=[this,call=hooks_.arrival](Sid parent) { const auto first=runtime_.TargetA(),second=runtime_.TargetB();return call(parent,first,second); };effects.kill=[this] { Host()->Kill(*this,0); };
        effects.clear=[clear=hooks_.clearBlocked,pool=&pool_](Sid parent) { const auto raw=pool->Slot(parent);clear(parent,{std::bit_cast<float>(Read(raw,14)),std::bit_cast<float>(Read(raw,18))},raw[10],raw[34]); }; // 같은 Pool/장치 복사본만 삭제 뒤 사용한다.
        RunPathArrivalParent(state_.checking,effects);return;
    }
    const auto watch=alive_;const auto parent=Parent();
    if (priest_ || worm_ || dude_) { RawPathAnimation animation(pool_,frames_,{hooks_.unpop,hooks_.repop});animation.Stop(parent); }
    const auto sample=runtime_.Step(state_.clock.Now(),Position(parent),state_.observation,[this,parent] {
        const auto position=Position(parent);hooks_.stepSound(parent,position.x,position.y,hooks_.soundId(parent));
    },hooks_.observationStamp ? hooks_.observationStamp() : 0);
    hooks_.unpop(parent,0);hooks_.pop(parent,sample.position,0);if (!*watch || !Robust()) return;
    const bool blocked=Blocked(sample.position);const auto clear=hooks_.clearBlocked;const auto pool=&pool_;
    const auto clearCurrent=[clear,pool,parent] {
        const auto raw=pool->Slot(parent);clear(parent,{std::bit_cast<float>(Read(raw,14)),std::bit_cast<float>(Read(raw,18))},raw[10],raw[pool->Edition()==OriginalEdition::Patch1078 ? 34 : 25]);
    };
    if (Halt()) { if (blocked) clearCurrent();return; }
    runtime_.SetFinished(true);const auto result=hooks_.arrival(parent,runtime_.TargetA(),runtime_.TargetB());
    if (result!=1000 && result!=1001 && result!=1002) throw std::logic_error("경로 도착 반환값");
    if (!*watch) { if (result!=1001) throw std::logic_error("경로 도착 자기 삭제 반환값");if (blocked) clearCurrent();return; }
    if (result==1002) runtime_.SetFinished(false);else Host()->Kill(*this,0);
    if (blocked) clearCurrent();
}
// 원본 공간 접두 이후 예약·결정·의식·대상 삭제는 동일 상태를 받는 필수 실제 하위 경계다.
void RawPathProcess::OnFormDestroy(std::uint32_t flags) {
    const auto parent=Parent();
    if (MayMutate() && (pool_.Slot(parent)[11]&2)==0) { hooks_.unpop(parent,0);hooks_.repop(parent,0); }
    hooks_.cleanup(runtime_,parent,flags);
}
// 외부 어댑터가 같은 저장소를 직접 사용한다.
RawPathRuntime& RawPathProcess::Runtime() { return runtime_; }
// 외부 조회는 저장소를 바꾸지 않는다.
const RawPathRuntime& RawPathProcess::Runtime() const { return runtime_; }
}
