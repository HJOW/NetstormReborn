// 원본 Path의 전체 생성자 이미지·시간표·한 단계씩 움직이는 보간을 독립 native 결과와 비교한다.
#include "OriginalInputs.h"
#include "FormTypeInputs.h" // 공통 ProcessForm 생성이 읽는 원문 내장 생성자 주소를 입력에 명시한다.
#include "RawSceneSupport.h"
#include "o/RawPathProcess.h"
#include "o/SquidFactory.h"
#include "o/SquidPop.h"
#include "o/SquidPostPop.h"
#include "o/RawProcessRemoval.h"
#include "o/SquidForms.h" // 혼합 목록 raw 노드에 실제 ContentForm 생성자 가상 표를 쓴다.
#include "DudeSpawnSupport.h"

using namespace netstorm::o;
using namespace netstorm::test::rawscene;
// 이 파일 안에서만 쓰는 도우미다: PathScene.
namespace {
// fixture의 소수 좌표는 float 입력으로 먼저 좁힌다.
const std::array<RawPathPoint,4> kPoints{{{10,20},{13.1F,24.7F},{15.2F,19.8F},{23.9F,27.6F}}};
// 원본 시간표 비교 입력의 방향/초기 시각이다.
const std::array<std::int32_t,4> kDirections{7,0,4,6};
const std::array<double,4> kTimes{0,1,2,3};
// 독립 생성자 byte 관찰과 같은 FNV32를 계산한다.
std::uint32_t Fnv(std::span<const std::uint8_t> bytes) {
    std::uint32_t value=2166136261U;
    // 미초기화 영역까지 원본 byte 전체와 비교한다.
    for (const auto byte:bytes) value=(value^byte)*16777619U;
    return value;
}
// DWORD/QWORD 입력을 IEEE float/double로 해석한다.
float Float(const std::string& value) { return std::bit_cast<float>(Number(value)); }
// double의 64비트 패턴을 잘라내지 않는다.
double Double(const std::string& value) { return std::bit_cast<double>(static_cast<std::uint64_t>(std::stoull(value))); }
// 두 native 판본 이름을 원본 판본 enum으로 바꾼다.
OriginalEdition Edition(const std::string& value) { return value=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072; }
// 실제 타입 번호와 글자 구간/부모 입력이다. 네이티브의 합성 부모와 같은 값을 준비한다.
std::vector<RiftTypeRecord> ProcessTypes(OriginalEdition edition) {
    std::vector<RiftTypeRecord> result=::netstorm::test::MakeFormTypeInputs(edition==OriginalEdition::Patch1078 ? 188 : 171);
    result[134].footX=result[134].footY=result[158].footX=result[158].footY=1;return result;
}
// 부모의 외부 가상 이벤트는 native 입력 스크립트다. 실제 공간/Kernel/Form 수명은 복원된 모듈들을 사용한다.
struct PathScene {
    // edition: 판본별 필드 배치와 동작을 선택하는 원본 버전. 입력 구성 또는 실행 결과 대조에 사용한다.
    OriginalEdition edition;
    // pool: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀. 입력 구성 또는 실행 결과 대조에 사용한다.
    SidPool pool;
    // hash: 좌표별 객체 후보를 찾는 공간 해시. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidHash hash;
    // types: 타입 번호로 속성·플래그를 조회하는 타입 표. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<RiftTypeRecord> types;
    // frames: 타입별 프레임 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<RiftTypeFrames> frames;
    // shapes: 프레임의 크기·그림 데이터를 조회하는 셰이프 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<SquidDisplayShape> shapes;
    // spots: 칸별 점유·통행 비트를 읽는 spot 지도. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::uint8_t> spots=std::vector<std::uint8_t>(65536,6);
    // book: 등록 목록과 개수의 장부. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidPostPopState book;
    // postPop: 객체 Pop 이후 목록·공간 후처리를 수행하는 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidPostPop postPop;
    // unpop: 객체의 공간 등록을 해제하는 Unpop 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidUnpop unpop;
    // pop: 객체를 공간 지도에 등록하는 Pop 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidPop pop;
    // destroy: 객체 삭제의 전처리·공간 해제·후처리를 실행하는 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    RawSquidDestroy destroy;
    // kernel: 프로세스 등록과 프레임 실행을 담당하는 커널. 입력 구성 또는 실행 결과 대조에 사용한다.
    Kernel kernel;
    // clock: 프레임 판정에 현재 게임 시각을 공급하는 시계. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidProcessState clock;
    // host: Form이나 프로세스의 등록·통지·수명을 연결하는 호스트. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidProcessHost host;
    // state: 검사 입력과 실행 뒤 결과를 보관할 상태.
    RawPathProcessState state;
    // factory: 타입에 맞는 객체를 생성하는 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidFactory factory;
    // parent: 부착·통지 대상인 부모 객체 또는 부모 SID. 입력 구성 또는 실행 결과 대조에 사용한다.
    Sid parent;
    // process: same pool/hash/spot/Kernel 위에서 원본 이동 프로세스를 실행한다. 별도 좌표/공간 복사본을 만들지 않는다 (RawPathProcess).
    RawPathProcess* process{};
    std::function<void(Sid)> afterArrival; // 도착 가상이 같은 실제 Host 제거를 선택하는 검사 입력이다.
    std::function<void(Sid)> afterHalt; // 새 검사에서 같은 부모 가상이 실제 Host 삭제를 선택하는 외부 입력이다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> haltDiagnostic; // 경로 소멸 뒤에도 살아 있는 검사 장치다.
    // pid: 커널의 프로세스 등록 번호. 입력 구성 또는 실행 결과 대조에 사용한다.
    ProcessId pid{};
    // returnCode: 반환 코드. 입력 구성 또는 실행 결과 대조에 사용한다.
    // haltCode: 중단 코드. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::uint32_t returnCode{1002},haltCode{10};
    // willDelete: 예정 삭제 여부. 입력 구성 또는 실행 결과 대조에 사용한다.
    // deleted: 삭제된 여부. 입력 구성 또는 실행 결과 대조에 사용한다.
    bool willDelete{},deleted{};
    // finalImage: 최종 이미지. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::uint8_t> finalImage;
    // events: 발생한 이벤트 또는 이벤트 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::string> events;
    // externalDeletion: 외부 삭제. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<SquidDestroyEvent> externalDeletion;
    // native 입력의 parent5/Form7은 client 번호다. 합성 local flags0x10 부착이며 actual 서버 Path flags0와 구별한다.
    PathScene(OriginalEdition chosen,bool priest,bool flying=false):edition(chosen),pool(chosen,32768,false),types(ProcessTypes(chosen)),
        frames(types.size(),RiftTypeFrames({})),shapes(types.size()),postPop(pool,types,book),unpop(pool,hash,spots),pop(pool,hash,spots,nullptr,&postPop),destroy(pool,unpop,types),kernel(32),
        // 판본별 타입·풀·Pop·Host·Factory를 연결해 경로 실행 장면을 만든다.
        host(pool,types,kernel,destroy,clock,{},SquidDestroyHooks{[this](const SquidDestroyEvent& event) { externalDeletion.push_back(event); },[] { return Sid{}; },{}}),state{clock},factory(pool,types) {
        book.suppressed=true;
        std::vector<FrameCode> codes;
        // 실제 letterRun 입력은 방향마다 두 프레임이다.
        for (int direction=0;direction<8;++direction) {
            codes.push_back({static_cast<std::uint8_t>('A'+direction),'P',1,0});codes.push_back({static_cast<std::uint8_t>('A'+direction),'P',2,0});
        }
        const std::uint32_t type=priest ? 158 : 134;frames[type]=RiftTypeFrames(std::move(codes));shapes[type].loaded=true;shapes[type].frameCount=16;shapes[type].frames.resize(16);
        // 원본 보행용+10/+14와 수집용+8/+c를 다른 값으로 제공해 필드 혼동을 검출한다.
        for (auto& shape:shapes[type].frames) { shape.cellWidth=shape.cellHeight=1;shape.walkStepX=0.3F;shape.walkStepY=0.2F;shape.cellHotspotX=2;shape.cellHotspotY=3; }
        parent=factory.Create(type,2);CHECK(pop.Pop(parent,types[type],1,1,10,20,0)==RawPopResult::Registered);
        // 원본 입력의 Form7을 맞춘다. 중간 번호6은 할당된 void 입력이며 경로/부모에 부착하지 않는다.
        CHECK(parent==Sid{5});CHECK(pool.Allocate(2)==Sid{6});
        auto next=std::make_unique<RawPathProcess>(pool,hash,types,frames,shapes,spots,state,Hooks(),priest,flying);
        const std::array<RawPathPoint,3> points{{{10,20},{15,20},{17,22}}};const std::array<std::int32_t,3> directions{0,0,2};const std::array<double,3> times{0,1,3};next->Runtime().SetPath(points,directions,times);
        process=RawPathProcess::Attach(host,std::move(next),parent,0x10);CHECK(process!=nullptr);CHECK(process->Form()==Sid{7});pid=kernel.Find(*process);events.clear();
    }
    // 살아 있는 Kernel 포인터만 제거하며 부모/효과의 수명보다 앞서 정리한다.
    ~PathScene() { kernel.Clear(); }
    // 요청 순서를 fixture와 같은 문자열로 만든다.
    void Event(std::string value) { events.push_back(std::move(value)); }
    // 원본 POP/UNPOP은 actual 등록을 바꾸고 부모 virtual/소리 경계는 입력 script로 응답한다.
    RawPathProcessHooks Hooks() {
        RawPathProcessHooks hooks;
        hooks.unpop=[this](Sid sid,std::uint32_t flags) { if (!willDelete) Event("unpop,"+std::to_string(flags));unpop.Unpop(sid,types[pool.Slot(sid)[10]],flags); };
        hooks.pop=[this](Sid sid,RawPathPoint point,std::uint32_t flags) {
            if (!willDelete) Event("pop,"+std::to_string(std::bit_cast<std::uint32_t>(point.x))+','+std::to_string(std::bit_cast<std::uint32_t>(point.y))+','+std::to_string(flags));
            CHECK(pop.Pop(sid,types[pool.Slot(sid)[10]],1,1,point.x,point.y,flags)==RawPopResult::Registered);
        };
        hooks.repop=[this](Sid sid,std::uint32_t flags) {
            if (!willDelete) Event("repop,"+std::to_string(flags));const auto raw=pool.Slot(sid);
            CHECK(pop.Pop(sid,types[raw[10]],1,1,std::bit_cast<float>(Get(raw,14)),std::bit_cast<float>(Get(raw,18)),flags)==RawPopResult::Registered);
        };
        hooks.halt=[this](Sid parent) { Event("halt,"+std::to_string(haltCode));if (haltCode==11) willDelete=true;if (afterHalt) afterHalt(parent);return haltCode; };
        hooks.assertion=[this](auto expression,auto file,auto line) { if (!haltDiagnostic) throw std::logic_error("경로 검사 진단 장치 미연결");haltDiagnostic(expression,file,line); };
        hooks.arrival=[this](Sid parentSid,std::uint32_t first,std::uint32_t second) {
            Event("arrival,"+std::to_string(first)+','+std::to_string(second)+','+std::to_string(returnCode));
            if (returnCode!=1002) willDelete=true;
            if (returnCode==1001) host.Kill(*process,0);if (afterArrival) afterArrival(parentSid);return returnCode;
        };
        hooks.soundId=[](Sid) { return 321U; };
        hooks.stepSound=[this](Sid,float x,float y,std::uint32_t sound) { Event("sound,"+std::to_string(std::bit_cast<std::uint32_t>(x))+','+std::to_string(std::bit_cast<std::uint32_t>(y))+','+std::to_string(sound)); };
        hooks.observationStamp=[] { return std::uint64_t{0x12345678}; };
        hooks.clearBlocked=[this](Sid,RawPathPoint,std::uint32_t,std::uint32_t) { Event("clearBlocked"); };
        hooks.cleanup=[this](RawPathRuntime& runtime,Sid,std::uint32_t flags) {
            deleted=true;finalImage.assign(runtime.Bytes().begin(),runtime.Bytes().end());
            if (returnCode!=1001 || haltCode==11) Event("kill,"+std::to_string(flags));
        };
        return hooks;
    }
    // 원본 current/angle를 입력에서 공급하는 public API를 사용한다.
    void AdvanceInput(std::int32_t current,float angle) {
        process->Runtime().RestoreStep(current,angle);
    }
    // 살아 있는 객체 또는 삭제 직전의 raw 이미지를 같은 필드 폭으로 비교한다.
    std::string Fields() const {
        const auto layout=RawPathRuntime::Layout(edition);const auto bytes=deleted ? std::span<const std::uint8_t>(finalImage) : process->Runtime().Bytes();const auto raw=pool.Slot(parent);
        return std::to_string(Get(raw,14))+','+std::to_string(Get(raw,18))+','+std::to_string(Get(raw,edition==OriginalEdition::Patch1078 ? 36 : 34,edition==OriginalEdition::Patch1078 ? 4 : 1))+','+
            std::to_string(Get(bytes,layout.current))+','+std::to_string(Get(bytes,layout.angle))+','+std::to_string(Get(bytes,layout.finished))+','+std::to_string(deleted ? 1 : 0);
    }
    // 외부 가상 요청과 실제 공간 요청을 한 순서로 비교한다.
    std::string Events() const {
        std::string result;
        // 요청은 원본 발생 순서다.
        for (const auto& event:events) { if (!result.empty()) result+=';';result+=event; }
        return result.empty() ? "-" : result;
    }
};
}
// 생성자에서 쓰지 않은 꼭짓점/방향/빈 필드도 같은 byte로 남아야 한다.
TEST_CASE(rawPathRuntime_native_constructor) {
    const auto fixture=LoadFixture(NETSTORM_PATHRUNTIME_FIXTURE);std::size_t count=0;
    // 두 derived 생성자와 두 heap 입력을 모두 확인한다.
    for (const auto& row:fixture.rows) if (row[0]=="ctor") {
        const RawPathRuntime path(Edition(row[1]),Number(row[2])!=0,static_cast<std::uint8_t>(Number(row[3])));
        CHECK(Fnv(path.Bytes())==Number(row[4]));++count;
    }
    CHECK(count==8);
}
// 실제 보호 사제/골렘의 모든 논리 프레임을 원본48bb40의 독립 반환/요청과 비교한다.
TEST_CASE(rawPathRuntime_ActualWalkShapes1170) {
    const auto& assets=netstorm::test::dudespawn::Assets(OriginalEdition::Patch1078);
    const auto fixture=LoadFixture((std::filesystem::path(NETSTORM_PATHRUNTIME_FIXTURE).parent_path()/"walk-shape-x86.tsv").string().c_str());
    std::size_t count=0; // 독립 원문과 비교한 실제 입력 수다.
    // 각 행은 별도 원본 초기 상태이며 이전 프레임 결과를 입력으로 대체하지 않는다.
    for (const auto& row:fixture.rows) {
        PathScene scene(OriginalEdition::Patch1078,true);
        const auto kind=static_cast<std::uint32_t>(Number(row[0]));
        scene.pool.AllocatedBytes(scene.parent)[10]=static_cast<std::uint8_t>(kind);
        scene.types[kind]=scene.types[158];scene.frames[kind]=assets.frames[kind];scene.shapes[kind]=assets.shapes[kind];
        Put(scene.pool.AllocatedBytes(scene.parent),36,Number(row[1]));scene.clock.now=Double(row[2]);
        scene.AdvanceInput(1,0); // 원본과 같은 구간 안의 보행 입력이며 최초 꼭짓점 선택만 검사하지 않는다.
        scene.process->RunFrame();CHECK(scene.Fields()==row[3]);CHECK(scene.Events()==row[4]);++count;
    }
    CHECK(count==1170);
}
// 각 꼭짓점의 double 시각을 오차 허용 없이 비교한다.
TEST_CASE(rawPathRuntime_native_prepare) {
    const auto fixture=LoadFixture(NETSTORM_PATHRUNTIME_FIXTURE);std::size_t count=0;
    // 속도·회전 속도·2초 경계의 독립 입력이다.
    for (const auto& row:fixture.rows) if (row[0]=="prepare") {
        RawPathRuntime path(Edition(row[1]));path.SetPath(kPoints,kDirections);
        path.Prepare(Double(row[2]),Double(row[3]),Float(row[4]),Float(row[5]),7);const auto expected=Split(row[6],',');
        // 예상 시각을 코드에서 다시 계산하지 않고 원본 QWORD와 대조한다.
        for (std::int32_t i=0;i<4;++i) CHECK(std::bit_cast<std::uint64_t>(path.Time(i))==std::stoull(expected[i]));
        ++count;
    }
    CHECK(count==48);
}
// Step 호출 연쇄에서 같은 현재 단계와 각도 필드가 계속 이어져야 한다.
TEST_CASE(rawPathRuntime_native_step) {
    const auto fixture=LoadFixture(NETSTORM_PATHRUNTIME_FIXTURE);std::size_t count=0;
    std::unique_ptr<RawPathRuntime> path;RawPathObservation observation;std::string lastEdition;int lastProfile=-1;
    // 각 profile은 처음만 초기화하고 원본처럼 한 꼭짓점씩 다음 호출에 이어진다.
    for (const auto& row:fixture.rows) if (row[0]=="step") {
        const int profile=std::stoi(row[2]);
        if (lastEdition!=row[1] || lastProfile!=profile) {
            path=std::make_unique<RawPathRuntime>(Edition(row[1]));const std::array<std::int32_t,4> directions{profile,(profile+1)%8,(profile+5)%8,profile};
            path->SetPath(kPoints,directions,kTimes);observation={};lastEdition=row[1];lastProfile=profile;
        }
        CHECK(path->Current()==static_cast<std::int32_t>(Number(row[4])));CHECK(std::bit_cast<std::uint32_t>(path->Angle())==Number(row[5]));
        std::size_t sounds=0;const auto sample=path->Step(Double(row[3]),{10,20},observation,[&sounds] { ++sounds; },0x12345678);
        const auto expected=Split(row[6],',');
        CHECK(std::bit_cast<std::uint32_t>(sample.position.x)==Number(expected[0]));CHECK(std::bit_cast<std::uint32_t>(sample.position.y)==Number(expected[1]));
        CHECK(std::bit_cast<std::uint32_t>(sample.angle)==Number(expected[2]));CHECK(path->Current()==static_cast<std::int32_t>(Number(expected[3])));
        CHECK(std::bit_cast<std::uint32_t>(path->Angle())==Number(expected[4]));CHECK(sample.finished==(Number(expected[5])!=0));CHECK(sounds==Number(expected[6]));++count;
    }
    CHECK(count==160);
}
// 원본의 실패 상태를 직선 경로나 빈 효과로 성공시켜서는 안 된다.
TEST_CASE(rawPathRuntime_reject_invalid) {
    RawPathRuntime path(OriginalEdition::Patch1078);RawPathObservation observation;
    CHECK(Throws([&] { path.Prepare(0,0,1,1,0); }));CHECK(Throws([&] { path.Step(0,{1,1},observation,{}); }));
    const std::array<RawPathPoint,1> point{{{1,1}}};const std::array<std::int32_t,1> direction{0};path.SetPath(point,direction);
    CHECK(Throws([&] { path.Prepare(0,0,0,1,0); }));CHECK(Throws([&] { path.Prepare(0,0,1,0,0); }));
    CHECK(RawPathRuntime::DirectionDelta(0,4)==180);CHECK(RawPathRuntime::DirectionDelta(7,0)==45);CHECK(RawPathRuntime::DirectionDelta(0,7)==-45);
}
// 실제 Kernel에서 type23/type54 RunFrame을 돌리고 raw 공간·프레임·필드·가상 요청 순서를 대조한다.
TEST_CASE(rawPathProcess_native_frame) {
    const auto fixture=LoadFixture(NETSTORM_PATHRUNTIME_FIXTURE);std::size_t count=0;
    // 각 입력마다 동일한 실제 공간/Form/Kernel을 새로 준비한다.
    for (const auto& row:fixture.rows) if (row[0]=="frame") {
        PathScene scene(Edition(row[1]),Number(row[2])!=0);scene.AdvanceInput(static_cast<std::int32_t>(Number(row[3])),Float(row[5]));scene.clock.now=Double(row[4]);
        scene.kernel.RunFrame();CHECK(scene.Fields()==row[6]);CHECK(scene.Events()==row[7]);++count;
    }
    CHECK(count==120);
}
// 1001 자기 삭제 뒤 this를 읽지 않고 1002는 실제 Kernel/Form에 그대로 남는다.
TEST_CASE(rawPathProcess_native_arrival) {
    const auto fixture=LoadFixture(NETSTORM_PATHRUNTIME_FIXTURE);std::size_t count=0;
    // 두 판본/두 process/세 반환값/두 Halt를 전부 대조한다.
    for (const auto& row:fixture.rows) if (row[0]=="arrival") {
        PathScene scene(Edition(row[1]),Number(row[2])!=0);scene.returnCode=Number(row[3]);scene.haltCode=Number(row[4]);scene.AdvanceInput(3,0);scene.clock.now=3;
        scene.process->Arrive();CHECK(scene.Fields()==row[5]);CHECK(scene.Events()==row[6]);CHECK((scene.kernel.Size()!=0)==(scene.returnCode==1002 && scene.haltCode==10));++count;
    }
    CHECK(count==24);
}
// 실제 경로 탐색을 연결하지 않으면 Init은 명시적으로 멈춘다. 타입/풀 혼용도 부착 전에 거부한다.
TEST_CASE(rawPathProcess_missing_search_and_pool) {
    PathScene scene(OriginalEdition::Patch1078,true);
    // Init은 실제 표면 번호가 있을 때만 검색 경계를 요구한다. 이 검사는 해당 WORD 입력을 명시 공급한다.
    const auto surface=scene.factory.Create(83,2);scene.hash.Cell(0,10,20)=surface.value;
    CHECK(Throws([&] { scene.process->InitializePath(scene.parent,{15,20},{10,20}); }));
    CHECK(scene.kernel.Size()==1);CHECK(scene.process->Runtime().Current()==0);
    scene.types[158].flags2|=0x10000;auto* freeze=scene.host.AddRegular(scene.parent,0x5105,100);
    CHECK(freeze!=nullptr);scene.clock.now=0.5;scene.kernel.RunFrame();CHECK(scene.process->Runtime().Current()==0);CHECK(scene.Events()=="-");
}
// 실제39 생성자의 전체 이미지와 현재 count를 보존하는 직선 Init을 독립 PE 결과로 비교한다.
TEST_CASE(rawFlyPath_native_constructor_and_init) {
    const auto fixture=LoadFixture(NETSTORM_FLYPATH_FIXTURE);std::size_t count=0;
    // 생성자3종과 기존 count3종·축/동률 방향8종을 전부 대조한다.
    for (const auto& row:fixture.rows) {
        if (row[0]=="ctor") { RawPathRuntime path(OriginalEdition::Patch1078,false,static_cast<std::uint8_t>(Number(row[1])),true);CHECK(Fnv(path.Bytes())==Number(row[2]));++count; }
        if (row[0]=="init") {
            RawPathRuntime path(OriginalEdition::Patch1078,false,0,true);const auto existing=Number(row[1]);
            const std::vector<RawPathPoint> points(existing);const std::vector<std::int32_t> directions(existing);path.SetPath(points,directions);path.RestoreStep(static_cast<std::int32_t>(existing),0);
            path.InitializeFlight({10,20},{Float(row[2]),Float(row[3])});CHECK(Fnv(path.Bytes())==Number(row[4]));++count;
        }
    }
    CHECK(count==27);
}
// 20ms 예약은 Halt 뒤에 검사하며 같은 실제 Step/도착 몸체를 호출해야 한다.
TEST_CASE(rawFlyPath_native_frame_and_gate) {
    const auto fixture=LoadFixture(NETSTORM_FLYPATH_FIXTURE);std::size_t count=0;
    // 현재 단계/시각/예약 시각의63가지 입력을 같은 Kernel/Form 위에서 대조한다.
    for (const auto& row:fixture.rows) if (row[0]=="frame") {
        PathScene scene(OriginalEdition::Patch1078,false,true);scene.AdvanceInput(Number(row[1]),0);scene.clock.now=Double(row[2]);scene.process->Runtime().SetNextFrame(Double(row[3]));
        scene.process->RunFrame();CHECK(scene.Fields()==row[4]);CHECK(scene.Events()==row[5]);const auto time=std::bit_cast<std::uint64_t>(scene.process->Runtime().NextFrame());
        CHECK(static_cast<std::uint32_t>(time)==Number(row[6]));CHECK(static_cast<std::uint32_t>(time>>32)==Number(row[7]));++count;
    }
    CHECK(count==63);
}
// 삭제 중 새 머리를 만들어도 원래 저장한 next로 진행하고 flags40을 전달한다.
TEST_CASE(rawProcessRemoval_saved_next_and_original_flags) {
    PathScene scene(OriginalEdition::Patch1078,false);const auto oldPath=scene.pid;auto* oldRegular=scene.host.AddRegular(scene.parent,0,1);const auto oldRegularId=scene.kernel.Find(*oldRegular);
    std::vector<std::uint32_t> flags;ProcessId added{};
    // 실제 Host가 호출한 제거 flags를 관찰하고 삭제 도중 신규 Regular를 추가하는 명시 외부 효과다.
    struct Probe final:SquidProcess {
        std::function<void(std::uint32_t)> effect; // 현재 검사에서만 사용하는 소멸 효과다.
        explicit Probe(std::function<void(std::uint32_t)> f):effect(std::move(f)) {} // 실제 부착/삭제는 같은 Host가 담당한다.
        void OnFormDestroy(std::uint32_t value) override { effect(value); } // 전달 flags와 신규 부착 효과를 관찰한다.
    };
    auto* probe=scene.host.Attach(std::make_unique<Probe>([&](std::uint32_t value) { flags.push_back(value);added=scene.kernel.Find(*scene.host.AddRegular(scene.parent,1,0.05f)); }),39,scene.parent,0x10);const auto probeId=scene.kernel.Find(*probe);
    RemoveAttachedProcesses(scene.host,scene.parent,61);CHECK(scene.kernel.Get(probeId)!=nullptr);
    RemoveAttachedProcesses(scene.host,scene.parent,0);CHECK(flags==std::vector<std::uint32_t>{0x40});CHECK(scene.kernel.Get(probeId)==nullptr);CHECK(scene.kernel.Get(oldRegularId)==nullptr);CHECK(scene.kernel.Get(oldPath)==nullptr);CHECK(scene.kernel.Get(added)!=nullptr);
}

