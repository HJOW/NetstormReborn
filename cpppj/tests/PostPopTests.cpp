// 독립 실제 x86의 비용/목록/통계·raw 상태·표시 결과를 재생한다.
#include "TestSupport.h"
#include "o/SquidPostPop.h"
#include "o/SquidPop.h"
#include "o/SquidUnpop.h"
#include "o/SquidFactory.h"
#include "o/SquidDisplay.h"
#include "client/Renderer.h"
#include <algorithm>
#include <bit>
#include <fstream>
#include <iostream>
#include <limits>
#include <memory>
#include <sstream>
#include <stdexcept>

using namespace netstorm;
// 이 파일 안에서만 쓰는 도우미다: Sink.
namespace {
// client SID 영역의 원본 경계를 포함하는 최소 검증 풀 크기다. 작은 임의 풀은 SidPool 계약상 유효하지 않다.
constexpr std::uint32_t kBridgePoolCapacity=24000;
// TSV의 열과 정수 비트 패턴을 손실 없이 읽는다.
std::vector<std::string> Fields(const std::string& line) {
    std::istringstream input(line); std::vector<std::string> result; std::string item;
    // 모든 필드를 원문 순서대로 유지한다.
    while (std::getline(input,item,'\t')) result.push_back(item);
    return result;
}
// 부호 있는 rect와 DWORD count 목록을 64비트로 읽는다.
std::vector<std::int64_t> Numbers(std::string text) {
    std::replace(text.begin(),text.end(),',',' '); std::replace(text.begin(),text.end(),';',' ');
    std::istringstream input(text); std::vector<std::int64_t> result; std::int64_t number;
    // -는 빈 배열이므로 실패 시 빈 목록을 돌려준다.
    while (input>>number) result.push_back(number);
    return result;
}
// raw little endian 쓰기는 원본 폭 밖을 보존한다.
void Put(std::span<std::uint8_t> bytes,std::size_t offset,std::uint32_t value,std::size_t width=4) {
    // CD frame/graph는 한 바이트다.
    for (std::size_t i=0;i<width;++i) bytes[offset+i]=static_cast<std::uint8_t>(value>>(8*i));
}
// 원본 슬롯의 모든 바이트를 비교할 hex다.
std::string Hex(std::span<const std::uint8_t> bytes) {
    // 바이트 앞의 0도 보존한다.
    constexpr char digits[]="0123456789abcdef"; std::string result;
    // 모든 raw 필드를 포함한다.
    for (auto byte:bytes) { result.push_back(digits[byte>>4]); result.push_back(digits[byte&15]); }
    return result;
}
// 호스트 엔디언과 관계없이 전체 DWORD 표를 직렬화한다.
void Words(std::vector<std::uint8_t>& bytes,std::span<const std::uint32_t> words) {
    // 활성 영역 밖 stale DWORD도 checksum에 포함한다.
    for (auto value:words) {
        // 각 값의 low byte부터 쓰는 원본 메모리 순서다.
        for (std::size_t i=0;i<4;++i) bytes.push_back(static_cast<std::uint8_t>(value>>(8*i)));
    }
}
// Python zlib와 동일한 Adler-32다. 체크섬은 전체 바이트 동일성 증명과 구별한다.
std::uint32_t Adler(std::span<const std::uint8_t> bytes) {
    // 표와 작은 목록 버퍼는 이 누적 폭을 넘지 않는다.
    constexpr std::uint32_t prime=65521; std::uint32_t a=1,b=0;
    // 순서대로 누적하고 매 바이트에서 모듈러를 적용한다.
    for (auto byte:bytes) { a=(a+byte)%prime; b=(b+a)%prime; }
    return (b<<16)|a;
}
// 두 판본의 generic base 입력이다. 원본 로딩 전체가 아니라 명시적인 fixture 준비다.
std::vector<o::RiftTypeRecord> Types(o::OriginalEdition edition) {
    std::vector<o::RiftTypeRecord> types(edition==o::OriginalEdition::Patch1078 ? 188 : 171);
    // base 초기화의 HP/깊이/발자국 입력을 지정한다.
    for (auto& t:types) { t.maxHitPoints=91; t.zOrder=7; t.footX=t.footY=1; }
    return types;
}
// 실제 Renderer와 같은 dirty 병합/100항목 full 상태를 공유한다.
struct Sink final:o::SquidDisplaySink {
    // dirty: 부분 갱신 사각형을 수집하고 화면 경계로 제한하는 관리자 (client::DirtyRegions).
    client::DirtyRegions dirty{640,480};
    // 전체 갱신이면 후속 표시는 생략한다.
    bool Suppressed() const override { return dirty.FullRedraw(); }
    // main/shadow 순서를 유지한다.
    void Invalidate(o::SquidDisplayRect r,std::uint32_t flags) override { dirty.Add({r.left,r.top,r.right,r.bottom},flags); }
};
// 새 보호 경로의 예외를 관찰한다.
template<class F> bool Throws(F operation) { try { operation(); } catch (const std::exception&) { return true; } return false; }
// 결과 열의 비용/알림/depth·전체 표/목록·raw 슬롯·dirty 모든 항목을 대조한다.
void CheckResult(const std::vector<std::string>& row,std::size_t start,const o::SquidPostPopState& state,
    const o::SidPool& pool,o::Sid sid,const Sink& sink) {
    CHECK(state.totalCost==std::stoll(row[start])); CHECK(state.productionDirty==std::stoul(row[start+1])); CHECK(state.depth==std::stoul(row[start+2]));
    const std::array<std::span<const std::uint32_t>,3> tables{state.localCounts,state.localSecondaryCounts,state.globalCounts};
    // 실제 세 Totalmade 배열 전체를 checksum으로 대조한다.
    for (std::size_t i=0;i<tables.size();++i) { std::vector<std::uint8_t> data; Words(data,tables[i]); CHECK(Adler(data)==std::stoul(row[start+3+i])); }
    const auto counts=Numbers(row[start+6]); CHECK(counts.size()==11);
    CHECK(state.providers.count==static_cast<std::uint32_t>(counts[0])); CHECK(state.factories.count==static_cast<std::uint32_t>(counts[1]));
    std::vector<std::uint8_t> data; Words(data,state.providers.entries); Words(data,state.factories.entries);
    // 중립 owner 0의 보존 메모리와 모든 소유자 목록을 포함한다.
    for (std::size_t i=0;i<state.ownerFactories.size();++i) { CHECK(state.ownerFactories[i].count==static_cast<std::uint32_t>(counts[i+2])); Words(data,state.ownerFactories[i].entries); }
    CHECK(Adler(data)==std::stoul(row[start+7])); CHECK(Hex(pool.Slot(sid))==row[start+8]);
    CHECK(sink.Suppressed()==(std::stoi(row[start+9])!=0)); const auto expected=Numbers(row[start+10]);
    CHECK(expected.size()==sink.dirty.Entries().size()*5);
    // 무시된 항목도 플래그/순서/좌표까지 확인한다.
    for (std::size_t i=0;i<std::min(expected.size()/5,sink.dirty.Entries().size());++i) {
        const auto n=i*5; const auto& e=sink.dirty.Entries()[i];
        CHECK(e.rect.left==expected[n]); CHECK(e.rect.top==expected[n+1]); CHECK(e.rect.right==expected[n+2]); CHECK(e.rect.bottom==expected[n+3]);
        CHECK(e.flags==static_cast<std::uint32_t>(expected[n+4]));
    }
}
}

