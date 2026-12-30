// 실제 SID 풀과 공통 postPop/Pop의 독립 x86 기대값·명시 사전 계산·부분 쓰기를 검증한다.
#include "TestSupport.h"
#include "o/RawGraph.h"
#include "o/SquidFactory.h"
#include "o/SquidPostPop.h"
#include "o/SquidPop.h"
#include "o/SquidUnpop.h"
#include "o/SquidDisplay.h"
#include "client/Renderer.h"
#include <algorithm>
#include <bit>
#include <fstream>
#include <iostream>
#include <memory>
#include <sstream>
#include <stdexcept>

using namespace netstorm;
// 이 파일 안에서만 쓰는 도우미다: Sink.
namespace {
// TSV 열과 hex 슬롯 목록은 구분자를 보존하여 읽는다.
std::vector<std::string> Split(const std::string& text,char delimiter) {
    std::istringstream input(text); std::vector<std::string> result; std::string item;
    // 빈 입력도 한 필드로 읽어 잘못된 fixture를 감지한다.
    while (std::getline(input,item,delimiter)) result.push_back(item);
    return result;
}
// 부호 있는 입력 행을 읽으며 -는 빈 목록이다.
std::vector<std::vector<int>> Rows(const std::string& text) {
    std::vector<std::vector<int>> result; if (text=="-") return result;
    // 각 행은 원본 입력 순서를 유지한다.
    for (auto row:Split(text,';')) {
        std::replace(row.begin(),row.end(),',',' '); std::istringstream input(row); int value; std::vector<int> values;
        // 모든 정수 필드를 읽는다.
        while (input>>value) values.push_back(value);
        result.push_back(std::move(values));
    }
    return result;
}
// 실제 raw hex의 모든 byte를 읽는다.
std::vector<std::uint8_t> Bytes(const std::string& hex) {
    std::vector<std::uint8_t> bytes;
    // 두 자리씩 little endian 메모리 순서로 읽는다.
    for (std::size_t p=0;p<hex.size();p+=2) bytes.push_back(static_cast<std::uint8_t>(std::stoul(hex.substr(p,2),nullptr,16)));
    return bytes;
}
// 호스트 엔디언과 관계없이 지정 폭을 기록한다.
void Put(std::span<std::uint8_t> bytes,std::size_t offset,std::uint32_t value,std::size_t width=4) {
    // low byte부터 원본 필드 폭만 쓴다.
    for (std::size_t i=0;i<width;++i) bytes[offset+i]=static_cast<std::uint8_t>(value>>(8*i));
}
// 전체 표 checksum을 위해 원본 WORD/DWORD를 직렬화한다.
void Append(std::vector<std::uint8_t>& bytes,std::uint32_t value,std::size_t width) {
    // 타입 padding과 호스트 포인터는 포함하지 않는다.
    for (std::size_t i=0;i<width;++i) bytes.push_back(static_cast<std::uint8_t>(value>>(8*i)));
}
// Python의 zlib와 같은 Adler-32이며 byte별 비교와 구별한다.
std::uint32_t Adler(std::span<const std::uint8_t> bytes) {
    // 원본 checksum 자체가 아니라 fixture 대조 도구의 모듈러다.
    constexpr std::uint32_t prime=65521; std::uint32_t a=1,b=0;
    // 전체 버퍼를 순서대로 누적한다.
    for (auto byte:bytes) { a=(a+byte)%prime; b=(b+a)%prime; }
    return (b<<16)|a;
}
// 기존 표의 원본 WORD 세 개를 signed로 해석한다.
std::array<o::GraphRecord,o::Graph::kTableSize> Records(const std::string& hex) {
    const auto bytes=Bytes(hex); std::array<o::GraphRecord,o::Graph::kTableSize> records{};
    // 각 레코드의 미사용 reserved WORD도 입력한다.
    for (std::size_t i=0;i<records.size();++i) {
        std::array<std::int16_t,3> words{};
        // 두 바이트의 부호 확장을 명시한다.
        for (std::size_t j=0;j<3;++j) {
            const auto p=i*6+j*2;
            words[j]=std::bit_cast<std::int16_t>(static_cast<std::uint16_t>(bytes[p]|(static_cast<std::uint16_t>(bytes[p+1])<<8)));
        }
        records[i]={words[0],words[1],words[2]};
    }
    return records;
}
// 원본 스택의 활성 범위 밖 오래된 DWORD를 모두 읽는다.
std::array<std::uint32_t,o::Graph::kFloodSize> Stack(const std::string& hex) {
    const auto bytes=Bytes(hex); std::array<std::uint32_t,o::Graph::kFloodSize> stack{};
    // little endian DWORD로 조합한다.
    for (std::size_t i=0;i<stack.size();++i)
        // 모든 바이트를 포함한다.
        for (std::size_t j=0;j<4;++j) stack[i]|=static_cast<std::uint32_t>(bytes[i*4+j])<<(8*j);
    return stack;
}
// 실제 Renderer의 dirty 순서·플래그·합침을 공유한다.
struct Sink final:o::SquidDisplaySink {
    // dirty: 부분 갱신 사각형을 수집하고 화면 경계로 제한하는 관리자 (client::DirtyRegions).
    client::DirtyRegions dirty{640,480};
    // 전체 표시 억제 상태도 원본 출력에 포함한다.
    bool Suppressed() const override { return dirty.FullRedraw(); }
    // 공통 가상 표시의 사각형을 실제 병합기에 전달한다.
    void Invalidate(o::SquidDisplayRect r,std::uint32_t flags) override { dirty.Add({r.left,r.top,r.right,r.bottom},flags); }
};
// 판본별 타입 배열을 원본 Create의 합성 입력과 맞춘다.
std::vector<o::RiftTypeRecord> Types(o::OriginalEdition edition) {
    std::vector<o::RiftTypeRecord> types(edition==o::OriginalEdition::Patch1078 ? 188 : 171);
    // 그래프 계산과 무관한 base 초기화 값도 명시한다.
    for (auto& type:types) { type.maxHitPoints=91; type.zOrder=7; type.footX=type.footY=1; type.cost=1.25f; }
    return types;
}
// 할당한 슬롯 전체를 fixture 입력으로 채운다. derived ctor/월드 초기화의 복원이 아니다.
void Node(o::SidPool& pool,o::Sid sid,std::uint8_t number,const std::vector<int>& n,std::uint16_t next=0) {
    auto bytes=pool.AllocatedBytes(sid); std::fill(bytes.begin(),bytes.end(),std::uint8_t{});
    const bool patch=pool.Edition()==o::OriginalEdition::Patch1078;
    Put(bytes,0,patch ? 0x501dd0U : 0x5058d8U); Put(bytes,4,next,2); Put(bytes,8,23,2); bytes[10]=number; bytes[11]=static_cast<std::uint8_t>(n[9]);
    Put(bytes,14,std::bit_cast<std::uint32_t>(static_cast<float>(n[0]))); Put(bytes,18,std::bit_cast<std::uint32_t>(static_cast<float>(n[1])));
    bytes[patch ? 30 : 28]=static_cast<std::uint8_t>(n[11]); bytes[patch ? 33 : 31]=static_cast<std::uint8_t>(n[12]);
    bytes[patch ? 34 : 32]=1; Put(bytes,patch ? 36 : 34,static_cast<std::uint32_t>(n[8]),patch ? 4U : 1U);
    bytes[patch ? 40 : 35]=static_cast<std::uint8_t>(n[10]);
}
// 성공/예외를 확인하는 새 호스트 보호 경로다.
template<class F> bool Throws(F operation) { try { operation(); } catch (const std::exception&) { return true; } return false; }
// 기존 원문 입력을 그대로 유지하고 새 Pop 부모가 요구하는 현재 TYPE와 실제 grid 오류 로그만 연결한다.
void BindGraphFixturePop(o::SquidPop& pop,std::span<const o::RiftTypeRecord> types) {
    o::SquidPopDiagnostics diagnostics;diagnostics.types=types;diagnostics.trace=[](auto level,std::string_view text) { CHECK(level==29 && text.starts_with("ERROR: gridSid ") && text.ends_with("\n")); };
    pop.BindDiagnostics(std::move(diagnostics));
}
// 전체 표와 전체 스택의 stale 영역을 검사한다.
std::array<std::uint32_t,2> GraphHashes(const o::RawGraph& graph) {
    std::vector<std::uint8_t> records,stack;
    // reserved WORD도 포함한다.
    for (auto r:graph.Records()) { Append(records,static_cast<std::uint16_t>(r.surfaces),2); Append(records,static_cast<std::uint16_t>(r.inUse),2); Append(records,static_cast<std::uint16_t>(r.reserved),2); }
    // 모든 DWORD를 보존하여 비교한다.
    for (auto value:graph.FloodStack()) Append(stack,value,4);
    return {Adler(records),Adler(stack)};
}
// 새 공유 수명 검사는 checksum 대신 모든 기록/stack BYTE를 직접 보존 대조한다.
std::vector<std::uint8_t> SharedGraphBytes(const o::RawGraphStorage& storage) {
    std::vector<std::uint8_t> bytes; // 호스트 padding을 제외한 원문의 두 별도 배열만 직렬화한다.
    for (const auto& record:storage.records) { Append(bytes,static_cast<std::uint16_t>(record.surfaces),2);Append(bytes,static_cast<std::uint16_t>(record.inUse),2);Append(bytes,static_cast<std::uint16_t>(record.reserved),2); } // 각 행의 세WORD를 모두 비교한다.
    for (const auto value:storage.stack) Append(bytes,value,4); // 비활성 flood 흔적까지 보존해야 한다.
    return bytes;
}
// 실제 부모 연결 뒤 추가된 진단은 별도 PE 관측의 식/파일/행 목록에 있을 때만 허용한다.
const std::vector<std::string>& NativeGraphParentDiagnostics() {
    static const auto events=[] {
        std::ifstream input(NETSTORM_GRAPH_LIVE_CHECKING_FIXTURE);
        if (!input) throw std::runtime_error("현재 Graph 부모의 원문 진단 fixture가 없습니다");
        std::vector<std::string> result;std::string line;
        // 전체 원문 행에서 이벤트 열만 읽고 기존 geometry/바이트 기대값은 바꾸지 않는다.
        while (std::getline(input,line)) {
            if (!line.empty() && line.back()=='\r') line.pop_back();if (line.empty() || line.front()=='#') continue;
            const auto row=Split(line,'\t');if (row.size()!=10) throw std::runtime_error("현재 Graph 부모 fixture 열 수 오류");
            // 로그를 제외한 실제 원문 assertion만 진단 카탈로그에 넣는다.
            for (const auto& event:Split(row[9],'|')) if (event.starts_with("a:") && std::find(result.begin(),result.end(),event.substr(2))==result.end()) result.push_back(event.substr(2));
        }
        return result;
    }();return events;
}
}

