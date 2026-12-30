// 창 없이 실제 두 PE의 생성/Take/가상 초기화 결과와 생성자 표를 대조한다.
#include "TestSupport.h"
#include "o/SquidFactory.h"
#include "o/SquidUnpop.h" // void Take도 같은 실제 공간 해제 부모를 호출한다.
#include <algorithm>
#include <fstream>
#include <memory>
#include <sstream>
#include <set>
#include <stdexcept>

using namespace netstorm::o;
// 이 파일 안에서만 쓰는 도우미다: Fields, Adler, PutVtable 등.
namespace {
// 저장된 TSV의 입력/기대값 열을 읽는다.
std::vector<std::string> Fields(const std::string& line) {
    std::vector<std::string> result; std::istringstream stream(line); std::string field;
    // 각 열을 순서대로 분리한다.
    while (std::getline(stream,field,'\t')) result.push_back(field);
    return result;
}
// 풀 전체의 Adler-32다. 대상 슬롯은 별도로 모든 바이트를 직접 비교한다.
std::uint32_t Adler(std::span<const std::uint8_t> bytes) {
    // Adler의 소수와 블록 경계다.
    constexpr std::uint64_t prime=65521; std::uint64_t a=1,b=0; std::size_t block=0;
    // 중간값 넘침을 피하도록 4096바이트씩 나머지를 취한다.
    for (const auto byte:bytes) { a+=byte; b+=a; if (++block==4096) { a%=prime; b%=prime; block=0; } }
    return static_cast<std::uint32_t>(((b%prime)<<16)|(a%prime));
}
// raw vtable 기록값을 little endian으로 쓴다. 호스트 함수 주소로 사용하지 않는다.
void PutVtable(std::span<std::uint8_t> bytes,std::uint32_t value) {
    // 포인터의 네 바이트를 직접 놓는다.
    for (std::size_t i=0;i<4;++i) bytes[i]=static_cast<std::uint8_t>(value>>(i*8));
}
// 보호 경로의 실패가 예외로 보고되는지만 관찰한다.
template<class F> bool Throws(F&& operation) {
    try { operation(); } catch (const std::exception&) { return true; } return false;
}
// 판본과 일치하는 생성자 표를 최소 타입 입력에 연결한다.
std::vector<RiftTypeRecord> Types(OriginalEdition edition) {
    std::vector<RiftTypeRecord> types(edition==OriginalEdition::Patch1078 ? 188 : 171);
    // 모든 타입 번호의 실제 생성자 메타데이터를 채운다.
    for (std::size_t i=0;i<types.size();++i) types[i].constructorAddress=TypeConstructorAddress(edition,i);
    return types;
}
}

// 전체 생성자 주소 표는 제한된 원본 대입 구간과 모든 타입 번호에서 같다.
TEST_CASE(TypeConstructors_X86Table_MatchesBothEditions) {
    std::ifstream input(NETSTORM_CONSTRUCTOR_FIXTURE); CHECK(static_cast<bool>(input));
    std::string line; int rows=0,patch=0,cd=0;
    // 0 값도 생략하지 않고 base fallback 번호를 대조한다.
    while (std::getline(input,line)) {
        if (line.empty() || line[0]=='#') continue;
        const auto row=Fields(line); CHECK(row.size()==3);
        const auto edition=row[0]=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072;
        const auto address=TypeConstructorAddress(edition,std::stoul(row[1]));
        CHECK(address==std::stoul(row[2])); ++rows;
        if (address) { if (edition==OriginalEdition::Patch1078) ++patch; else ++cd; }
    }
    CHECK(rows==359 && patch==122 && cd==105);
    CHECK(Throws([] { TypeConstructorAddress(OriginalEdition::Cd1072,171); }));
}