// 실제 공통 후처리와 Pop/Unpop·재등록을 같은 상태/표시 객체에 연결한다.
TEST_CASE(SquidPostPop_X86_CostListsTotalsAndActiveLifecycle) {
    std::ifstream input(NETSTORM_POSTPOP_FIXTURE); CHECK(input.good());
    std::unique_ptr<o::SidPool> pool; std::unique_ptr<o::SquidHash> hash; std::unique_ptr<o::SquidFactory> factory;
    std::unique_ptr<o::SquidPostPop> post; std::unique_ptr<o::SquidDisplay> display;
    std::unique_ptr<o::SquidPop> pop; std::unique_ptr<o::SquidUnpop> unpop; std::unique_ptr<Sink> sink;
    o::SquidPostPopState state; std::vector<o::RiftTypeRecord> types; std::vector<o::SquidDisplayShape> shapes; std::vector<std::uint8_t> spots;
    o::Sid sid{}; std::uint32_t vtable=0; int number=74,begins=0,posts=0,pops=0,unpops=0,lineNumber=0; std::string line;
    // Begin/Type/State/Fill은 명시적인 준비 입력이며 원본 월드 로딩을 실행한 수치가 아니다.
    while (std::getline(input,line)) {
        ++lineNumber; if (line.empty() || line[0]=='#') continue; const auto row=Fields(line); const auto before=test::FailureCount();
        if (row[0]=="Begin") {
            pop.reset(); unpop.reset(); post.reset(); display.reset(); factory.reset(); sink.reset();
            const auto edition=row[1]=="originals" ? o::OriginalEdition::Patch1078 : o::OriginalEdition::Cd1072;
            types=Types(edition); shapes.assign(types.size(),{}); spots.assign(o::kWorldCells*o::kWorldCells,0);
            pool=std::make_unique<o::SidPool>(edition,32768,false); hash=std::make_unique<o::SquidHash>();
            factory=std::make_unique<o::SquidFactory>(*pool,types); sid=factory->Create(74,2); CHECK(sid.value==std::stoul(row[3]));
            const auto bytes=pool->Slot(sid); vtable=static_cast<std::uint32_t>(bytes[0])|(static_cast<std::uint32_t>(bytes[1])<<8)|
                (static_cast<std::uint32_t>(bytes[2])<<16)|(static_cast<std::uint32_t>(bytes[3])<<24); ++begins;
        } else if (row[0]=="Type") {
            number=std::stoi(row[1]); auto& type=types[static_cast<std::size_t>(number)];
            type.flags1=static_cast<std::uint32_t>(std::stoul(row[2])); type.flags2=static_cast<std::uint32_t>(std::stoul(row[3]));
            type.cost=std::bit_cast<float>(static_cast<std::uint32_t>(std::stoul(row[4])));
            shapes[static_cast<std::size_t>(number)]={1,true,{{11,17,12,16},{19,23,-3,5}}};
        } else if (row[0]=="State") {
            pop.reset(); unpop.reset(); post.reset(); display.reset(); state={}; sink=std::make_unique<Sink>();
            const auto pc=std::stoul(row[1]),fc=std::stoul(row[2]),oc=std::stoul(row[3]),initial=std::stoul(row[4]);
            state.providers.entries.resize(pc); state.factories.entries.resize(fc); state.providers.count=static_cast<std::uint32_t>(std::min(initial,pc));
            state.factories.count=static_cast<std::uint32_t>(std::min(initial,fc));
            // 일반 목록의 active/inactive 영역도 원본 준비 바이트와 일치시킨다.
            for (auto* list:{&state.providers,&state.factories}) {
                // 첫 항목의 현재 SID는 provider duplicate와 factory duplicate 차이를 검사한다.
                for (std::size_t i=0;i<list->entries.size();++i) list->entries[i]=i==0 ? sid.value : 0x60000000U+static_cast<std::uint32_t>(i);
            }
            // 소유자 0도 원본 메모리 보존 검사에 포함한다.
            for (std::size_t owner=0;owner<state.ownerFactories.size();++owner) {
                auto& list=state.ownerFactories[owner]; list.entries.resize(oc); list.count=static_cast<std::uint32_t>(std::min(initial,oc));
                // 원본 fixture가 지정한 stale DWORD들이다.
                for (std::size_t i=0;i<oc;++i) list.entries[i]=0x70000000U+static_cast<std::uint32_t>(owner*100+i);
            }
            state.totalCost=static_cast<std::int32_t>(std::stoll(row[5])); state.productionDirty=static_cast<std::uint32_t>(std::stoul(row[6]));
            const auto seed=static_cast<std::uint32_t>(std::stoul(row[7]));
            // 세 통계 배열 전체를 원본과 같은 서로 다른 값으로 채운다.
            for (std::size_t i=0;i<256;++i) {
                const auto value=seed+static_cast<std::uint32_t>(i)*2654435761U;
                state.localCounts[i]=value; state.localSecondaryCounts[i]=value+17; state.globalCounts[i]=value+34;
            }
            state.localOwner=static_cast<std::uint8_t>(std::stoul(row[8])); state.graphsEnabled=std::stoi(row[9])!=0;
            state.suppressed=std::stoi(row[10])!=0; state.depth=static_cast<std::uint32_t>(std::stoul(row[11]));
            post=std::make_unique<o::SquidPostPop>(*pool,types,state);
            display=std::make_unique<o::SquidDisplay>(pool->Edition(),types,shapes,*sink,o::SquidDisplayView{0,0,65536,{0,0,640,480}});
            pop=std::make_unique<o::SquidPop>(*pool,*hash,spots,display.get(),post.get()); unpop=std::make_unique<o::SquidUnpop>(*pool,*hash,spots,display.get());
        } else if (row[0]=="Fill") {
            hash->Reset(); auto bytes=pool->AllocatedBytes(sid); std::fill(bytes.begin(),bytes.end(),std::uint8_t{});
            const bool patch=pool->Edition()==o::OriginalEdition::Patch1078;
            Put(bytes,0,vtable); bytes[10]=static_cast<std::uint8_t>(number); bytes[11]=4;
            Put(bytes,14,std::bit_cast<std::uint32_t>(20.0f)); Put(bytes,18,std::bit_cast<std::uint32_t>(20.0f));
            bytes[patch ? 34 : 32]=static_cast<std::uint8_t>(std::stoul(row[1])); bytes[patch ? 40 : 35]=static_cast<std::uint8_t>(std::stoul(row[2]));
            bytes[patch ? 30 : 28]=17;
        } else if (row[0]=="PostPop") {
            post->PostPop(sid,static_cast<std::uint32_t>(std::stoul(row[1]))); CheckResult(row,2,state,*pool,sid,*sink); ++posts;
        } else if (row[0]=="Pop") {
            const auto x=std::bit_cast<float>(static_cast<std::uint32_t>(std::stoul(row[2]))),y=std::bit_cast<float>(static_cast<std::uint32_t>(std::stoul(row[3])));
            CHECK(pop->Pop(sid,types[static_cast<std::size_t>(number)],1,1,x,y,static_cast<std::uint32_t>(std::stoul(row[1])))==o::RawPopResult::Registered);
            CheckResult(row,4,state,*pool,sid,*sink); ++pops;
        } else if (row[0]=="Unpop") {
            unpop->Unpop(sid,types[static_cast<std::size_t>(number)],static_cast<std::uint32_t>(std::stoul(row[1]))); CheckResult(row,2,state,*pool,sid,*sink); ++unpops;
        } else CHECK(false);
        if (test::FailureCount()!=before) { std::cerr<<"postPop fixture 행: "<<lineNumber<<'\n'; break; }
    }
    CHECK(begins==4); CHECK(posts==768); CHECK(pops==144); CHECK(unpops==72);
}