// 공통 입력/전체 출력 대조를 공유하되 기대값은 각 실제 x86 도구가 독립적으로 기록한다.
static void ReplayRawGraph(const char* path,int expectedBegins,int expectedCalls,bool regionFixture,bool globalFixture=false,
    o::GraphRecovery recovery=o::GraphRecovery::Reject,bool checkingEnabled=false) {
    std::ifstream input(path); CHECK(input.good()); std::string line; int lineNumber=0,begins=0,calls=0;
    std::size_t diagnosticCalls=0; // 켜진 실제 영역 경로의 선택 진단 횟수만 관측하며 fixture의 바이트 기대값은 유지한다.
    std::size_t parentDiagnosticCalls=0; // 실제 Add/Flood 연결 후 추가된 원문 부모 진단은 독립 PE 목록으로만 허용한다.
    std::unique_ptr<o::SidPool> pool; std::unique_ptr<o::SquidHash> hash; std::unique_ptr<o::RawGraph> graph;
    std::unique_ptr<o::SquidPostPop> post; std::unique_ptr<o::SquidPop> pop; std::unique_ptr<o::SquidDisplay> display; std::unique_ptr<Sink> sink;
    std::unique_ptr<o::SquidUnpop> unpop;
    std::vector<o::Sid> ids; std::vector<o::RiftTypeRecord> types; std::vector<std::vector<o::FrameCode>> frames;
    std::vector<o::SquidDisplayShape> shapes; std::vector<std::uint8_t> spots; o::SquidPostPopState state;
    // Begin/Setup은 기계어 함수 검증 횟수에 포함하지 않는 명시적 준비 입력이다.
    while (std::getline(input,line)) {
        ++lineNumber; if (line.empty() || line[0]=='#') continue; const auto row=Split(line,'\t'); const auto before=test::FailureCount();
        if (row[0]=="Begin") {
            unpop.reset(); pop.reset(); post.reset(); graph.reset(); display.reset(); sink.reset();
            const auto edition=row[1]=="originals" ? o::OriginalEdition::Patch1078 : o::OriginalEdition::Cd1072;
            types=Types(edition); frames.assign(types.size(),{}); shapes.assign(types.size(),{}); spots.assign(o::kWorldCells*o::kWorldCells,0);
            pool=std::make_unique<o::SidPool>(edition,32768,false); hash=std::make_unique<o::SquidHash>();
            o::SquidFactory factory(*pool,types); ids.clear(); const auto expected=Rows(row[3]).at(0);
            // 각 실행 파일 배치의 실제 client SID 할당 순서도 확인한다.
            for (int i=0;i<7;++i) { ids.push_back(factory.Create(74,2)); CHECK(ids.back().value==expected[static_cast<std::size_t>(i)]); }
            ++begins;
        } else if (row[0]=="Setup") {
            unpop.reset(); pop.reset(); post.reset(); graph.reset(); display.reset(); sink=std::make_unique<Sink>(); hash->Reset(); std::fill(spots.begin(),spots.end(),std::uint8_t{});
            if (globalFixture) {
                // 이 fixture는 free 슬롯도 입력한다. 다음 Setup은 기존 쓰기 보호를 우회하지 않고 같은 풀/번호를 다시 준비한다.
                pool=std::make_unique<o::SidPool>(pool->Edition(),32768,false); o::SquidFactory factory(*pool,types);
                // 실제 Reset/Create 이후 번호가 Begin의 준비 입력과 같은지 확인한다.
                for (auto id:ids) CHECK(factory.Create(74,2)==id);
            }
            const auto nodes=Rows(row[1]); CHECK(nodes.size()==ids.size());
            // 지도는 발자국 전체가 아니라 실제 기준점 버킷/체인을 입력한다.
            for (std::size_t i=0;i<nodes.size();++i) {
                const auto& n=nodes[i]; auto& type=types[74+i]; type.flags1=static_cast<std::uint32_t>(n[4]); type.flags2=static_cast<std::uint32_t>(n[5]);
                type.footX=n[2]; type.footY=n[3]; frames[74+i]={{static_cast<std::uint8_t>(n[6]),static_cast<std::uint8_t>(n[7]),1,0},{65,80,2,0}};
                shapes[74+i]={2,true,{{11,17,12,16},{19,23,-3,5},{11,17,12,16},{19,23,-3,5}}};
                const auto level=regionFixture ? n[12] : 0;
                const bool mapped=!(n[9]&4) && (regionFixture || n[12]==0);
                const auto next=static_cast<std::uint16_t>(mapped && regionFixture ? hash->Bucket(level,static_cast<float>(n[0]),static_cast<float>(n[1])) : 0);
                Node(*pool,ids[i],static_cast<std::uint8_t>(74+i),n,next);
                if (!(n[9]&4) && (regionFixture || n[12]==0)) {
                    auto& head=hash->Bucket(level,static_cast<float>(n[0]),static_cast<float>(n[1]));
                    head=ids[i].value;
                }
            }
            // 내부 spot 후보를 별도로 준비한다.
            for (const auto& s:Rows(row[2])) spots[static_cast<std::size_t>(s[1]*o::kWorldCells+s[0])]=static_cast<std::uint8_t>(s[2]);
            state={}; state.totalCost=53; state.depth=5; state.localOwner=1; state.graphsEnabled=true;
            // 세 Totalmade 전체에 동일한 stale DWORD 입력을 넣는다.
            for (std::size_t i=0;i<256;++i) {
                const auto value=31337U+static_cast<std::uint32_t>(i)*2654435761U;
                state.localCounts[i]=value; state.localSecondaryCounts[i]=value+17; state.globalCounts[i]=value+34;
            }
            auto stack=regionFixture ? std::array<std::uint32_t,o::Graph::kFloodSize>{} : Stack(row[4]);
            // 새 fixture는 긴 stale 스택을 반복 저장하지 않고 입력 시드로 복원한다.
            if (regionFixture) for (std::size_t i=0;i<stack.size();++i) stack[i]=static_cast<std::uint32_t>(std::stoul(row[4])+i);
            graph=std::make_unique<o::RawGraph>(*pool,*hash,spots,types,frames,Records(row[3]),stack,recovery);
            if (checkingEnabled) graph->BindDiagnostics({o::RawCheckingFlag{checkingEnabled},[&](std::string_view expression,std::string_view file,std::uint32_t line) {
                CHECK(file=="\\Ns\\O\\Graph.cpp");const bool remove=(line==0x59 && expression=="inUse") || (line==0x5a && expression=="numSurfaces > 0");
                if (remove) ++diagnosticCalls;
                else {
                    const auto event=std::to_string(line)+':'+std::string(expression)+':'+std::string(file);const auto& allowed=NativeGraphParentDiagnostics();
                    CHECK(std::find(allowed.begin(),allowed.end(),event)!=allowed.end());++parentDiagnosticCalls;
                }
            }}); // 기존 참조 진단은760행, 추가된 부모 진단은 별도144행의 실제 PE 출력에만 의존한다. 슬롯/표/지도 기대값은 그대로다.
            post=std::make_unique<o::SquidPostPop>(*pool,types,state,graph.get());
            display=std::make_unique<o::SquidDisplay>(pool->Edition(),types,shapes,*sink,o::SquidDisplayView{0,0,65536,{0,0,640,480}});
            pop=std::make_unique<o::SquidPop>(*pool,*hash,spots,display.get(),post.get());
            BindGraphFixturePop(*pop,types); // 기존 fixture의 flags/슬롯/geometry/장부 기대값은 바꾸지 않는다.
            unpop=std::make_unique<o::SquidUnpop>(*pool,*hash,spots,display.get());
        } else {
            const auto args=Rows(row[1]);
            if (row[0]=="Pop") {
                // void 입력의 결과는 실제 x86 출력의 void 해제 여부로 읽는다. 패치 충돌은 부분 쓰기를 남긴다.
                const auto expectedRoot=Bytes(Split(row[3],';').front());
                const auto expected=(expectedRoot[11]&4) ? o::RawPopResult::Overlap : o::RawPopResult::Registered;
                const auto& a=args.at(0); CHECK(pop->Pop(ids[0],types[74],1,1,static_cast<float>(a[1]),static_cast<float>(a[2]),static_cast<std::uint32_t>(a[0]))==expected);
            } else if (row[0]=="PostPop") post->PostPop(ids[0],static_cast<std::uint32_t>(args.at(0)[0]));
            else if (row[0]=="Region") graph->InvalidateRegion(ids[0]);
            else if (row[0]=="Add") graph->Add(ids[0]);
            else if (row[0]=="Detach") graph->Detach(ids[0],args.at(0)[0]!=0,static_cast<std::uint8_t>(args.at(0)[1]));
            else if (row[0]=="Unpop") unpop->Unpop(ids[0],types[74],static_cast<std::uint32_t>(args.at(0)[0]));
            else if (row[0]=="Release") pool->Release(ids[0]);
            else if (row[0]=="Rebuild") graph->Rebuild(args.at(0)[0]!=0);
            else if (row[0]=="Allocate") CHECK(graph->Allocate()==std::stoul(row[2]));
            else if (row[0]=="Flood") CHECK(graph->Flood(ids[0],static_cast<std::uint8_t>(args.at(0)[0]))==std::stoul(row[2])); else CHECK(false);
            if (row.size()==17) {
                // 전역 재구성 fixture는 checksum 외에 255개 레코드의 모든 바이트도 직접 비교한다.
                std::vector<std::uint8_t> table;
                // 앞 두 WORD·reserved·sentinel/미사용 번호를 원본 순서로 직렬화한다.
                for (auto r:graph->Records()) { Append(table,static_cast<std::uint16_t>(r.surfaces),2); Append(table,static_cast<std::uint16_t>(r.inUse),2); Append(table,static_cast<std::uint16_t>(r.reserved),2); }
                CHECK(table==Bytes(row[16]));
            }
            const auto raw=Split(row[3],';');
            // 7개 슬롯의 vtable·graph·좌표·state·payload 모든 바이트를 직접 비교한다.
            for (std::size_t i=0;i<ids.size();++i) {
                const auto expected=Bytes(raw[i]); const auto actual=pool->Slot(ids[i]); CHECK(std::equal(actual.begin(),actual.end(),expected.begin(),expected.end()));
            }
            const auto checksums=GraphHashes(*graph); CHECK(checksums[0]==std::stoul(row[4])); CHECK(checksums[1]==std::stoul(row[5]));
            std::vector<std::uint8_t> heads;
            // 4단계 해시 전체를 원본 배열 순서로 대조한다.
            for (int level=0;level<4;++level)
                // 모든 머리를 WORD로 직렬화한다.
                for (auto id:hash->Entries(level)) Append(heads,id,2);
            CHECK(Adler(heads)==std::stoul(row[6])); CHECK(Adler(spots)==std::stoul(row[7])); CHECK(Adler(pool->Bytes())==std::stoul(row[8]));
            CHECK(state.totalCost==std::stoll(row[9])); CHECK(state.depth==std::stoul(row[10]));
            const std::array<std::span<const std::uint32_t>,3> tables{state.localCounts,state.localSecondaryCounts,state.globalCounts};
            // 연산 대상 이외의 타입 통계도 비교한다.
            for (std::size_t i=0;i<3;++i) {
                std::vector<std::uint8_t> bytes;
                // 대상 타입 이외의 stale DWORD도 전체 checksum에 포함한다.
                for (auto v:tables[i]) Append(bytes,v,4);
                CHECK(Adler(bytes)==std::stoul(row[11+i]));
            }
            CHECK(sink->Suppressed()==(std::stoi(row[14])!=0)); const auto dirty=Rows(row[15]); CHECK(dirty.size()==sink->dirty.Entries().size());
            // dirty 항목의 좌표·플래그·순서를 모두 비교한다.
            for (std::size_t i=0;i<std::min(dirty.size(),sink->dirty.Entries().size());++i) {
                const auto& d=sink->dirty.Entries()[i]; const auto& e=dirty[i];
                CHECK(d.rect.left==e[0]); CHECK(d.rect.top==e[1]); CHECK(d.rect.right==e[2]); CHECK(d.rect.bottom==e[3]); CHECK(d.flags==static_cast<std::uint32_t>(e[4]));
            }
            ++calls;
        }
        if (test::FailureCount()!=before) { std::cerr<<"raw 그래프 fixture 행: "<<lineNumber<<'\n'; break; }
    }
    CHECK(begins==expectedBegins); CHECK(calls==expectedCalls);
    if (checkingEnabled) std::printf("Graph checking 영역: %d 연산, 참조 진단 %zu회·추가 원문 부모 %zu회\n",calls,diagnosticCalls,parentDiagnosticCalls);
}