// 이 파일 안에서만 쓰는 도우미다: Replay.
namespace {
// 대상 raw 슬롯은 hex의 모든 바이트, 풀은 카운터/목록/Adler를 기계어 기대값과 대조한다.
void Replay(const char* path,int expectedBegins,int expectedRows) {
    std::ifstream input(path); CHECK(static_cast<bool>(input));
    std::unique_ptr<SidPool> pool; std::unique_ptr<SquidFactory> factory;
    std::unique_ptr<SquidHash> hash;std::vector<std::uint8_t> spots;std::unique_ptr<SquidUnpop> unpop; // fixture는 같은 풀의 실제 공간을 빌리며 void 조기 반환으로 해시/spot을 보존한다.
    std::vector<RiftTypeRecord> types; std::string line; bool weak=false; int rows=0,begins=0;
    // Type/Fill/Abstract는 합성 입력이며 원본 명령 호출 수에는 넣지 않는다.
    while (std::getline(input,line)) {
        if (!line.empty() && line.back()=='\r') line.pop_back();
        if (line.empty() || line[0]=='#') continue;
        const auto row=Fields(line);
        if (row[0]=="Begin") {
            CHECK(row.size()==5); const auto edition=row[1]=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072;
            pool=std::make_unique<SidPool>(edition,static_cast<std::uint32_t>(std::stoul(row[2])),row[3]=="1");
            types=Types(edition); weak=row[4]=="1";hash=std::make_unique<SquidHash>();spots.assign(65536,0);unpop=std::make_unique<SquidUnpop>(*pool,*hash,spots);factory=std::make_unique<SquidFactory>(*pool,types,weak,unpop.get()); ++begins;
        } else if (row[0]=="Type") {
            CHECK(row.size()==7); auto& type=types.at(std::stoul(row[1]));
            type.flags1=static_cast<std::uint32_t>(std::stoul(row[2])); type.flags2=static_cast<std::uint32_t>(std::stoul(row[3]));
            type.maxHitPoints=static_cast<std::int32_t>(std::stol(row[4])); type.zOrder=static_cast<std::int32_t>(std::stol(row[5]));
            type.constructorAddress=static_cast<std::uint32_t>(std::stoul(row[6]));
            factory=std::make_unique<SquidFactory>(*pool,types,weak,unpop.get());
        } else if (row[0]=="Fill") {
            CHECK(row.size()==6); auto bytes=pool->AllocatedBytes(Sid{static_cast<std::uint16_t>(std::stoul(row[1]))});
            const auto seed=std::stoul(row[2]);
            // Python에 기록한 입력 바이트만 복사하고 기대값을 계산하지 않는다.
            for (std::size_t i=0;i<bytes.size();++i) bytes[i]=static_cast<std::uint8_t>(seed+i*37);
            bytes[11]=static_cast<std::uint8_t>(std::stoul(row[3])); bytes[10]=static_cast<std::uint8_t>(std::stoul(row[4]));
            PutVtable(bytes,static_cast<std::uint32_t>(std::stoul(row[5])));
        } else if (row[0]=="Abstract") {
            CHECK(row.size()==3); auto bytes=pool->AllocatedBytes(Sid{static_cast<std::uint16_t>(std::stoul(row[1]))});
            bytes[pool->Edition()==OriginalEdition::Patch1078 ? 40 : 35]=static_cast<std::uint8_t>(std::stoul(row[2]));
        } else {
            CHECK(row.size()==13); const auto type=static_cast<std::uint32_t>(std::stoul(row[2]));
            const auto arg=static_cast<std::uint32_t>(std::stoul(row[3])); Sid result{static_cast<std::uint16_t>(arg)};
            if (row[1]=="Create") result=factory->Create(type,arg);
            else if (row[1]=="Construct") result=factory->Construct(type,result);
            else if (row[1]=="Take") result=factory->Take(type,result);
            else if (row[1]=="PostCreate") factory->PostCreate(result);
            else if (row[1]=="PostTake") factory->PostTake(result);
            else throw std::runtime_error("생성 fixture 명령 오류");
            const std::array<std::uint32_t,8> actual{result.value,pool->FreeCount(),pool->PredictableCursor(),
                pool->FirstFree(true).value,pool->Tail(true).value,pool->FirstFree(false).value,pool->Tail(false).value,Adler(pool->Bytes())};
            // 반환 번호와 기존 목록/카운터를 각 열에 대조한다.
            for (std::size_t i=0;i<actual.size();++i) CHECK(actual[i]==std::stoul(row[i+4]));
            const auto bytes=pool->Slot(result); CHECK(row[12].size()==bytes.size()*2);
            // vtable·상태·owner·HP·깊이뿐 아니라 보존해야 할 모든 raw 바이트를 직접 비교한다.
            for (std::size_t i=0;i<bytes.size();++i) CHECK(bytes[i]==std::stoul(row[12].substr(i*2,2),nullptr,16));
            ++rows;
        }
    }
    CHECK(begins==expectedBegins); CHECK(rows==expectedRows);
}
}