// 최초 Pop의 비용/통계는 재등록에서 자동 중복 증가하지 않으며 직접 flags 1은 다시 집계한다.
TEST_CASE(SquidPostPop_FirstRegistrationAndProviderDuplicate_PreserveOriginalCounters) {
    auto types=Types(o::OriginalEdition::Patch1078); types[74].flags1=0x10000000; types[74].flags2=0x10000; types[74].cost=3.75f;
    o::SidPool pool(o::OriginalEdition::Patch1078,32768,false); o::SquidFactory factory(pool,types); const auto sid=factory.Create(74,2);
    pool.AllocatedBytes(sid)[34]=1; o::SquidPostPopState state; state.localOwner=1; state.providers.entries.resize(1);
    o::SquidPostPop post(pool,types,state); o::SquidHash hash; std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells);
    o::SquidPop pop(pool,hash,spots,nullptr,&post); o::SquidUnpop unpop(pool,hash,spots);
    CHECK(pop.Pop(sid,types[74],1,1,20,20)==o::RawPopResult::Registered); CHECK(state.totalCost==3); CHECK(state.globalCounts[74]==1); CHECK(state.depth==0);
    unpop.Unpop(sid,types[74]); CHECK(pop.Pop(sid,types[74],1,1,30,30)==o::RawPopResult::Registered);
    CHECK(state.totalCost==3); CHECK(state.providers.count==1); CHECK(state.productionDirty==1);
    post.Activate(sid,1); CHECK(state.totalCost==6); CHECK(state.providers.count==1); CHECK(state.productionDirty==2);
    CHECK(state.localCounts[74]==2); CHECK(state.localSecondaryCounts[74]==2); CHECK(state.globalCounts[74]==2); CHECK(state.depth==0);
}