// 기존 fixture를 그대로 재생하여 일반 표면/매몰 다리 경로의 회귀를 확인한다.
TEST_CASE(RawGraph_X86_AllocatedSidPostPopAndProjectedPop) {
    ReplayRawGraph(NETSTORM_RAWGRAPH_FIXTURE,4,1536,false);
}

// 삭제의 일반 finder/판본별 경계/분할 정책과 실제 다리·섬 해제/반납을 세 PE에 대조한다.
TEST_CASE(RawGraph_X86_DetachGeneralIslandBridgeUnpopAndRelease) {
    ReplayRawGraph(NETSTORM_GRAPHREMOVE_FIXTURE,6,1158,true);
}

// 같은 위치의 다른 SID/번호를 읽어도 원천 타입·프레임·상태는 실제 x86처럼 유지한다.
TEST_CASE(RawGraph_X86_DetachUsesPositionHeadGraphAndSourceFrame) {
    ReplayRawGraph(NETSTORM_GRAPHLOOKUP_FIXTURE,6,384,true);
}
// 전체 풀을 실제로 순회한 세 PE×두 x87 정밀도의 무효 수집/전체 재구성/소진 할당을 대조한다.
TEST_CASE(RawGraph_X86_GlobalRebuildAndExhaustedAllocation) {
    ReplayRawGraph(NETSTORM_GRAPHREBUILD_FIXTURE,6,288,true,true);
}