// 실제4b27a0의 가상 ProcessFinder 조건과 선택 순서를 혼합 Form 목록64개 입력에 대조한다.
TEST_CASE(rawProcessRemoval_native_mixed_form_filter) {
    const auto fixture=LoadFixture(NETSTORM_PROCESS_REMOVAL_FILTER_FIXTURE);
    std::size_t count=0; // 독립 원문과 대조한 목록/요청 조합 수다.
    // 각 목록은 실제 Host/Kernel을 새로 준비하며 원문 가상 삭제 관측을 순번으로 정규화한다.
    for (const auto& row:fixture.rows) {
        std::vector<std::string> trace; // Scene 정리 때도 유효하도록 먼저 생성한 삭제 관측 목록이다.
        PathScene scene(OriginalEdition::Patch1078,false);
        scene.host.Kill(*scene.process,0x40); // 기존 Path를 제거하고 fixture 목록만 연결한다.
        // 선택된 Form의 실제 Host 삭제가 전달하는 flags를 관측한다.
        struct Probe final:SquidProcess {
            std::function<void(std::uint32_t)> effect; // 현재 입력 순번과 삭제 flags를 기록하는 효과다.
            // 실제 생성/부착/삭제는 같은 Host가 담당하고 관측 함수만 보관한다.
            explicit Probe(std::function<void(std::uint32_t)> value):effect(std::move(value)) {}
            // 원본 가상 Form 삭제 경계와 같은 시점의 flags를 읽는다.
            void OnFormDestroy(std::uint32_t value) override { effect(value); }
        };
        const auto types=row[0]=="-" ? std::vector<std::string>{} : Split(row[0],',');
        std::vector<Sid> nodes; // 실제 할당 번호를 입력의 순서대로 보관한다.
        // 프로세스 타입은 실제 Kernel에 부착하고 그 밖의 타입은 명시적인 raw Form 입력이다.
        for (std::size_t index=0;index<types.size();++index) {
            const auto type=Number(types[index]);
            if (type>=10 && type<63) {
                auto* process=scene.host.Attach(std::make_unique<Probe>([&,index](std::uint32_t flags) {
                    trace.push_back(std::to_string(index)+':'+std::to_string(flags));
                }),type,scene.parent,0x10);
                CHECK(process!=nullptr);nodes.push_back(process->Form());
            } else {
                // 원문 공통 contained getter/setter는 현재 가상 표로 링크 배치를 고르므로 70 미만은 실제 ContentForm 생성자 VT, 70 이상은 10.78 지원 자산 VT(0x00501dd0)를 넣는다.
                // 2026-11-09: 가상 표 0 raw 노드가 FormLinkLayoutAtTable에서 거부되어 실패하던 시험 입력을 고쳤다(webpj WB04-D5c 보고). 필터·삭제 순서·flags 비교는 같다.
                const auto form=scene.pool.Allocate(2);const auto raw=scene.pool.AllocatedBytes(form);Put(raw,0,type<70 ? SquidForms(scene.pool).Vtable(6) : 0x00501dd0U);raw[10]=static_cast<std::uint8_t>(type);nodes.push_back(form);
            }
        }
        Put(scene.pool.AllocatedBytes(scene.parent),6,nodes.empty() ? 0 : nodes.front().value,2);
        // 부착 순서와 무관하게 원문과 같은 목록 순서/판본별 Form·asset 링크를 제공한다.
        for (std::size_t index=0;index<nodes.size();++index) {
            const auto raw=scene.pool.AllocatedBytes(nodes[index]);
            Put(raw,4,index+1<nodes.size() ? nodes[index+1].value : 0,2);raw[11]|=8;
            Put(raw,raw[10]<70 ? 14 : 16,index ? nodes[index-1].value : 0,2);
            Put(raw,raw[10]<70 ? 16 : 14,scene.parent.value,2);
        }
        RemoveAttachedProcesses(scene.host,scene.parent,Number(row[1]));
        std::string observed; // 원문 fixture의 index:flags 형식으로 이어 붙인 실제 삭제 관측이다.
        // 원문 반환 순서를 정렬하거나 타입별로 묶지 않고 그대로 비교한다.
        for (const auto& event:trace) { if (!observed.empty()) observed+=';';observed+=event; }
        CHECK((observed.empty() ? "-" : observed)==row[2]);++count;
    }
    CHECK(count==64);
}