// 후처리의 미복원 효과/손상 목록 실패도 앞선 Pop의 공간 변경을 되돌리지 않는다.
TEST_CASE(SquidPostPop_UnsupportedEffectsAndCorruptList_KeepEarlierSpaceWrites) {
    auto types=Types(o::OriginalEdition::Patch1078); types[74].flags2=0x10000; types[74].flags1=0x10000000;
    o::SidPool pool(o::OriginalEdition::Patch1078,32768,false); o::SquidFactory factory(pool,types); const auto sid=factory.Create(74,2);
    pool.AllocatedBytes(sid)[34]=1; o::SquidPostPopState state; state.providers.entries.resize(1); state.providers.count=2;
    o::SquidPostPop post(pool,types,state); o::SquidHash hash; std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells);
    o::SquidPop pop(pool,hash,spots,nullptr,&post);
    const auto prepare=[&] { auto raw=pool.AllocatedBytes(sid);raw[11]=4;raw[40]=0;hash.Reset();state.depth=0; }; // 각 실패를 독립 void 입력에서 시작한다.
    const auto partial=[&] { const auto raw=pool.Slot(sid);CHECK(raw[22]==0x40 && raw[23]==1 && raw[24]==0xdc && raw[25]==0);CHECK(raw[11]==0 && (raw[40]&0x80U) && hash.Bucket(1,20,20)==sid.value && state.depth==1); }; // 후처리 진입 전에 완료한 공간/firstPop/void 변경을 확인한다.
    CHECK(Throws([&]{ pop.Pop(sid,types[74],1,1,20,20); }));partial();
    prepare();state.providers.count=0;state.aiAttached[1]=true;
    CHECK(Throws([&]{ pop.Pop(sid,types[74],1,1,20,20); }));partial();CHECK(state.totalCost==0);
    prepare();state.aiAttached[1]=false;state.pendingPlacement=true;
    CHECK(Throws([&]{ pop.Pop(sid,types[74],1,1,20,20); }));partial();CHECK(state.globalCounts[74]==1 && state.productionDirty==2 && state.providers.count==1); //선택재검사실패앞의등록/통계는이미기록됐다.
    prepare();state.pendingPlacement=false;state.suppressed=true;
    CHECK(pop.Pop(sid,types[74],1,1,20,20)==o::RawPopResult::Registered); CHECK(state.globalCounts[74]==1); CHECK(state.depth==0);
    // 표면 그래프 생성은 거부하고 noGraph 리셋 경로만 허용한다.
    auto graphTypes=types; graphTypes[74].flags1=o::TypeFlag1::kSurface;
    o::SquidPostPopState graphState; graphState.graphsEnabled=true;
    o::SquidPostPop graphPost(pool,graphTypes,graphState);
    CHECK(Throws([&]{ graphPost.Validate(sid,1); })); graphPost.Validate(sid,0x2000001);
    // 비유한 비용은 통계/깊이/슬롯에 쓰기 전에 거부한다.
    graphTypes[74].cost=std::numeric_limits<float>::quiet_NaN();
    o::SquidPostPop invalidCost(pool,graphTypes,graphState); const auto registered=Hex(pool.Slot(sid));
    CHECK(Throws([&]{ invalidCost.Activate(sid,0x2000001); })); CHECK(graphState.depth==0); CHECK(Hex(pool.Slot(sid))==registered);
    o::SidPool other(o::OriginalEdition::Patch1078,32768,false); o::SquidPostPop wrong(other,types,state);
    CHECK(Throws([&]{ o::SquidPop invalid(pool,hash,spots,nullptr,&wrong); }));
}