// 네 상위 호출 내부의 실제 재구성·이후 flood/감소/지도/통계/표시를 192개 독립 출력에 대조한다.
TEST_CASE(RawGraph_X86_RecoveryInsideAddDetachPopAndPostPop) {
    ReplayRawGraph(NETSTORM_GRAPHRECOVERY_FIXTURE,6,192,true,true,o::GraphRecovery::FullPool);
}

// 명시 projected 사전 계산은 다른 void 표면의 손상 프레임/타입을 실제 Pop 없이 검출한다.
TEST_CASE(RawGraph_RecoveryPreviewRejectsOtherVoidAndOutOfRangeTypeBeforePop) {
    auto types=Types(o::OriginalEdition::Patch1078); types[74].flags1=types[75].flags1=o::TypeFlag1::kSurface;
    std::vector<std::vector<o::FrameCode>> frames(types.size()); frames[74]=frames[75]={{65,80,1,0}};
    o::SidPool pool(o::OriginalEdition::Patch1078,32768,false); o::SquidFactory factory(pool,types);
    const auto root=factory.Create(74,2),other=factory.Create(75,2);
    Node(pool,root,74,{90,90,1,1,0x800,0,65,80,0,4,0,254,0});
    Node(pool,other,75,{50,50,1,1,0x800,0,65,80,99,4,0,254,0});
    o::SquidHash hash; std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells);
    std::array<o::GraphRecord,o::Graph::kTableSize> records{};
    // 모든 레코드를 활성으로 하여 Pop 뒤 Add에 반드시 전역 재구성이 필요하게 만든다.
    for (std::size_t i=0;i<o::Graph::kCount;++i) records[i]={7,1,71};
    o::RawGraph graph(pool,hash,spots,types,frames,records,{},o::GraphRecovery::FullPool);
    o::SquidPostPopState state; state.graphsEnabled=true; o::SquidPostPop post(pool,types,state,&graph); o::SquidPop pop(pool,hash,spots,nullptr,&post);
    // 처음에는 손상 프레임, 다음에는 범위 밖 타입을 전체 순회에서 검출한다.
    for (int scenario=0;scenario<2;++scenario) {
        auto bytes=pool.AllocatedBytes(other); if (scenario) { Put(bytes,36,0); bytes[10]=255; }
        const std::vector<std::uint8_t> saved(pool.Bytes().begin(),pool.Bytes().end()); const auto before=GraphHashes(graph);
        const o::RawGraphPop projected{20,20,1,&types[74]}; // 실제 Pop과 구별하는 무효과 사전 계산의 명시 입력이다.
        CHECK(Throws([&]{graph.ValidatePostPop(root,false,true,&projected);}));
        CHECK(GraphHashes(graph)==before && std::equal(saved.begin(),saved.end(),pool.Bytes().begin()));
        CHECK(hash.Bucket(0,20,20)==0 && state.depth==0 && state.totalCost==0);
        CHECK(std::all_of(spots.begin(),spots.end(),[](auto v){return !v;}));
    }
    pool.AllocatedBytes(other)[10]=75;
    CHECK(pop.Pop(root,types[74],1,1,20,20,0x200)==o::RawPopResult::Registered);
    // 실제 x86 fixture에서도 genus 0·1칸 일반 표면은 1단계 hash에 등록된다.
    CHECK(hash.Bucket(1,20,20)==root.value && pool.Slot(root)[33]==1 && !(pool.Slot(root)[11]&4));
    CHECK(pool.Slot(root)[30]==1 && pool.Slot(other)[30]==3 && pool.Slot(other)[11]==4);
    CHECK(graph.Records()[1].surfaces==1 && graph.Records()[2].surfaces==0 && graph.Records()[2].inUse==1);
}