// 기존 base 생성/초기화 검증 범위와 고정된 원본 기대값을 보존한다.
TEST_CASE(SquidFactory_X86Fixture_ReplaysBaseCreationAndVoidTake) {
    Replay(NETSTORM_CREATION_FIXTURE,4,964);
}

// 모든 지원 파생 주소와 각 타입 바인딩은 서버/클라이언트·mana 옵션 양쪽에서 실제 원본과 같다.
TEST_CASE(SquidFactory_X86Fixture_ReplaysDerivedConstructorsAndVoidTake) {
    Replay(NETSTORM_DERIVED_FIXTURE,8,6028);
}

// 진단 장치 누락은 할당 전, 범위/미복원 생성자 오류는 원문 할당 뒤에 보고한다.
TEST_CASE(SquidFactory_CreateGuards_PreserveEffectsAtSelectedBoundary) {
    SidPool pool(OriginalEdition::Patch1078,32768,false); auto types=Types(pool.Edition());
    SquidFactory factory(pool,types); const auto before=std::vector(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(Throws([&] { factory.Create(162,2); }));
    CHECK(Throws([&] { factory.Create(74,0); }));
    CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
    CHECK(pool.FreeCount()==32763 && pool.PredictableCursor()==1);
    CHECK(factory.Create(1,2).value==5); // Form의 빈+28에 자산용 진단/HP를 추가하지 않는다.
    CHECK(Throws([&] { factory.Create(188,2); }));CHECK(Throws([&] { factory.Create(153,2); }));
    CHECK(pool.FreeCount()==32760 && pool.Slot(Sid{6})[11]==4 && pool.Slot(Sid{7})[11]==4);
}

// 실제 해제/진단 장치 없는 경계는 변경 전에 실패한다. 정상 Take는 같은 공간 장치를 요구하며 카운터를 조정하지 않는다.
TEST_CASE(SquidFactory_TakeGuards_PreservePayloadAndPoolAccounting) {
    SidPool pool(OriginalEdition::Cd1072,32768); auto types=Types(pool.Edition()); SquidFactory factory(pool,types);
    const auto sid=factory.Create(74); const auto free=pool.FreeCount();
    auto bytes=pool.AllocatedBytes(sid); bytes[11]=0;
    auto before=std::vector(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(Throws([&] { factory.Take(74,sid); })); CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
    bytes[11]=4; before=std::vector(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(Throws([&] { factory.Take(80,sid); })); CHECK(Throws([&] { factory.Take(74,Sid{5999}); }));
    CHECK(Throws([&] { factory.Take(74,Sid{32768}); })); CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
    PutVtable(bytes,123); before=std::vector(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(Throws([&] { factory.Take(74,sid); })); CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
    PutVtable(bytes,0x5058d8); bytes[11]=12; before=std::vector(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(Throws([&] { factory.Take(74,sid); })); CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
    SquidHash hash;std::vector<std::uint8_t> spots(65536);SquidUnpop unpop(pool,hash,spots);SquidFactory connected(pool,types,false,&unpop); // CD도 void 객체의 실제 가상 해제에 진입하므로 같은 물리 장치를 연결한다.
    bytes[11]=6; bytes[26]=0xa1; bytes[27]=0xb2; bytes[32]=9;
    CHECK(connected.Take(74,sid)==sid && bytes[11]==4 && bytes[26]==0xa1 && bytes[27]==0xb2 && bytes[32]==9);
    CHECK(pool.FreeCount()==free && pool.FirstFree(false).value==6001);
    CHECK(connected.Take(74,Sid{14000}).value==14000); CHECK(pool.FreeCount()==free);
}

// .type의 HP/깊이 읽기와 실제 constructor=0 선택이 새 SID 초기화에 연결되는지 검사한다.
TEST_CASE(SquidFactory_TypeLoader_ConnectsHpDepthAndConstructorMetadata) {
    // 두 판본의 HP 저장 폭 차이도 실제 타입 로더를 통과한 입력에서 확인한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        const auto order=TypeLoadOrder(edition); std::vector<RiftTypeDefinition> definitions; definitions.reserve(order.size());
        std::vector<RiftTypeSource> sources;
        // base 74에는 상수 이름+오프셋, base 80에는 숫자 깊이를 넣는다.
        for (std::size_t i=0;i<order.size();++i) {
            const auto body=i==4 ? "{ maxHitPoints=65536; zorder=\"zoBRIDGE_CONNECTOR - 3\"; }" :
                (i==10 ? "{ zorder=511; }" : "{}");
            definitions.push_back(RiftTypeDefinition::Parse("typename "+std::string(order[i])+" "+body+" A00:default:\"a.gif\"#0;"));
        }
        // 소유 배열을 완성한 뒤 정의 주소를 연결한다.
        for (std::size_t i=0;i<order.size();++i) sources.push_back({order[i],&definitions[i]});
        const RiftTypeTable table(edition,sources); CHECK(table.Types()[74].maxHitPoints==65536 && table.Types()[74].zOrder==-13);
        CHECK(table.Types()[80].zOrder==511 && table.Types()[82].constructorAddress!=0 && table.Types()[74].constructorAddress==0);
        SidPool pool(edition,32768); SquidFactory factory(pool,table.Types()); const auto sid=factory.Create(74);
        const auto bytes=pool.Slot(sid); const bool patch=edition==OriginalEdition::Patch1078;
        CHECK(bytes[patch ? 35 : 33]==243 && bytes[26]==0 && bytes[27]==0);
        CHECK(bytes[28]==(patch ? 1 : 0)); CHECK(factory.Create(82).value==sid.value+1);
    }
}

// 독립Construct/Take의 기존 경계와 Create의 원문 선행 할당 효과를 구별한다.
TEST_CASE(SquidFactory_DerivedGuards_CreateAllocatesBeforeMissingConstructor) {
    // CD null 생성자 둘과 패치의 공유 null 생성자를 각각 타입 번호로 확인한다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        SidPool pool(edition,32768); auto types=Types(edition);
        types[82].constructorAddress=0x12345678; SquidFactory factory(pool,types);
        const auto sid=factory.Create(74); const auto before=std::vector(pool.Bytes().begin(),pool.Bytes().end());
        const auto free=pool.FreeCount(); const auto cursor=pool.PredictableCursor();
        // 잘못된 생성자로 갈 모든 진입 경로에서 변경 전 거부를 확인한다.
        for (const auto type:{82U,153U,159U,169U}) {
            CHECK(Throws([&] { factory.Construct(type,sid); }));
            CHECK(Throws([&] { factory.Take(type,sid); }));
        }
        CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
        CHECK(pool.FreeCount()==free && pool.PredictableCursor()==cursor);
        for (const auto type:{82U,153U,159U,169U}) { // 미지원/void 반환/미연결 진단은 Allocate를 되돌리지 않는다.
            const auto previous=pool.FreeCount();CHECK(Throws([&] { factory.Create(type); }));CHECK(pool.FreeCount()==previous-1);
        }
    }
}

// anim의 생성자가 HP를 지우는 것과 공통 postTake가 HP를 보존하는 것을 구별한다.
TEST_CASE(SquidFactory_AnimTake_UsesEditionHpWidthAndReturnsToSidPool) {
    // CD는 HP 뒤의 두 바이트를 보존하며 패치는 네 바이트를 지운다.
    for (const auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        SidPool pool(edition,32768); auto types=Types(edition);SquidHash hash;std::vector<std::uint8_t> spots(65536);SquidUnpop unpop(pool,hash,spots);SquidFactory factory(pool,types,false,&unpop); // 양판본 같은 물리 장치로 void 수신 계약을 유지한다.
        const auto sid=factory.Create(161); auto bytes=pool.AllocatedBytes(sid);
        bytes[26]=1; bytes[27]=2; bytes[28]=3; bytes[29]=4;
        const auto ownerOffset=edition==OriginalEdition::Patch1078 ? 34U : 32U;
        bytes[ownerOffset]=9; factory.PostTake(sid);
        CHECK(bytes[26]==1 && bytes[27]==2 && bytes[28]==3 && bytes[29]==4);
        CHECK(factory.Take(161,sid)==sid); CHECK(bytes[26]==0 && bytes[27]==0 && bytes[ownerOffset]==9);
        CHECK(bytes[28]==(edition==OriginalEdition::Patch1078 ? 0 : 3));
        CHECK(bytes[29]==(edition==OriginalEdition::Patch1078 ? 0 : 4));
        const auto free=pool.FreeCount(); pool.Release(sid);
        CHECK(pool.FreeCount()==free+1 && (pool.Slot(sid)[11]&1)!=0);
    }
}

// 독립 생성자 호출은 기존 type/상태/HP/깊이를 초기화하지 않으며 잘못된 슬롯도 쓰지 않는다.
TEST_CASE(SquidFactory_Construct_PreservesCallerFieldsAndGuardsSlotState) {
    SidPool pool(OriginalEdition::Patch1078,32768); auto types=Types(pool.Edition());
    types[82].flags1=TypeFlag1::kHasHitPoints; types[82].maxHitPoints=999; types[82].zOrder=5;
    SquidFactory factory(pool,types); const auto sid=factory.Create(82); auto bytes=pool.AllocatedBytes(sid);
    bytes[10]=0; bytes[26]=7; bytes[35]=77; bytes[34]=9;
    const auto before=std::vector(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(factory.Construct(82,sid)==sid); CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
    CHECK(Throws([&] { factory.Construct(82,Sid{0}); }));
    CHECK(Throws([&] { factory.Construct(82,Sid{32768}); }));
    CHECK(Throws([&] { factory.Construct(82,Sid{15001}); }));
    CHECK(std::equal(before.begin(),before.end(),pool.Bytes().begin()));
    bytes[11]|=8; const auto contained=std::vector(pool.Bytes().begin(),pool.Bytes().end());
    CHECK(Throws([&] { factory.Construct(82,sid); }));
    CHECK(std::equal(contained.begin(),contained.end(),pool.Bytes().begin()));
}

// 실제 생성자 자료 전체에서 현재 가상 표 지원을 확인하고 미복원 조회를 변경 없이 거부한다.
TEST_CASE(FortObjectSaveFactory_ConstructedVtableCoverage) {
    const auto edition=OriginalEdition::Patch1078;auto types=Types(edition);SidPool pool(edition,32768);SquidFactory factory(pool,types);std::set<std::uint32_t> tables;
    for (std::size_t kind=70;kind<types.size();++kind) { // 실제 등록된 자산 생성자만 조회하며 assert/null 생성자는 지원되지 않는다.
        try { const auto table=factory.ConstructorVtable(types[kind]);CHECK(SquidFactory::SupportsConstructedVtable(edition,table));tables.insert(table); } catch (const std::logic_error&) { CHECK(types[kind].constructorAddress!=0); }
    }
    CHECK(tables.size()==83 && !SquidFactory::SupportsConstructedVtable(edition,0));const auto before=Adler(pool.Bytes());RiftTypeRecord unknown;unknown.constructorAddress=0xffffffffU;CHECK(Throws([&] { factory.ConstructorVtable(unknown); }));CHECK(Adler(pool.Bytes())==before);
}