// 실제 다리 postPop의 접두 관찰 240개를 재생하며 후속 연결/공통 함수는 관찰 경계로 둔다.
TEST_CASE(SquidPostPop_BridgePrefix_X86_FlagsAndExtra) {
    std::ifstream input(NETSTORM_BRIDGEPOSTPOP_FIXTURE); CHECK(input.good());
    std::array<std::size_t,3> counts{}; std::string line;
    // 세 PE의 flags/extra 입력을 각각 독립 슬롯에서 검사한다.
    while (std::getline(input,line)) {
        if (line.empty() || line.front()=='#') continue;
        const auto row=Fields(line); CHECK(row.size()==5);
        const std::size_t index=row[0]=="originals" ? 0 : row[0]=="originalCD" ? 1 : 2;
        const auto edition=index==0 ? o::OriginalEdition::Patch1078 : o::OriginalEdition::Cd1072;
        o::SidPool pool(edition,kBridgePoolCapacity,false);
        // 원본 fixture의 번호 50을 client 영역에 확보한다.
        for (std::uint16_t id=5;id<=50;++id) CHECK(pool.Allocate(2)==o::Sid{id});
        const o::Sid sid{50}; auto raw=pool.AllocatedBytes(sid);
        const auto extraOffset=index==0 ? 40U : 35U;
        raw[extraOffset]=static_cast<std::uint8_t>(std::stoul(row[2]));
        std::vector<std::uint8_t> expected(raw.begin(),raw.end());
        expected[extraOffset]=static_cast<std::uint8_t>(std::stoul(row[3]));
        std::string calls; const auto flags=static_cast<std::uint32_t>(std::stoul(row[1]));
        o::SquidPostPop::BridgePrefix(pool,sid,flags,[&](o::Sid target) {
            calls+="L:"+std::to_string(target.value)+":0:0;";
            // 최초 등록 비트는 연결 함수를 부르기 전에 이미 기록되어야 한다.
            CHECK(pool.Slot(target)[extraOffset]==expected[extraOffset]);
        });
        const auto common=row[4].find("B:"); CHECK(common!=std::string::npos);
        CHECK(calls==row[4].substr(0,common));
        CHECK(std::equal(expected.begin(),expected.end(),pool.Slot(sid).begin()));
        ++counts[index];
    }
    CHECK((counts==std::array<std::size_t,3>{80,80,80}));
}

// PATCH의 선택된 실패는 앞선 공간 쓰기를 유지하고 CD의 기존 사전 거부와 구별한다. 통계 억제도 다리 접두는 실행한다.
TEST_CASE(SquidPostPop_BridgeRequiresConnectorAndRunsBeforeSuppressedCommon) {
    // 두 raw 레이아웃 모두 같은 가상 호출 계약을 지킨다.
    for (auto edition:{o::OriginalEdition::Patch1078,o::OriginalEdition::Cd1072}) {
        auto types=Types(edition); types[82].flags1=o::TypeFlag1::kSurface; types[82].flags2=o::TypeFlag2::kBridge;
        types[82].constructorAddress=o::TypeConstructorAddress(edition,82);
        o::SidPool pool(edition,kBridgePoolCapacity,false); o::SquidFactory factory(pool,types); const auto sid=factory.Create(82,2);
        o::SquidPostPopState state; state.graphsEnabled=false; state.suppressed=true;
        o::SquidHash hash; std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells);
        o::SquidPostPop missing(pool,types,state); o::SquidPop guarded(pool,hash,spots,nullptr,&missing);
        const auto initial=std::vector(pool.Slot(sid).begin(),pool.Slot(sid).end());const auto before=Hex(initial);
        const auto prepare=[&] { auto raw=pool.AllocatedBytes(sid);std::copy(initial.begin(),initial.end(),raw.begin());hash.Reset();std::fill(spots.begin(),spots.end(),std::uint8_t{});state.depth=0; }; // 서로 독립인 실패/성공 호출의 초기 입력만 복원한다.
        const auto partial=[&](std::span<const std::uint8_t> input,bool activated) { auto expected=std::vector(input.begin(),input.end());Put(expected,14,std::bit_cast<std::uint32_t>(20.0F));Put(expected,18,std::bit_cast<std::uint32_t>(20.0F));Put(expected,22,320,2);Put(expected,24,220,2);Put(expected,4,0,2);expected[33]=0;if (activated) { expected[40]|=0x82;expected[11]&=0xfb; }return Hex(expected); }; // 최초 연결 누락 앞 공간/Activate와 다리 비트2 저장까지 원문 순서대로 남는다. fixture 기대값은 바꾸지 않는다.
        CHECK(Throws([&] { guarded.Pop(sid,types[82],1,1,20,20); }));
        if (edition==o::OriginalEdition::Patch1078) {
            CHECK(Hex(pool.Slot(sid))==partial(initial,true) && hash.Bucket(0,20,20)==sid.value);
            CHECK(spots[20*256+20]==4 && std::count_if(spots.begin(),spots.end(),[](auto bit) { return bit!=0; })==1 && state.depth==1);
        } else {
            CHECK(Hex(pool.Slot(sid))==before && hash.Bucket(0,20,20)==0);
            CHECK(std::all_of(spots.begin(),spots.end(),[](auto bit) { return bit==0; }));
        }
        std::vector<o::Sid> connected;
        o::SquidPostPop post(pool,types,state,nullptr,[&](o::Sid target) { connected.push_back(target); });
        o::SquidPop pop(pool,hash,spots,nullptr,&post);
        prepare();auto raw=pool.AllocatedBytes(sid); Put(raw,0,0xffffffff);
        const auto invalid=std::vector(raw.begin(),raw.end());
        CHECK(Throws([&] { pop.Pop(sid,types[82],1,1,20,20); }));
        if (edition==o::OriginalEdition::Patch1078) { CHECK(Hex(raw)==partial(invalid,false) && hash.Bucket(0,20,20)==sid.value && spots[20*256+20]==4); }
        else CHECK(Hex(raw)==Hex(invalid));
        // 독립 초기 입력에서 전용 bridge 표로 최초 등록을 수행한다.
        prepare();
        Put(raw,0,edition==o::OriginalEdition::Patch1078 ? 0x005034c8 : 0x00501ab0);
        CHECK(pop.Pop(sid,types[82],1,1,20,20)==o::RawPopResult::Registered);
        CHECK((connected==std::vector<o::Sid>{sid})); CHECK(raw[edition==o::OriginalEdition::Patch1078 ? 40 : 35]&2);
        CHECK(state.depth==0); CHECK(state.globalCounts[82]==0); CHECK(state.totalCost==0);
        // 콜백 누락으로 실패해도 이미 켜진 접두 비트2는 유지한다.
        const auto active=Hex(raw);
        CHECK(Throws([&] { o::SquidPostPop::BridgePrefix(pool,sid,1,{}); })); CHECK(Hex(raw)==active);
    }
}