// 여유 번호 경로는 무관한 raw 프레임을 읽지 않고, 전체 재구성 실패는 쓰기를 남기지 않는다.
TEST_CASE(RawGraph_RebuildRejectsDamageAndFastAllocateDoesNotReadPool) {
    auto types=Types(o::OriginalEdition::Patch1078); types[74].flags1=o::TypeFlag1::kSurface;
    std::vector<std::vector<o::FrameCode>> frames(types.size()); frames[74]={{65,80,1,0}};
    o::SidPool pool(o::OriginalEdition::Patch1078,32768,false); o::SquidFactory factory(pool,types); const auto sid=factory.Create(74,2);
    Node(pool,sid,74,{20,20,1,1,0x800,2,65,80,99,0,0,254,0});
    o::SquidHash hash; hash.Bucket(0,20,20)=sid.value; std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells);
    std::array<o::GraphRecord,o::Graph::kTableSize> records{}; records[0]={31,0,71}; records[1]={0,0,83};
    o::RawGraph graph(pool,hash,spots,types,frames,records);
    const std::vector<std::uint8_t> saved(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(graph.Allocate()==0); CHECK(graph.Records()[0].surfaces==0 && graph.Records()[0].reserved==71);
    const auto before=GraphHashes(graph);
    CHECK(Throws([&]{graph.Rebuild(true);})); CHECK(Throws([&]{graph.Rebuild(false);}));
    CHECK(GraphHashes(graph)==before && std::equal(saved.begin(),saved.end(),pool.Bytes().begin()));
    CHECK(hash.Bucket(0,20,20)==sid.value && std::all_of(spots.begin(),spots.end(),[](auto v){return !v;}));
    // 같은 손상 풀도 전체 251개 소진 시에는 재구성 전에 거부한다.
    for (std::size_t i=0;i<o::Graph::kCount;++i) records[i]={1,1,71};
    o::RawGraph full(pool,hash,spots,types,frames,records); const auto old=GraphHashes(full);
    CHECK(Throws([&]{full.Allocate();})); CHECK(GraphHashes(full)==old && std::equal(saved.begin(),saved.end(),pool.Bytes().begin()));
    // 기존 직접 Flood는 지도에 없는 void 원천도 받는다. 전역 해시 보호가 그 계약을 바꾸지 않는다.
    auto bytes=pool.AllocatedBytes(sid); Put(bytes,36,0); bytes[11]=4; hash.Bucket(0,20,20)=0;
    CHECK(graph.Flood(sid,2)==1); CHECK(bytes[11]==4 && bytes[30]==2);
}

// 조회 머리의 무효/미사용 번호는 원천 프레임 판독보다 먼저 반환하고 손상 입력은 쓰기 전에 실패한다.
TEST_CASE(RawGraph_PositionHeadEarlyReturnAndPreflightPreserveSource) {
    // 두 판본의 서로 다른 graph/frame 폭을 같은 조건에서 확인한다.
    for (auto edition:{o::OriginalEdition::Patch1078,o::OriginalEdition::Cd1072}) {
        auto types=Types(edition); std::vector<std::vector<o::FrameCode>> frames(types.size());
        // 원천과 조회 머리의 타입은 같아도 SID/graph byte는 별개다.
        for (std::size_t type=74;type<=75;++type) {
            types[type].flags1=o::TypeFlag1::kSurface; frames[type]={{65,80,1,0}};
        }
        o::SidPool pool(edition,32768,false); o::SquidFactory factory(pool,types);
        const auto root=factory.Create(74,2),head=factory.Create(75,2);
        Node(pool,root,74,{20,20,1,1,0x800,4,65,80,200,2,0,0,0});
        Node(pool,head,75,{20,20,1,1,0x800,4,65,80,0,2,0,254,0});
        Put(pool.AllocatedBytes(head),4,root.value,2);
        o::SquidHash hash; hash.Bucket(0,20,20)=head.value;
        std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells);
        std::array<o::GraphRecord,o::Graph::kTableSize> records{}; records[0]={3,1,71}; records[1]={4,0,72};
        o::RawGraph graph(pool,hash,spots,types,frames,records); const auto before=GraphHashes(graph);
        const auto offset=edition==o::OriginalEdition::Patch1078 ? 30U : 28U;
        auto lookup=pool.AllocatedBytes(head);
        // invalid와 미사용 번호는 읽을 필요 없는 잘못된 원천 프레임을 허용한다.
        for (auto number:{std::uint8_t{254},std::uint8_t{1}}) {
            lookup[offset]=number; const std::vector<std::uint8_t> saved(pool.Bytes().begin(),pool.Bytes().end());
            graph.ValidateDetach(root); graph.Detach(root);
            CHECK(GraphHashes(graph)==before && std::equal(saved.begin(),saved.end(),pool.Bytes().begin()));
        }
        lookup[offset]=0; CHECK(Throws([&]{graph.Detach(root);}));
        CHECK(GraphHashes(graph)==before && hash.Bucket(0,20,20)==head.value);
        // 새 조회 경로의 범위 밖 번호와 void 머리도 변경 전에 거부한다.
        for (auto state:{std::uint8_t{2},std::uint8_t{4}}) {
            lookup[11]=state; lookup[offset]=state==2 ? 255 : 0;
            const std::vector<std::uint8_t> saved(pool.Bytes().begin(),pool.Bytes().end());
            CHECK(Throws([&]{graph.ValidateDetach(root);})); CHECK(Throws([&]{graph.Detach(root);}));
            CHECK(GraphHashes(graph)==before && std::equal(saved.begin(),saved.end(),pool.Bytes().begin()));
            CHECK(std::all_of(spots.begin(),spots.end(),[](auto value){return value==0;}));
        }
    }
}

// 세 실제 PE와 두 x87 정밀도의 일반 탐색/다리/섬 Pop 결과를 전체 슬롯/메모리와 대조한다.
TEST_CASE(RawGraph_RegionX86_ThreeBinariesAndNormalBridgeIslandPop) {
    ReplayRawGraph(NETSTORM_REGIONGRAPH_FIXTURE,6,1536,true);
}
// 같은 독립 원문1536연산을 실제 checking 경로에도 재생하여 전체 슬롯/표/스택/공간/장부를 유지한다.
TEST_CASE(GraphReferenceChecking_ActualRegionReplaysExistingNativeGeometry) {
    ReplayRawGraph(NETSTORM_REGIONGRAPH_FIXTURE,6,1536,true,false,o::GraphRecovery::Reject,true);
}