// 유효한 프로세스 타입의 PID가 없는 손상 입력은 필터 복원 뒤에도 명시적으로 거부한다.
TEST_CASE(rawProcessRemoval_missing_process_guard) {
    PathScene scene(OriginalEdition::Patch1078,false);scene.host.Kill(*scene.process,0x40);
    const auto form=scene.pool.Allocate(2);const auto raw=scene.pool.AllocatedBytes(form);
    raw[10]=39;raw[11]|=8;Put(raw,4,0,2);Put(raw,14,0,2);Put(raw,16,scene.parent.value,2);Put(raw,18,0);
    Put(scene.pool.AllocatedBytes(scene.parent),6,form.value,2);
    bool rejected=false; // 기존 실제 프로세스 부재 오류가 유지되는지를 기록한다.
    try { RemoveAttachedProcesses(scene.host,scene.parent,0); }
    catch (const std::logic_error& error) { rejected=std::string(error.what())=="실제 제거할 프로세스 부재"; }
    CHECK(rejected);
}

#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
// 같은 Client checking과 실제 Kernel/Host의 자기 삭제 뒤 진단 복귀를 확인한다. 부모는 일반134다.
TEST_CASE(PathHaltChecking_ActualClientHostDeletionAndCurrentDiagnostic) {
    netstorm::client::ClientOptions options;options.gameDirectory=::netstorm::test::PatchRoot();options.noAudio=true;netstorm::client::Client client(std::move(options));
    for (const auto initial:{0U,0x80000000U,0xffffffffU}) { // 현재 진단0/상위비트/전체비트를 각각 같은 실제 Host에 연결한다.
        PathScene scene(OriginalEdition::Patch1078,false);auto& checking=client.GameplayGlobals()->AiDebug().Checking();checking=std::bit_cast<std::int32_t>(initial);scene.state.checking.Bind(checking);scene.haltCode=0;std::uint32_t diagnostics{};
        scene.haltDiagnostic=[&](auto expression,auto file,auto line) { CHECK(expression=="result == haltALREADY_DEAD" && file=="\\Ns\\O\\Pathprocess.cpp" && line==0x2d5);CHECK(!scene.kernel.Get(scene.pid) && scene.deleted);++diagnostics;checking=0; };
        scene.afterHalt=[&](Sid parent) { CHECK(parent==scene.parent);scene.host.Kill(*scene.process,0); };scene.process->RunFrame();CHECK(!scene.kernel.Get(scene.pid) && scene.deleted && diagnostics==(initial ? 1U : 0U) && !checking); // 삭제된 process 포인터를 이후 역참조하지 않는다.
    }
}