namespace { // 다리 접두의 실제 물리 슬롯과 명시 현재 장치를 준비한다.
std::span<std::uint8_t> BridgeCurrentSlot(o::SidPool& pool,o::Sid sid=o::Sid{50}) { const auto raw=pool.Slot(sid);return {const_cast<std::uint8_t*>(raw.data()),raw.size()}; } // free/contained 이후에도 원문이 쓰는 같은 배열이다.
}
TEST_CASE(PostPrefixCurrent_BridgeNoSelectedFlagSkipsRawAndDevice) { // flags0/2는 원문 접두에서 슬롯이나 연결 장치를 읽지 않는다.
    o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);
    for (const auto flags:{0U,2U,0x20000U}) o::SquidPostPop::BridgePrefix(pool,o::Sid{65000},flags,{}); // 미도달 SID를 먼저 검증하지 않는다.
    CHECK(true);
}
TEST_CASE(PostPrefixCurrent_BridgeMissingConnectorKeepsFirstBitAndLife) { // 최초 비트2 저장은 연결 누락보다 먼저이며 현재 물리 수명/TYPE를 추가 거부하지 않는다.
    for (const auto life:{1U,8U,9U}) { // free·contained·두 비트 조합을 독립 입력으로 준다.
        o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);auto raw=BridgeCurrentSlot(pool);raw[10]=255;raw[11]=static_cast<std::uint8_t>(life);raw[40]=0x10;auto expected=std::vector(raw.begin(),raw.end());expected[40]=0x12;CHECK(Throws([&] { o::SquidPostPop::BridgePrefix(pool,o::Sid{50},1,{}); }) && std::ranges::equal(raw,expected));
    }
}
TEST_CASE(PostPrefixCurrent_BridgeFlag4ReadsOnlyCurrentAbstractGate) { // flags4의 abstract1은 장치 없이 반환하고 그 외는 쓰기 없이 장치를 요구한다.
    o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);auto raw=BridgeCurrentSlot(pool);raw[40]=1;o::SquidPostPop::BridgePrefix(pool,o::Sid{50},4,{});CHECK(raw[40]==1);raw[40]=0;CHECK(Throws([&] { o::SquidPostPop::BridgePrefix(pool,o::Sid{50},4,{}); }) && raw[40]==0);
}
TEST_CASE(PostPrefixCurrent_BridgeReturnKeepsCallbackCurrentSlot) { // 선택 연결의 정상 복귀 뒤 TYPE/free/extra/VT를 재검사하거나 비트2를 다시 쓰지 않는다.
    o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);auto raw=BridgeCurrentSlot(pool);raw[40]=0;std::uint32_t calls{};o::SquidPostPop::BridgePrefix(pool,o::Sid{50},1,[&](o::Sid sid) { CHECK(sid==o::Sid{50} && raw[40]==2);++calls;raw[10]=255;raw[11]=9;raw[40]=0;Put(raw,0,0); });CHECK(calls==1 && raw[11]==9 && raw[40]==0 && raw[10]==255);
}
TEST_CASE(PostPrefixCurrent_BridgeCallableSurvivesSelfUnbinding) { // 실행 중 콜백이 자기 연결을 반납해도 현재 callable의 대여 상태를 유지한다.
    o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);std::function<void(o::Sid)> connector;auto owner=std::make_shared<int>(7);std::weak_ptr<int> weak=owner;connector=[owner,&connector,&weak](o::Sid) { connector={};CHECK(!weak.expired() && *owner==7); };owner.reset();o::SquidPostPop::BridgePrefix(pool,o::Sid{50},1,connector);CHECK(weak.expired() && !connector);
}
TEST_CASE(PostPrefixCurrent_BridgeVirtualVtableAndExplicitPreflightDiffer) { // 실제 PATCH VT 분배는 도달하지 않는 TYPE/연결을 강제하지 않으며 명시 사전 검사는 무효과다.
    auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,0x5034c8);raw[10]=255;raw[11]=9;raw[40]=0;CHECK(body.HandlesBridge(o::Sid{50}));++state.depth;body.PostPopVirtual(o::Sid{50},0);CHECK(state.depth==0);
    ++state.depth;CHECK(Throws([&] { body.PostPopVirtual(o::Sid{50},1); }) && raw[40]==2 && state.depth==1);raw[10]=74;raw[11]=raw[40]=0;state.depth=0;const auto before=Hex(raw);CHECK(Throws([&] { body.Validate(o::Sid{50},1); }) && Hex(raw)==before && state.depth==0);
}
TEST_CASE(PostPrefixCurrent_BridgeThrownEffectKeepsPrefixAndCallbackWrites) { // 연결 장치의 명시 중단 뒤 최초 쓰기/장치 쓰기를 되돌리지 않는다.
    o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);auto raw=BridgeCurrentSlot(pool);raw[40]=0;CHECK(Throws([&] { o::SquidPostPop::BridgePrefix(pool,o::Sid{50},1,[&](o::Sid) { CHECK(raw[40]==2);raw[11]=9;throw std::runtime_error("명시 다리 연결 중단"); }); }) && raw[40]==2 && raw[11]==9);
}