// projected 사전 계산은 무효과이며 실제 Pop의 후처리 실패는 이미 쓴 공간/활성화 깊이를 남긴다.
TEST_CASE(RawGraph_ProjectedPreviewAndActualPopKeepDifferentFailureEffects) {
    const auto edition=o::OriginalEdition::Patch1078; auto types=Types(edition); types[74].flags1=o::TypeFlag1::kSurface;
    std::vector<std::vector<o::FrameCode>> frames(types.size()); frames[74]={{65,80,1,0}};
    o::SidPool pool(edition,32768,false); o::SquidFactory factory(pool,types); const auto sid=factory.Create(74,2);
    Node(pool,sid,74,{90,90,1,1,0x800,0,65,80,0,4,0,254,1});
    o::SquidHash hash; std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells); std::array<o::GraphRecord,o::Graph::kTableSize> records{};
    // 정상 251개가 모두 사용 중인 입력은 원본 전역 재구성 경로를 요구한다.
    for (std::size_t i=0;i<o::Graph::kCount;++i) records[i]={1,1,71};
    o::RawGraph graph(pool,hash,spots,types,frames,records); o::SquidPostPopState state; state.graphsEnabled=true;
    o::SquidPostPop post(pool,types,state,&graph); o::SquidPop pop(pool,hash,spots,nullptr,&post);
    const std::vector<std::uint8_t> raw(pool.Bytes().begin(),pool.Bytes().end()); const auto before=GraphHashes(graph);
    for (const auto x:{20.0F,20.25F}) { const o::RawGraphPop projected{x,20,1,&types[74]};CHECK(Throws([&]{graph.ValidatePostPop(sid,false,true,&projected);})); } // 각 사전 계산은 현재 void 객체에 쓰지 않는다.
    CHECK(std::equal(raw.begin(),raw.end(),pool.Bytes().begin())); CHECK(GraphHashes(graph)==before); CHECK(state.depth==0); CHECK(state.totalCost==0);
    CHECK(hash.Bucket(1,20,20)==0); CHECK(std::all_of(spots.begin(),spots.end(),[](auto byte){return byte==0;}));
    CHECK(Throws([&]{pop.Pop(sid,types[74],1,1,20,20);})); //004b02d0/004ac560은 후처리 실패 전에 공간과 state/depth를 쓴다.
    const auto current=pool.Slot(sid);CHECK(current[11]==0 && current[33]==1 && current[40]==0x80 && hash.Bucket(1,20,20)==sid.value && state.depth==1 && state.totalCost==0);
    CHECK(std::bit_cast<float>(static_cast<std::uint32_t>(current[14])|(std::uint32_t(current[15])<<8)|(std::uint32_t(current[16])<<16)|(std::uint32_t(current[17])<<24))==20.0F && GraphHashes(graph)==before);
    const auto failedRaw=std::vector<std::uint8_t>(pool.Bytes().begin(),pool.Bytes().end());CHECK(pop.Pop(sid,types[74],1,1,20.25F,20)==o::RawPopResult::Unchanged && std::equal(failedRaw.begin(),failedRaw.end(),pool.Bytes().begin()) && state.depth==1);
}

// 실제영역실행뒤Add실패도앞선공간/활성화와영역의그래프변경을되돌리지않는다.
TEST_CASE(RawGraph_RegionThenAddFailureRetainsEarlierPopMutation) {
    const auto edition=o::OriginalEdition::Patch1078; auto types=Types(edition);
    types[74].flags1=types[75].flags1=o::TypeFlag1::kSurface; types[74].flags2=8;
    types[74].footX=types[74].footY=3; types[75].footX=3;
    std::vector<std::vector<o::FrameCode>> frames(types.size()); frames[74]=frames[75]={{65,80,1,0}};
    o::SidPool pool(edition,32768,false); o::SquidFactory factory(pool,types);
    const auto root=factory.Create(74,2),candidate=factory.Create(75,2);
    Node(pool,root,74,{90,90,3,3,0x800,8,65,80,0,4,0,254,1});
    Node(pool,candidate,75,{21,20,3,1,0x800,0,65,80,0,0,0,0,1});
    o::SquidHash hash; hash.Bucket(1,21,20)=candidate.value;
    std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells); spots[20*o::kWorldCells+21]=8;
    std::array<o::GraphRecord,o::Graph::kTableSize> records{};
    // 한 후보를 빼도 어느 그래프도 비지 않는 입력이다.
    for (std::size_t i=0;i<o::Graph::kCount;++i) records[i]={2,1,71};
    o::RawGraph graph(pool,hash,spots,types,frames,records); o::SquidPostPopState state; state.graphsEnabled=true;
    o::SquidPostPop post(pool,types,state,&graph); o::SquidPop pop(pool,hash,spots,nullptr,&post);
    const std::vector<std::uint8_t> raw(pool.Bytes().begin(),pool.Bytes().end()),beforeSpots=spots;
    const auto before=GraphHashes(graph); const auto oldHead=hash.Bucket(1,20,20);CHECK(oldHead==candidate.value); //1단계의x20/21은같은2칸버킷이다.
    CHECK(Throws([&]{pop.Pop(root,types[74],1,1,20,20,0x201);}));
    const auto current=pool.Slot(root);CHECK(current[11]==0 && current[33]==1 && current[40]==0x80 && current[4]==oldHead && current[5]==0 && hash.Bucket(1,20,20)==root.value && state.depth==1 && state.totalCost==0);
    auto expectedSpots=beforeSpots;for (int y=18;y<=20;++y) for (int x=18;x<=20;++x) expectedSpots[y*256+x]|=8; // 원문 최초 발자국의 실제 점유 쓰기만 독립 기대값에 반영한다.
    CHECK(spots==expectedSpots && GraphHashes(graph)!=before && pool.Slot(candidate)[30]==254 && hash.Bucket(1,21,20)==root.value); //영역이먼저후보를제거하고같은버킷의root/next체인은보존한다.
    auto expectedRecords=records;expectedRecords[0].surfaces=1;for (std::size_t index=0;index<expectedRecords.size();++index) { const auto actual=graph.Records()[index],expected=expectedRecords[index];CHECK(actual.surfaces==expected.surfaces && actual.inUse==expected.inUse && actual.reserved==expected.reserved); } //전체표에서감소한surface WORD하나만달라야한다.
    const auto offset=static_cast<std::size_t>(pool.Slot(candidate).data()-pool.Bytes().data());auto expectedCandidate=std::vector<std::uint8_t>(raw.begin()+offset,raw.begin()+offset+pool.Slot(candidate).size());expectedCandidate[30]=254;CHECK(std::equal(pool.Slot(candidate).begin(),pool.Slot(candidate).end(),expectedCandidate.begin()));
}

// 프레임/지도 변경은 각 호출에서 다시 읽고 graph byte 외의 raw 필드는 유지한다.
TEST_CASE(RawGraph_RefreshesFramesMapAndRawMembershipBetweenCalls) {
    const auto edition=o::OriginalEdition::Cd1072; auto types=Types(edition); types[74].flags1=types[75].flags1=o::TypeFlag1::kSurface;
    types[74].flags2=types[75].flags2=o::TypeFlag2::kBridge;
    std::vector<std::vector<o::FrameCode>> frames(types.size()); frames[74]={{76,80,1,0},{65,80,2,0}}; frames[75]={{65,80,1,0}};
    o::SidPool pool(edition,32768,false); o::SquidFactory factory(pool,types); const auto a=factory.Create(74,2),b=factory.Create(75,2);
    Node(pool,a,74,{20,20,1,1,0x800,4,76,80,0,0,0,254,0}); Node(pool,b,75,{21,20,1,1,0x800,4,65,80,0,0,0,1,0});
    o::SquidHash hash; hash.Cell(0,20,20)=a.value; hash.Cell(0,21,20)=b.value; std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells);
    std::array<o::GraphRecord,o::Graph::kTableSize> records{}; records[1]={2,1,91}; o::RawGraph graph(pool,hash,spots,types,frames,records);
    graph.Add(a); CHECK(pool.Slot(a)[28]==0); CHECK(graph.Records()[0].surfaces==1);
    pool.AllocatedBytes(a)[34]=1; graph.Add(a); CHECK(pool.Slot(a)[28]==1); CHECK(graph.Records()[1].surfaces==3);
    pool.AllocatedBytes(a)[28]=254; hash.Cell(0,21,20)=0; graph.Add(a); CHECK(pool.Slot(a)[28]==2); CHECK(graph.Records()[2].surfaces==1);
    CHECK(pool.Slot(a)[34]==1); CHECK(pool.Slot(a)[11]==0); CHECK(pool.Slot(b)[28]==1); CHECK(graph.Records()[1].reserved==91);
}