// 실제 Client DWORD와 같은 Host의 삭제 뒤 현재 진단/겹침 정리를 확인한다. 실제 포획은 실행하지 않는다.
TEST_CASE(PathArrivalChecking_ActualClientHostDeletionAndBlockedClear) {
    netstorm::client::ClientOptions options;options.gameDirectory=::netstorm::test::PatchRoot();options.noAudio=true;netstorm::client::Client client(std::move(options));
    for (const auto variant:{0U,1U,2U,3U}) { // 정상/비정상 반환과 살아남은/자기 삭제 경로를 구별한다.
        PathScene scene(OriginalEdition::Patch1078,false);auto& checking=client.GameplayGlobals()->AiDebug().Checking();checking=variant ? std::bit_cast<std::int32_t>(0x80000000U) : 0;scene.state.checking.Bind(checking);scene.returnCode=variant<2 ? 1000U : 999U;std::vector<std::uint32_t> diagnostics;
        const auto candidate=scene.pool.Allocate(2);auto raw=scene.pool.AllocatedBytes(candidate);raw[10]=1;raw[11]=0;Put(raw,4,0,2);Put(raw,14,std::bit_cast<std::uint32_t>(10.0F));Put(raw,18,std::bit_cast<std::uint32_t>(20.0F));scene.types[1].footX=scene.types[1].footY=1;scene.types[1].flags2=0x200;scene.hash.Cell(0,10,20)=candidate.value;scene.spots[20*256+10]|=8;
        scene.haltDiagnostic=[&](auto expression,auto file,auto line) { CHECK(file=="\\Ns\\O\\Pathprocess.cpp");diagnostics.push_back(line);if (line==0x28d) { CHECK(expression=="returnCode == pathKILL || returnCode == pathALREADY_DEAD || returnCode == pathLINGER");checking=0; }else { CHECK(line==0x290 && expression=="returnCode == pathALREADY_DEAD");CHECK(!scene.kernel.Get(scene.pid) && scene.deleted);checking=0; } };
        if (variant<3) scene.afterArrival=[&](Sid parent) { CHECK(parent==scene.parent);scene.host.Kill(*scene.process,0); };
        scene.process->Arrive();CHECK(!scene.kernel.Get(scene.pid) && scene.deleted && !checking);CHECK(std::count(scene.events.begin(),scene.events.end(),"clearBlocked")==1);
        CHECK(diagnostics==(variant==0 ? std::vector<std::uint32_t>{} : variant==1 ? std::vector<std::uint32_t>{0x290} : std::vector<std::uint32_t>{0x28d})); // 삭제된 경로 포인터는 다시 읽지 않는다.
    }
}
// 예약 Form0도 항상참 robust를 지나 가상 도착하며 부모 진단의 정상 복귀를 보존한다.
TEST_CASE(PathArrivalChecking_ActualHostZeroFormAndParentDiagnosticResume) {
    for (const auto variant:{0U,1U,2U}) { // 처음 부모 상태/가상 Halt 뒤 상태를 각각 현재 진단으로 복원한다.
        PathScene scene(OriginalEdition::Patch1078,false);std::uint32_t checking{0xffffffffU};scene.state.checking.Bind(checking);std::uint32_t arrivals{},diagnostics{};const auto image=scene.process->Runtime().Bytes();Put({const_cast<std::uint8_t*>(image.data()),image.size()},4,0);
        const auto parentBytes=scene.pool.Slot(scene.parent);std::span<std::uint8_t> parentRaw{const_cast<std::uint8_t*>(parentBytes.data()),parentBytes.size()}; // free입력 진단도 같은 물리 슬롯에서 복구한다.
        if (variant==1) parentRaw[11]|=3;
        if (variant==2) scene.afterHalt=[&](Sid) { parentRaw[11]|=3; };
        scene.haltDiagnostic=[&](auto,auto file,auto line) { CHECK(file=="\\Ns\\O\\Pathprocess.cpp" && line==(variant==1 ? 0x25cU : 0x286U));++diagnostics;parentRaw[11]&=static_cast<std::uint8_t>(~3U); };
        scene.afterArrival=[&](Sid parent) { CHECK(parent==scene.parent);++arrivals; };scene.process->Arrive();CHECK(scene.kernel.Get(scene.pid)==scene.process && !scene.deleted && arrivals==1 && diagnostics==(variant ? 1U : 0U));CHECK(!scene.process->Runtime().Finished() && !scene.process->Runtime().DeathWatchToken());
    }
}