TEST_CASE(TeleportCurrent_NoFirstUsesActualVtableWithoutDeviceOrTypeGate) { // flags0/2/4는 현재 TYPE/free와 무관한 실제 VT 몸체에서 미선택 접두를 생략한다.
    for (const auto flags:{0U,2U,4U}) { // 최초 비트가 없는 세 입력은 같은 물리 슬롯을 읽는 공통 부모로만 간다.
        auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,0x5070c0);raw[10]=255;raw[11]=9;raw[40]=8;const auto before=Hex(raw);body.PostPopVirtual(o::Sid{50},flags);CHECK(state.depth==0 && Hex(raw)==before);
    }
}
TEST_CASE(IslandCurrent_DispatchNonFirstSkipsMissingPrefixAndPhysicalType) { // 두 실제 VT는 현재 TYPE/free와 무관하며 비최초에서 접두 장치 없이 공통으로 간다.
    for (const auto vtable:{0x506d98U,0x506f08U}) { // 서로 다른 실제 섬/표면 재정의를 같은 비최초 규칙으로 대조한다.
        auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,vtable);raw[10]=255;raw[11]=9;
        for (const auto flags:{0U,2U,4U}) { state.depth=1;body.PostPopVirtual(o::Sid{50},flags);CHECK(state.depth==0 && raw[11]==9); } // 공통 suppressed 경로만 호출하고 접두를 읽지 않는다.
    }
}
TEST_CASE(IslandCurrent_DispatchFirstRequiresSelectedPrefixBeforeCommon) { // 최초 접두 미설치는 같은 깊이/물리를 유지한 채 공통 앞에서 명시 실패한다.
    for (const auto vtable:{0x506d98U,0x506f08U}) { // 섬과 표면의 각 선택 장치를 따로 확인한다.
        auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,vtable);const auto before=Hex(raw);CHECK(Throws([&] { body.PostPopVirtual(o::Sid{50},1); }) && state.depth==1 && Hex(raw)==before);
    }
}
TEST_CASE(IslandCurrent_DispatchKeepsSelectedCallableDuringSelfUnbinding) { // 현재 접두가 자기 연결과 타입을 바꾸어도 실행 캡처는 공통 호출 직전까지 유효하다.
    for (const bool surface:{false,true}) { // 두 장치 모두 설치 시점의 캡처를 안전하게 빌린다.
        auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,surface ? 0x506f08 : 0x506d98);raw[10]=74;auto owner=std::make_shared<int>(7);std::weak_ptr<int> weak=owner;
        std::function<void(o::Sid,std::uint32_t)> selected=[&,owner](auto,auto flags) { CHECK(flags==1);if (surface) body.SetSurfacePrefix({});else body.SetIslandPrefix({});CHECK(*owner==7 && !weak.expired());raw[10]=255; };
        if (surface) body.SetSurfacePrefix(std::move(selected));else body.SetIslandPrefix(std::move(selected));owner.reset();body.PostPopVirtual(o::Sid{50},1);CHECK(state.depth==0 && weak.expired() && raw[10]==255);
    }
}
TEST_CASE(TeleportCurrent_MissingSelectedPrefixFailsBeforeCommon) { // 최초 생성 장치 누락은 공통 부모 앞에서 실패하고 raw를 쓰지 않는다.
    auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,0x5070c0);const auto before=Hex(raw);CHECK(Throws([&] { body.PostPopVirtual(o::Sid{50},1); }) && state.depth==1 && Hex(raw)==before);
}
TEST_CASE(TeleportCurrent_SelectedPrefixKeepsPhysicalMutationsBeforeCommon) { // 현재 객체 TYPE134를 요구하지 않고 선택 콜백 뒤 수명/TYPE/VT를 되돌리지 않는다.
    auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,0x5070c0);raw[10]=74;raw[11]=1;raw[40]=8;std::uint32_t calls=0;body.SetTeleportPrefix([&](auto sid,auto flags) { CHECK(sid==o::Sid{50} && flags==3 && state.depth==1);++calls;raw[10]=255;raw[11]=9;Put(raw,0,0); });body.PostPopVirtual(o::Sid{50},3);CHECK(calls==1 && state.depth==0 && raw[10]==255 && raw[11]==9);
}
TEST_CASE(TeleportCurrent_CallableSurvivesSelfUnbinding) { // 접두가 자기 연결을 반납해도 현재 callable의 캡처는 호출 종료까지 살아 있다.
    auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);Put(BridgeCurrentSlot(pool),0,0x5070c0);auto owner=std::make_shared<int>(7);std::weak_ptr<int> weak=owner;body.SetTeleportPrefix([owner,&body,&weak](auto,auto) { body.SetTeleportPrefix({});CHECK(*owner==7 && !weak.expired()); });owner.reset();body.PostPopVirtual(o::Sid{50},1);CHECK(weak.expired() && state.depth==0);
}
TEST_CASE(TeleportCurrent_ThrownPrefixKeepsEffectsAndDepth) { // 명시 생성 실패 뒤 앞선 콜백 쓰기는 남고 공통 깊이는 아직 줄지 않는다.
    auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,0x5070c0);body.SetTeleportPrefix([&](auto,auto) { raw[34]=8;throw std::runtime_error("명시 생성 중단"); });CHECK(Throws([&] { body.PostPopVirtual(o::Sid{50},1); }) && raw[34]==8 && state.depth==1);
}
TEST_CASE(TeleportCurrent_LateCommonFailureKeepsSelectedCreationAndCurrentTypeCounts) { // 접두가 바꾼 현재 TYPE의 공통 통계 뒤 선택 재검사 실패까지 앞선 효과를 보존한다.
    auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.depth=1;state.pendingPlacement=true;state.localOwner=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);std::fill(raw.begin(),raw.end(),std::uint8_t{});Put(raw,0,0x5070c0);raw[10]=74;raw[34]=1;std::uint32_t calls=0;body.SetTeleportPrefix([&](auto,auto) { ++calls;raw[10]=75; });CHECK(Throws([&] { body.PostPopVirtual(o::Sid{50},0x2000001); }) && calls==1 && state.GlobalCounts()[75]==1 && state.GlobalCounts()[74]==0 && state.depth==1);
}
TEST_CASE(TeleportCurrent_ExplicitPreflightRemainsSeparate) { // 명시 Validate의 raw 수명 거부는 실제 가상 몸체의 앞에 삽입하지 않는다.
    auto types=Types(o::OriginalEdition::Patch1078);o::SidPool pool(o::OriginalEdition::Patch1078,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);auto raw=BridgeCurrentSlot(pool);Put(raw,0,0x5070c0);raw[10]=74;raw[11]=1;std::uint32_t calls=0;body.SetTeleportPrefix([&](auto,auto) { ++calls; });CHECK(Throws([&] { body.Validate(o::Sid{50},1); }) && calls==0);body.PostPopVirtual(o::Sid{50},1);CHECK(calls==1 && state.depth==0);
}
TEST_CASE(TeleportCurrent_CdDoesNotUsePatchPrefix) { // CD 기존 지원/사전 계약에 PATCH Teleport 접두를 임의 이식하지 않는다.
    auto types=Types(o::OriginalEdition::Cd1072);o::SidPool pool(o::OriginalEdition::Cd1072,kBridgePoolCapacity,false);o::SquidPostPopState state;state.suppressed=true;state.depth=1;o::SquidPostPop body(pool,types,state);const auto view=pool.Slot(o::Sid{50});auto raw=std::span<std::uint8_t>(const_cast<std::uint8_t*>(view.data()),view.size());std::fill(raw.begin(),raw.end(),std::uint8_t{});Put(raw,0,0x5070c0);raw[10]=134;std::uint32_t calls=0;body.SetTeleportPrefix([&](auto,auto) { ++calls; });try { body.PostPopVirtual(o::Sid{50},1); }catch (const std::exception&) {}CHECK(calls==0);
}

// 실제 .type 속성을 float cost로 읽으며 누락/중복/문자열 비용의 원본 규칙을 유지한다.
TEST_CASE(SquidPostPop_TypeCost_LoadsFloatAndRejectsString) {
    const auto edition=o::OriginalEdition::Patch1078; const auto order=o::TypeLoadOrder(edition);
    std::vector<o::RiftTypeDefinition> definitions(order.size());
    definitions[0]=o::RiftTypeDefinition::Parse("typename test { cost=-0.5; cost=3.75; } A00:default:\"a.gif\"#0;");
    std::vector<o::RiftTypeSource> sources;
    // 원본 로드 순서를 유지하며 나머지 비용은 0 기본값으로 둔다.
    for (std::size_t i=0;i<order.size();++i) sources.push_back({order[i],&definitions[i]});
    const o::RiftTypeTable table(edition,sources); CHECK(table.Types()[70].cost==3.75f); CHECK(table.Types()[71].cost==0);
    definitions[0]=o::RiftTypeDefinition::Parse("typename test { cost=\"invalid\"; } A00:default:\"a.gif\"#0;");
    CHECK(Throws([&]{ o::RiftTypeTable invalid(edition,sources); }));
}