// raw 삭제 계획의 소진/손상/활성 원천 거부는 공간 해제 전에 전체 슬롯/지도/표/스택을 보존한다.
TEST_CASE(RawGraph_DetachPreflightRejectsBeforePoolSpaceOrGraphMutation) {
    const auto edition=o::OriginalEdition::Cd1072; auto types=Types(edition);
    std::vector<std::vector<o::FrameCode>> frames(types.size());
    // 삭제 원천과 두 이웃은 동일한 정상 표면 프레임을 가진다.
    for (int type=74;type<=76;++type) { types[static_cast<std::size_t>(type)].flags1=o::TypeFlag1::kSurface;
        types[static_cast<std::size_t>(type)].flags2=4; frames[static_cast<std::size_t>(type)]={{65,80,1,0}}; }
    o::SidPool pool(edition,32768,false); o::SquidFactory factory(pool,types);
    const auto root=factory.Create(74,2),left=factory.Create(75,2),right=factory.Create(76,2);
    Node(pool,root,74,{20,20,1,1,0x800,4,65,80,0,2,0,0,0});
    Node(pool,left,75,{19,20,1,1,0x800,4,65,80,0,0,0,0,0});
    Node(pool,right,76,{21,20,1,1,0x800,4,65,80,0,0,0,0,0});
    o::SquidHash hash; hash.Bucket(0,20,20)=root.value; hash.Bucket(0,19,20)=left.value; hash.Bucket(0,21,20)=right.value;
    std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells); std::array<o::GraphRecord,o::Graph::kTableSize> records{};
    // 소진 복구는 이 범위 밖이므로 새 번호 확보 전에 실패해야 한다.
    for (std::size_t i=0;i<o::Graph::kCount;++i) records[i]={3,1,71};
    o::RawGraph graph(pool,hash,spots,types,frames,records); const auto before=GraphHashes(graph);
    const std::vector<std::uint8_t> raw(pool.Bytes().begin(),pool.Bytes().end()),oldSpots=spots;
    CHECK(Throws([&]{graph.ValidateDetach(root);})); CHECK(Throws([&]{graph.Detach(root);}));
    CHECK(GraphHashes(graph)==before && spots==oldSpots && std::equal(raw.begin(),raw.end(),pool.Bytes().begin()));
    CHECK(hash.Bucket(0,20,20)==root.value && hash.Bucket(0,19,20)==left.value && hash.Bucket(0,21,20)==right.value);
    pool.AllocatedBytes(root)[11]=0; CHECK(Throws([&]{graph.Detach(root);})); pool.AllocatedBytes(root)[11]=2;
    // 위치 버킷에 다른 좌표의 SID가 들어간 손상 입력은 그래프/공간 변경 전에 거부한다.
    hash.Bucket(0,20,20)=left.value; CHECK(Throws([&]{graph.ValidateDetach(root);})); CHECK(Throws([&]{graph.Detach(root);}));
    CHECK(GraphHashes(graph)==before && spots==oldSpots && std::equal(raw.begin(),raw.end(),pool.Bytes().begin()));
    hash.Bucket(0,20,20)=root.value;
    Put(pool.AllocatedBytes(left),4,left.value,2); CHECK(Throws([&]{graph.Detach(root);}));
    CHECK(GraphHashes(graph)==before && spots==oldSpots);
    // 미사용 원천은 finder 생성 전 반환하므로 이웃의 손상 next를 읽지 않는다.
    auto inactiveRecords=records; inactiveRecords[0].inUse=0;
    o::RawGraph inactive(pool,hash,spots,types,frames,inactiveRecords); const auto inactiveBefore=GraphHashes(inactive);
    inactive.Detach(root); CHECK(GraphHashes(inactive)==inactiveBefore && spots==oldSpots);
}

// 비표면 그림의 소수 좌표는 영역 칸만 절삭하며 현재 슬롯/이웃 칸/사전 검사 무변경을 보존한다.
TEST_CASE(RawGraph_NonSurfaceFractionalRegionPreservesPositionAndNeighbor) {
    const auto edition=o::OriginalEdition::Patch1078;auto types=Types(edition);types[74].flags1=o::TypeFlag1::kSurface;types[75].flags2=8;
    std::vector<std::vector<o::FrameCode>> frames(types.size());frames[74]={{65,80,1,0}};o::SidPool pool(edition,32768,false);o::SquidFactory factory(pool,types);
    const auto image=factory.Create(75,2),inside=factory.Create(74,2),outside=factory.Create(74,2); // 실제 풀에서 서로 다른 세 슬롯만 사용한다.
    Node(pool,image,75,{20,20,1,1,0,8,65,80,0,0,9,254,1});Node(pool,inside,74,{20,20,1,1,2048,0,65,80,0,0,0,1,0});Node(pool,outside,74,{21,20,1,1,2048,0,65,80,0,0,0,2,0});
    Put(pool.AllocatedBytes(image),14,std::bit_cast<std::uint32_t>(20.75F));Put(pool.AllocatedBytes(image),18,std::bit_cast<std::uint32_t>(20.999F));
    o::SquidHash hash;hash.Cell(0,20,20)=inside.value;hash.Cell(0,21,20)=outside.value;std::vector<std::uint8_t> spots(65536);spots[20*256+20]=spots[20*256+21]=8;
    std::array<o::GraphRecord,o::Graph::kTableSize> records{};records[1].surfaces=records[1].inUse=records[2].surfaces=records[2].inUse=1;o::RawGraph graph(pool,hash,spots,types,frames,records);
    const auto before=GraphHashes(graph);const std::vector<std::uint8_t> source(pool.Slot(image).begin(),pool.Slot(image).end());const o::RawGraphPop projected{20.75F,20.999F,1,&types[75]}; // Pop 이전의 실제 예정 위치와 비표면 타입이다.
    graph.ValidatePostPop(image,true,false,&projected);CHECK(GraphHashes(graph)==before && pool.Slot(inside)[30]==1 && pool.Slot(outside)[30]==2);
    graph.InvalidateRegion(image);CHECK(pool.Slot(inside)[30]==254 && !graph.Records()[1].inUse && pool.Slot(outside)[30]==2 && graph.Records()[2].surfaces==1);
    CHECK(std::equal(source.begin(),source.end(),pool.Slot(image).begin()));
}
// 서로 다른 풀/지도, 손상된 후보와 영역 체인 순환은 결과를 쓰기 전에 거부한다.
TEST_CASE(RawGraph_CorruptCandidatesAndMismatchedConnectionsRejectBeforeMutation) {
    const auto edition=o::OriginalEdition::Patch1078; auto types=Types(edition); types[74].flags1=o::TypeFlag1::kSurface;
    std::vector<std::vector<o::FrameCode>> frames(types.size()); frames[74]={{65,80,1,0}};
    o::SidPool pool(edition,32768,false),other(edition,32768,false); o::SquidFactory factory(pool,types); const auto sid=factory.Create(74,2);
    Node(pool,sid,74,{20,20,1,1,0x800,0,65,80,0,0,0,254,1}); o::SquidHash hash,otherHash;
    std::vector<std::uint8_t> spots(o::kWorldCells*o::kWorldCells),otherSpots(spots.size()); o::RawGraph graph(pool,hash,spots,types,frames);
    o::SquidPostPopState state; state.graphsEnabled=true; o::SquidPostPop post(pool,types,state,&graph);
    CHECK(Throws([&]{o::SquidPostPop bad(other,types,state,&graph);}));
    CHECK(Throws([&]{o::SquidPop bad(pool,otherHash,spots,nullptr,&post);})); CHECK(Throws([&]{o::SquidPop bad(pool,hash,otherSpots,nullptr,&post);}));
    const auto before=GraphHashes(graph); const std::vector<std::uint8_t> raw(pool.Bytes().begin(),pool.Bytes().end());
    hash.Cell(0,21,20)=30000; CHECK(Throws([&]{post.Activate(sid,1);})); CHECK(state.depth==0); CHECK(GraphHashes(graph)==before);
    CHECK(std::equal(raw.begin(),raw.end(),pool.Bytes().begin()));
    hash.Cell(0,21,20)=0; pool.AllocatedBytes(sid)[36]=99; CHECK(Throws([&]{graph.Add(sid);})); CHECK(GraphHashes(graph)==before);
    pool.AllocatedBytes(sid)[36]=0; types[74].flags2=8;
    CHECK(Throws([&]{o::SquidPostPop mismatch(pool,types,state,&graph);}));
    o::RawGraph regionGraph(pool,hash,spots,types,frames); o::SquidPostPop region(pool,types,state,&regionGraph);
    hash.Bucket(1,20,20)=sid.value; Put(pool.AllocatedBytes(sid),4,sid.value,2);
    CHECK(Throws([&]{region.Activate(sid,1);})); CHECK(state.depth==0); CHECK(pool.Slot(sid)[30]==254);
    Put(pool.AllocatedBytes(sid),4,0,2); region.Activate(sid,1);
    CHECK(state.depth==0); CHECK(pool.Slot(sid)[30]==0); CHECK(regionGraph.Records()[0].surfaces==1);
}

// 대여 실행기는 같은 물리에 쓰고 명시 records/stack snapshot 생성자는 계속 독립 사본을 소유한다.
TEST_CASE(RawGraph_SharedStorageAndExplicitSnapshotHaveSeparateOwnership) {
    const auto edition=o::OriginalEdition::Patch1078;auto types=Types(edition);std::vector<std::vector<o::FrameCode>> frames(types.size()); // 공간 계산 없는 Allocate의 현재 입력이다.
    o::SidPool pool(edition,32768,false);o::SquidHash hash;std::vector<std::uint8_t> spots(65536);o::RawGraphStorage shared; // 실행기보다 오래 사는 두 실제 배열이다.
    for (std::size_t index=0;index<shared.records.size();++index) shared.records[index]={3,0,static_cast<std::int16_t>(0x1200+index)}; // 생성자가 sentinel도 고치지 않는지 비영 입력으로 확인한다.
    for (std::size_t index=0;index<shared.stack.size();++index) shared.stack[index]=0x70000000U+static_cast<std::uint32_t>(index); // 전체 stack을 서로 다른 값으로 채운다.
    const auto initial=SharedGraphBytes(shared);o::RawGraph borrowed(pool,hash,spots,types,frames,shared); // 공유 생성자에는 초기화 효과가 없다.
    CHECK(SharedGraphBytes(shared)==initial && borrowed.Records().data()==shared.records.data() && borrowed.FloodStack().data()==shared.stack.data());
    o::RawGraph snapshot(pool,hash,spots,types,frames,shared.records,shared.stack);const auto snapshotBefore=GraphHashes(snapshot); // 기존 snapshot 계약을 같은 입력으로 유지한다.
    CHECK(snapshot.Records().data()!=shared.records.data() && snapshot.FloodStack().data()!=shared.stack.data());
    shared.records[0].inUse=1;CHECK(borrowed.Records()[0].inUse==1 && snapshot.Records()[0].inUse==0);
    CHECK(borrowed.Allocate()==1 && shared.records[1].surfaces==0 && shared.records[1].inUse==1 && shared.records[1].reserved==0x1201);
    CHECK(GraphHashes(snapshot)==snapshotBefore);const auto afterBorrowed=SharedGraphBytes(shared);CHECK(snapshot.Allocate()==0 && SharedGraphBytes(shared)==afterBorrowed);
}

// PostDestroy의 임시 next가 독립 사본이어야 Validate 성공/후반 체인 실패 모두 실제 장기 표에 쓰지 않는다.
TEST_CASE(RawGraph_SharedPostDestroyValidationKeepsCloneAndCommitSeparate) {
    const auto edition=o::OriginalEdition::Patch1078;auto types=Types(edition);types[74].flags1=o::TypeFlag1::kSurface; // 비표면 원천과 같은 칸의 실제 표면 둘을 사용한다.
    std::vector<std::vector<o::FrameCode>> frames(types.size());frames[74]={{65,80,1,0}};o::SidPool pool(edition,32768,false);o::SquidFactory factory(pool,types);
    const auto source=factory.Create(75,2),first=factory.Create(74,2),second=factory.Create(74,2); // 원천은 finder에 등록하지 않고 표면 체인만 실제 해시에 둔다.
    Node(pool,source,75,{20,20,1,1,0,0,65,80,0,0,9,254,0});Node(pool,first,74,{20,20,1,1,2048,0,65,80,0,0,0,254,0},second.value);Node(pool,second,74,{20,20,1,1,2048,0,65,80,0,0,0,254,0});
    o::SquidHash hash;hash.Cell(0,20,20)=first.value;std::vector<std::uint8_t> spots(65536);o::RawGraphStorage shared;o::ResetRawGraphTable(shared); // 초기 reset은 실제 작은 본문을 명시 호출한다.
    shared.records[252]={7,8,0x4567};shared.records[1].reserved=0x1234;shared.stack.back()=0xa1b2c3d4U;o::RawGraph graph(pool,hash,spots,types,frames,shared);
    const auto original=SharedGraphBytes(shared);const auto raw=std::vector<std::uint8_t>(pool.Bytes().begin(),pool.Bytes().end());const auto oldSpots=spots; // 계획 전 실제 모든 저장소다.
    graph.ValidatePostDestroy(source);CHECK(SharedGraphBytes(shared)==original && std::equal(raw.begin(),raw.end(),pool.Bytes().begin()) && spots==oldSpots && hash.Cell(0,20,20)==first.value);
    Put(pool.AllocatedBytes(second),4,second.value,2);const auto cyclicRaw=std::vector<std::uint8_t>(pool.Bytes().begin(),pool.Bytes().end()); // 첫 Add 뒤 다음 finder 방문에서 실패할 실제 체인이다.
    CHECK(Throws([&] { graph.ValidatePostDestroy(source); }) && Throws([&] { graph.PostDestroy(source); }));
    CHECK(SharedGraphBytes(shared)==original && std::equal(cyclicRaw.begin(),cyclicRaw.end(),pool.Bytes().begin()) && spots==oldSpots && hash.Cell(0,20,20)==first.value);
    Put(pool.AllocatedBytes(second),4,0,2);auto expectedPool=pool;o::RawGraph expected(expectedPool,hash,spots,types,frames,shared.records,shared.stack); // 기존 독립 생성자가 같은 계산의 대조 사본이다.
    expected.PostDestroy(source);graph.PostDestroy(source);CHECK(GraphHashes(graph)==GraphHashes(expected) && std::equal(expectedPool.Bytes().begin(),expectedPool.Bytes().end(),pool.Bytes().begin()));
    CHECK(SharedGraphBytes(shared)!=original && graph.Records().data()==shared.records.data() && graph.FloodStack().data()==shared.stack.data());
}
