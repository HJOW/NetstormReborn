#include "o/RawGameAuxState.h"
// 실제 PATCH의 후보/생성/Player부모 출력과 같은 raw 입력의 전체 결과/효과 순서를 대조한다.
#include "ConstructionSupport.h"
#include "o/RawLocalGeyser.h"
#include <fstream>
#include <sstream>
#include <utility>

using namespace netstorm::o;
using namespace netstorm::test::construction;
// 이 파일 안에서만 쓰는 도우미다: GeyserEnvironment.
namespace {
constexpr std::uint32_t kLocalGeyserCases=221,kLocalPoolCapacity=32768; // 기존220입력과추가공유자원1입력및실제서버/예측영역검사용량이다.
// fixture의 원본 사각형 입력만 제공하며 성공 좌표를 계산하지 않는다.
FortRandomRectangle GeyserRectangle(std::uint32_t profile) {
    constexpr std::array<FortRandomRectangle,5> areas{{{16,24,48,56},{16.25F,24.5F,48.75F,56.25F},{16,24,16.5F,24.5F},{16,24,15,23},{0,0,2,2}}}; // 독립 실행기에 넘긴 같은 명시 사각형이다.
    return areas.at(profile);
}
// 모든 현재 최근목록 칸을 native와 같은 문자열로 기록한다.
std::string GeyserRecent(const SquidPostPopList& recent) {
    std::string result;
    // count밖 stale항목도 보존했는지 확인한다.
    for (const auto value:recent.entries) { if (!result.empty()) result+=',';result+=std::to_string(value); }return result;
}
// 실행기의9Player flags/region 입력을 실제 원문 표에 기록한다.
void GeyserPlayers(std::span<std::uint8_t> players,std::uint32_t profile) {
    std::array<std::uint32_t,9> flags{},regions{};regions.fill(127); // 비활성/지역없음의 명시 기본 입력이다.
    if (profile==1) { flags[1]=2;regions[1]=1; }
    else if (profile==2) { flags[1]=2;regions[1]=1;flags[2]=32;regions[2]=2; }
    else if (profile==3) { flags[4]=34;regions[4]=4;flags[5]=2;regions[5]=5; }
    else if (profile==4) { flags={0,1,2,32,34,0,0,2,32};regions={127,1,127,3,4,5,127,7,8}; }
    // 같은 원본9기록의 각 BYTE/DWORD만 쓴다.
    for (std::size_t owner=0;owner<9;++owner) { Put(players,owner*0xb4+0x50,flags[owner],1);Put(players,owner*0xb4+0x78,regions[owner]); }
}
// 실제 생성/공간/설정 경계만 관찰한다. 난수/후보/반복/최근/pool의 기대값을 재계산하지 않는다.
struct GeyserEnvironment {
    LocalGeyserState& state; // 실제 모듈과 같은 현재 pool/수량/타입 전역이다.
    SquidPostPopList& recent; // 같은 최근5목록의 mutable 입력이다.
    std::span<std::uint8_t> players; // 같은 raw9Player 기록이다.
    std::span<RiftTypeRecord> types; // 실제 Pop 뒤 cost변경 입력을 적용할 같은 타입표다.
    std::int32_t* sharedPool{}; // 연결검사는같은SquidReward전역주소를공급하며미연결검사는기존값형입력이다.
    std::uint32_t predictable{},mutation{},created{}; // 명시 설정/외부효과/생성SID 순번이다.
    double time{}; // 실제 PE TimeSeed에 넘긴 같은 벽시각이다.
    std::string trace; // 실제 외부 효과 순서다.
    // 원본 fixture와 같은 한 항목의 외부 효과를 기록한다.
    void Add(std::string value) { if (!trace.empty()) trace+='|';trace+=std::move(value); }
    // 외부삭제/Pop효과가실제로변경하는단일현재자원저장소다.
    std::int32_t& Pool() const { return sharedPool ? *sharedPool : state.resourcePool; }
    // 실제 함수에 해당하는 명시 장치/공간 하위만 공급한다.
    LocalGeyserHooks Hooks() {
        LocalGeyserHooks hooks;
        hooks.configInt=[this](std::string_view key,std::int32_t fallback) { CHECK(key=="predictableGeysers");CHECK(fallback==1);Add("Config");return static_cast<std::int32_t>(predictable); };
        hooks.wallSeconds=[this] { Add("Time");return time; };
        hooks.playerBounds=[this](std::uint32_t owner) {
            Add("Bounds:"+std::to_string(owner));
            if (mutation==2 && owner==1) { state.firstPlayerQuantity=1;Put(players,2*0xb4+0x50,32,1);Put(players,2*0xb4+0x78,2); }
            const auto origin=static_cast<float>(owner*16); // native에 직접 입력한 같은 Player별 사각형이다.
            return FortRandomRectangle{origin,origin,origin+32,origin+32};
        };
        hooks.negativeQuantity=[this] { Add("Assert"); };
        hooks.destroy=[this](Sid sid,std::uint32_t flags) { CHECK(sid.value==9);if (mutation==3) Pool()=12000;Add("Destroy:"+std::to_string(sid.value)+":"+std::to_string(flags)); };
        hooks.confirm=[this](const ConstructionConfirmRequest& request) {
            const std::array<std::uint32_t,10> values{request.type,Bits(request.x),Bits(request.y),request.player,request.argument,request.direction,request.flags,request.timeLow,request.timeHigh,request.quality}; // 실제 원본10인자 비트다.
            std::string text="Confirm:";
            // 요청 인자를 원본 순서로 기록하며 임의 지형을 생성하지 않는다.
            for (std::size_t i=0;i<values.size();++i) { if (i) text+=',';text+=std::to_string(values[i]); }Add(std::move(text));
        };
        hooks.create=[this](std::uint32_t type,std::uint32_t flags) {
            const auto sid=static_cast<std::uint16_t>(50+created++); // 원본 관찰 경계가 공급한 같은 명시 factory 반환이다.
            Add("Create:"+std::to_string(type)+":"+std::to_string(flags)+":"+std::to_string(sid));return Sid{sid};
        };
        hooks.pop=[this](Sid sid,float x,float y,std::uint32_t flags) {
            Add("Pop:"+std::to_string(sid.value)+":"+std::to_string(Bits(x))+":"+std::to_string(Bits(y))+":"+std::to_string(flags));
            if (mutation==1) { Pool()=16777217;types[122].cost=4000;recent.count=4; }
            else if (mutation==3) Pool()+=1000;
        };return hooks;
    }
};
}

// 같은원본221행을기존독립상태/실제공유자원두backend에서결과/전체저장소/효과순서까지대조한다.
void CheckLocalGeyserFixture(bool shared,bool gameOwner=false,bool currentBase=false,bool deferred=false) {
    std::ifstream input(NETSTORM_LOCALGEYSER_FIXTURE);if (!input) throw std::runtime_error("로컬간헐천 fixture 없음");
    std::string line;std::uint32_t count=0;
    // 사례마다 실제 원본과 같은 독립 raw 저장소를 구성한다.
    while (std::getline(input,line)) {
        if (!line.empty() && line.back()=='\r') line.pop_back();if (line.empty() || line.front()=='#') continue;
        const auto row=Split(line,'\t');if (row.size()!=26) throw std::runtime_error("로컬간헐천 fixture 열 수 오류");++count;
        SidPool pool(OriginalEdition::Patch1078,kLocalPoolCapacity);SquidHash hash;std::vector<std::uint8_t> spots(65536,static_cast<std::uint8_t>(Number(row[3]))),players(9*0xb4);
        std::vector<RiftTypeRecord> types(188);types[122].cost=2000;types[84].footX=types[84].footY=256;
        std::vector<RiftTypeFrames> frames;frames.reserve(188);
        // 프레임표는 현재 타입 번호의 같은 원문 자료로 제공한다.
        for (std::size_t i=0;i<188;++i) frames.emplace_back(std::vector<FrameCode>{});
        if (Number(row[8])) {
            auto raw=InputRaw(pool,Sid{9});Put(raw,8,0,2);raw[10]=84;raw[40]=0;Put(raw,14,Bits(255));Put(raw,18,Bits(255));
            // 모든 검색점에서 같은 명시 empty결과9가 실제typedfinder로 나오도록 넓은 발자국을 입력한다.
            for (int y=0;y<16;++y) for (int x=0;x<16;++x) hash.Cell(3,x,y)=9;
        }
        const auto surfaceProfile=Number(row[15]); // 현재hash0/프레임문자 무늬의 명시 입력이다.
        if (surfaceProfile) {
            const std::string pattern=surfaceProfile==1 ? "FFFFFFFFF" : surfaceProfile==2 ? "FBICANGDH" : "fbicangdh"; // native에 직접 넣은 같은9문자다.
            std::vector<FrameCode> codes;
            // 후보첫3×3과같은고정raw입력이며원본출력으로좌표를역산하지않는다.
            for (std::size_t i=0;i<9;++i) {
                const auto sid=static_cast<std::uint16_t>(20+i);auto raw=InputRaw(pool,Sid{sid});raw[10]=97;Put(raw,36,static_cast<std::uint32_t>(i));
                hash.Cell(0,31+static_cast<int>(i/3),35+static_cast<int>(i%3))=sid;codes.push_back({static_cast<std::uint8_t>(pattern[i]),65,static_cast<std::uint8_t>(i),0});
            }frames[97]=RiftTypeFrames(std::move(codes));
        }
        SquidPostPopList recent;recent.count=3;recent.entries={31,32,33,34,35,36,37};LocalGeyserState state;
        state.boss=Number(row[5])!=0;state.fort=Number(row[6])!=0;state.resourcePool=std::bit_cast<std::int32_t>(Number(row[7]));
        state.firstPlayerQuantity=static_cast<std::int32_t>(std::stoll(row[12]));state.lastPlayerQuantity=static_cast<std::int32_t>(std::stoll(row[13]));
        GeyserPlayers(players,Number(row[9]));if (Number(row[14])==2) { Put(players,0xb4+0x50,2,1);Put(players,0xb4+0x78,1); }
        GeyserEnvironment environment{state,recent,players,types};environment.predictable=Number(row[10]);environment.time=std::bit_cast<double>(std::stoull(row[11]));environment.mutation=Number(row[14]);
        RawGameAuxState owner;owner.ResourcePool()=state.resourcePool;std::int32_t localSharedPool=state.resourcePool;std::int32_t& sharedPool=gameOwner ? owner.ResourcePool() : localSharedPool; // 실제 owner와 기존 값형 backend를 구별한다.
        if (gameOwner) { state.sharedGeyserType=&owner.GeyserType();state.geyserType=70; } // 실제전역의명시초기입력이며Bind시의복사/예산snapshot이아니다.
        if (shared) { state.resourcePool=-777;environment.sharedPool=&sharedPool; }
        auto selectedHooks=environment.Hooks();selectedHooks.playerBoundsRecord=[original=selectedHooks.playerBounds](auto owner,auto) { return original(owner); };
        std::unique_ptr<RawLocalGeyser> owned; // 기대값 계산 없이 두 공개 구성 경로에서 같은 원본 출력을 검사한다.
        if (deferred) owned=std::make_unique<RawLocalGeyser>([&] { return std::span<const std::uint8_t>(players); },pool,hash,spots,types,frames,recent,state,std::move(selectedHooks));
        else owned=std::make_unique<RawLocalGeyser>(pool,hash,spots,types,frames,players,recent,state,std::move(selectedHooks));
        auto& body=*owned;std::vector<std::uint8_t> oldAllocation; // 호출 중 선택한 원문 this의 물리는 유지한다.
        if (currentBase) { if (!deferred) body.BindCurrentPlayers([&] { return std::span<const std::uint8_t>(players); });oldAllocation=std::move(players);players=oldAllocation;environment.players=players;std::fill(oldAllocation.begin(),oldAllocation.end(),std::uint8_t{0xee}); } // 다음 Player 차례의 실제base와 물리 수명만 바꾼다.
        CHECK(&body.Pool()==&pool);CHECK(&body.Recent()==&recent);
        if (shared) { body.BindResourcePool(sharedPool);CHECK(&body.ResourcePool()==&sharedPool); }
        GameRandom random(Number(row[1]));LocalGeyserPoint point{Float(0xdeadbeef),Float(0xcafebabe)};std::uint32_t result=0;
        if (row[0]=="T") result=body.TryCandidate(random,GeyserRectangle(Number(row[2])),point);
        else if (row[0]=="P") body.Populate(static_cast<std::int32_t>(std::stoll(row[4])),random,GeyserRectangle(Number(row[2])));
        else if (row[0]=="G") body.Generate();else throw std::runtime_error("로컬간헐천 fixture 연산 오류");
        CHECK(result==Number(row[16]));CHECK(Bits(point.x)==Number(row[17]));CHECK(Bits(point.y)==Number(row[18]));CHECK(random.State()==Number(row[19]));
        CHECK(recent.count==Number(row[20]));CHECK(GeyserRecent(recent)==row[21]);CHECK(std::bit_cast<std::uint32_t>(body.ResourcePool())==Number(row[22]));
        if (shared) CHECK(state.resourcePool==-777);
        // 외부호출이없는행은fixture의빈열sentinel과비교하며실제관찰내용을바꾸지않는다.
        CHECK(state.firstPlayerQuantity==static_cast<std::int32_t>(std::stoll(row[23])));CHECK(environment.created==Number(row[24]));CHECK((environment.trace.empty() ? "-" : environment.trace)==row[25]);
    }
    CHECK(count==kLocalGeyserCases);
}

// 기존값형독립fixture의현재동작을유지한다.
TEST_CASE(LocalGeyser_IndependentPeFixture) { CheckLocalGeyserFixture(false); }
// 현재보상전역을직접참조하고삭제환급/Pop뒤현재값을다시읽으며사본은수정하지않는다.
TEST_CASE(LocalGeyser_SharedResourcePoolPeFixture) { CheckLocalGeyserFixture(true); }

// 실제 생성이 누락된 상태를 간헐천 생성 완료로 세지 않는다.
TEST_CASE(LocalGeyser_RejectsMissingCreation) {
    SidPool pool(OriginalEdition::Patch1078,kLocalPoolCapacity);SquidHash hash;std::vector<std::uint8_t> spots(65536),players(9*0xb4);std::vector<RiftTypeRecord> types(188);
    std::vector<RiftTypeFrames> frames;
    // 현재 판본의 모든 빈 프레임 슬롯을 명시한다.
    for (std::size_t i=0;i<188;++i) frames.emplace_back(std::vector<FrameCode>{});
    SquidPostPopList recent;recent.entries.resize(5);LocalGeyserState state;GeyserEnvironment environment{state,recent,players,types};auto hooks=environment.Hooks();hooks.create={};bool rejected=false;
    try { const RawLocalGeyser body(pool,hash,spots,types,frames,players,recent,state,std::move(hooks)); } catch (const std::invalid_argument&) { rejected=true; }CHECK(rejected);
}


// 기존221행의삭제/생성/Pop효과뒤현재자원/현재TYPE재조회를같은장기물리에서대조한다.
TEST_CASE(GameAux_LocalGeyserOwnerReplaysNative221WithOppositeTypeFallback) { CheckLocalGeyserFixture(true,true); }

// 수량 0의 실제 Populate도 boss 관문을 통과한 경우에만 최근 목록을 초기화한다.
TEST_CASE(LocalGeyser_SharedBossControlsPopulateEntry) {
    SidPool pool(OriginalEdition::Patch1078,kLocalPoolCapacity);SquidHash hash;std::vector<std::uint8_t> spots(65536),players(9*0xb4);std::vector<RiftTypeRecord> types(188);std::vector<RiftTypeFrames> frames(188,RiftTypeFrames({}));SquidPostPopList recent;recent.entries.resize(5);recent.count=3;LocalGeyserState state;bool boss=false;state.sharedBoss=&boss;GeyserEnvironment environment{state,recent,players,types};RawLocalGeyser geysers(pool,hash,spots,types,frames,players,recent,state,environment.Hooks());GameRandom random(123);geysers.Populate(0,random,{});CHECK(recent.count==3 && random.State()==123);boss=true;state.boss=false;geysers.Populate(0,random,{});CHECK(recent.count==0 && random.State()==123 && environment.trace.empty());
}

//일반 finder의 제외 사각형도 실제 CPU에 넣은 입력만 반환한다.
std::vector<FortRandomRectangle> GeneralGeyserInputRectangles(std::uint32_t profile) {
    if (profile==0) return {};
    if (profile==1) return {{30,34,36,40}};
    if (profile==2) return {{33,37,33,37}};
    if (profile==3) return {{50,50,55,55}};
    if (profile==4) { std::vector<FortRandomRectangle> result(7,{0,0,1,1});result.push_back({30,34,36,40});return result; }
    if (profile==5) return {{36,40,30,34}};
    throw std::out_of_range("일반 간헐천 검사 사각형 입력 범위");
}
//원본183사례의 허용 인수/균일 지형/제외 영역과 현재 Player 재조회·효과 순서를 대조한다.
TEST_CASE(LocalGeyser_GeneralPlacementReplaysNative183) {
    std::size_t checked{};
    for (const auto& row:LoadFixture(NETSTORM_GEYSER_PLACEMENT_FIXTURE).rows) { //제품 계산으로 기대 좌표나 성공을 만들지 않는다.
        CHECK(row.size()==35);if (row.size()!=35) continue;
        SidPool pool(OriginalEdition::Patch1078,kLocalPoolCapacity);SquidHash hash;
        std::vector<std::uint8_t> spots(65536,static_cast<std::uint8_t>(Number(row[3]))),players(1620);
        std::vector<RiftTypeRecord> types(188);types[122].cost=2000;types[84].footX=types[84].footY=256;
        std::vector<RiftTypeFrames> frames(188,RiftTypeFrames({}));
        if (Number(row[15])) {
            const auto profile=Number(row[15]);const std::string pattern=profile==1 ? "FFFFFFFFF" : profile==2 ? "FBICANGDH" : "fbicangdh";
            std::vector<FrameCode> codes;
            for (std::size_t index=0;index<9;++index) { //명시한9개 지면 슬롯과 프레임 입력만 설치한다.
                const auto sid=static_cast<std::uint16_t>(20+index);auto raw=InputRaw(pool,Sid{sid});raw[10]=97;Put(raw,36,static_cast<std::uint32_t>(index));
                hash.Cell(0,31+static_cast<int>(index/3),35+static_cast<int>(index%3))=sid;codes.push_back({static_cast<std::uint8_t>(pattern[index]),65,static_cast<std::uint8_t>(index),0});
            }
            frames[97]=RiftTypeFrames(std::move(codes));
        }
        GeyserPlayers(players,0);
        if (row[0]=="P") for (std::uint32_t owner=1;owner<=8;++owner) { //constructor 진입 전의 독립 Player 프로필이다.
            const auto profile=Number(row[21]);const bool active=(profile==1 && owner==1) || profile==3 || (profile==4 && owner<=3) || (profile==5 && owner==4);
            const auto flags=active ? 1U : profile==2 && owner==1 ? 2U : profile==2 && owner==2 ? 32U : 0U;
            Put(players,owner*180U+0x50,flags,1);Put(players,owner*180U+0x78,active ? owner : 127U);
        }
        if (Number(row[20])) spots[35*256+31]=Number(row[3])==2 ? 0 : 2;
        SquidPostPopList recent;recent.count=3;recent.entries={31,32,33,34,35,36,37};LocalGeyserState state;
        state.boss=Number(row[5])!=0;state.fort=Number(row[6])!=0;state.resourcePool=std::bit_cast<std::int32_t>(Number(row[7]));
        state.firstPlayerQuantity=static_cast<std::int32_t>(std::stoll(row[12]));state.lastPlayerQuantity=static_cast<std::int32_t>(std::stoll(row[13]));
        GeyserEnvironment environment{state,recent,players,types};auto hooks=environment.Hooks();
        hooks.regionExists=[&](std::int32_t region) {
            environment.Add("Exists:"+std::to_string(region));
            if (Number(row[23])==1 && region==1) { Put(players,2*180+0x50,1,1);Put(players,2*180+0x78,2); }
            return region>=0 && region<9 && (Number(row[22])==1 || (Number(row[22])==2 && (region%2)!=0));
        };
        hooks.playerBounds=[&,original=hooks.playerBounds](std::uint32_t owner) {
            if (Number(row[23])==2) { Put(players,3*180+0x50,1,1);Put(players,3*180+0x78,3); }
            return original(owner);
        };
        RawLocalGeyser body(pool,hash,spots,types,frames,players,recent,state,std::move(hooks));
        GameRandom random(Number(row[1]));LocalGeyserPoint point{Float(0xdeadbeef),Float(0xcafebabe)};std::uint32_t result{};
        if (row[0]=="T") { const auto exclusions=GeneralGeyserInputRectangles(Number(row[19]));result=body.TryCandidate(random,GeyserRectangle(Number(row[2])),point,Number(row[17]),Number(row[18]),exclusions); }
        else body.Populate(static_cast<std::int32_t>(std::stoll(row[4])),random,GeyserRectangle(Number(row[2])),{Number(row[16]),Number(row[17]),Number(row[18])});
        CHECK(result==Number(row[24]));CHECK(Bits(point.x)==Number(row[25]) && Bits(point.y)==Number(row[26]));CHECK(random.State()==Number(row[27]));
        CHECK(recent.count==Number(row[28]) && GeyserRecent(recent)==row[29]);CHECK(std::bit_cast<std::uint32_t>(body.ResourcePool())==Number(row[30]));
        CHECK(state.firstPlayerQuantity==static_cast<std::int32_t>(std::stoll(row[31])) && environment.created==Number(row[32]));
        CHECK((environment.trace.empty() ? "-" : environment.trace)==row[33]);CHECK(Hex(players)==row[34]);++checked;
    }
    CHECK(checked==183);
}
//선택한 제외 요청만 실제 목록 장치를 요구하며 원문 수량0/권한/부분 쓰기 순서를 보존한다.
TEST_CASE(LocalGeyser_GeneralExclusionSelectedRequirements) {
    SidPool pool(OriginalEdition::Patch1078,kLocalPoolCapacity);SquidHash hash;std::vector<std::uint8_t> spots(65536),players(1620);
    std::vector<RiftTypeRecord> types(188);std::vector<RiftTypeFrames> frames(188,RiftTypeFrames({}));
    Put(players,180+0x50,1,1);Put(players,180+0x78,1);SquidPostPopList recent;recent.count=3;recent.entries.resize(5);LocalGeyserState state;state.boss=false;
    GeyserEnvironment environment{state,recent,players,types};RawLocalGeyser body(pool,hash,spots,types,frames,players,recent,state,environment.Hooks());GameRandom random(123);
    body.Populate(0,random,{}, {1,1,1});CHECK(recent.count==3 && random.State()==123);state.boss=true;
    bool missing=false;try { body.Populate(0,random,{}, {1,1,1}); } catch (const std::logic_error&) { missing=true; }
    CHECK(missing && recent.count==0 && random.State()==123);
    body.Populate(0,random,{}, {0,1,1});CHECK(random.State()==123);
}

// 생성 뒤 현재base를 바꿔도 같은221행의 실제 난수/생성/최근목록/자원 출력이 유지된다.
TEST_CASE(LocalGeyser_CurrentBaseReplaysIndependent221) { CheckLocalGeyserFixture(true,true,true); }

// 한 차례의 실제 경계 호출 뒤 다음 Player 차례는 새base를 읽고 부모는 권한 guard 앞에서 호출된다.
TEST_CASE(LocalGeyser_GenerateReselectsBaseBetweenPlayers) {
    SidPool pool(OriginalEdition::Patch1078,kLocalPoolCapacity);SquidHash hash;std::vector<std::uint8_t> spots(65536),before(1620),after(1620);std::vector<RiftTypeRecord> types(188);std::vector<RiftTypeFrames> frames(188,RiftTypeFrames({}));Put(before,0xb4+0x50,2,1);Put(before,0xb4+0x78,1);Put(after,2*0xb4+0x50,32,1);Put(after,2*0xb4+0x78,2);SquidPostPopList recent;recent.entries={1,2,3,4,5};recent.count=3;LocalGeyserState state;state.boss=false;GeyserEnvironment environment{state,recent,before,types};environment.predictable=1;auto hooks=environment.Hooks();std::span<const std::uint8_t> current=before;std::vector<std::uint32_t> seen;std::uint32_t reads{};
    hooks.playerBoundsRecord=[&](auto owner,auto record) { seen.push_back(owner);CHECK(record.data()==(owner==1 ? before.data()+0xb4:after.data()+2*0xb4));if (owner==1) current=after;return GeyserRectangle(0); };RawLocalGeyser body(pool,hash,spots,types,frames,before,recent,state,std::move(hooks));body.BindCurrentPlayers([&] { ++reads;return current; });body.Generate();CHECK((seen==std::vector<std::uint32_t>{1,2}) && reads==8 && recent.count==3 && environment.created==0);
}

// regionExists 뒤 base가 바뀌어도 이 차례의 경계 member에는 앞서 선택한 같은 this를 전달한다.
TEST_CASE(LocalGeyser_ExclusionsKeepSelectedRecordAfterRegionEffect) {
    SidPool pool(OriginalEdition::Patch1078,kLocalPoolCapacity);SquidHash hash;std::vector<std::uint8_t> spots(65536),before(1620),after(1620);std::vector<RiftTypeRecord> types(188);std::vector<RiftTypeFrames> frames(188,RiftTypeFrames({}));Put(before,0xb4+0x50,1,1);Put(before,0xb4+0x78,7);Put(after,2*0xb4+0x50,1,1);Put(after,2*0xb4+0x78,8);SquidPostPopList recent;recent.entries={1,2,3,4,5};LocalGeyserState state;GeyserEnvironment environment{state,recent,before,types};auto hooks=environment.Hooks();std::span<const std::uint8_t> current=before;std::vector<std::uint32_t> seen;
    hooks.regionExists=[&](auto region) { CHECK(region==7 || region==8);current=after;return true; };hooks.playerBoundsRecord=[&](auto owner,auto record) { seen.push_back(owner);CHECK(record.data()==(owner==1 ? before.data()+0xb4:after.data()+2*0xb4));return FortRandomRectangle{static_cast<float>(Get(record,0x78)),0,20,30}; };RawLocalGeyser body(pool,hash,spots,types,frames,before,recent,state,std::move(hooks));body.BindCurrentPlayers([&] { return current; });const auto areas=body.PlayerExclusions();CHECK((seen==std::vector<std::uint32_t>{1,2}) && areas.size()==2);if (areas.size()==2) CHECK(areas[0].left==-5.F && areas[1].left==-4.F);
}

// Player span을 생성 인자로 보관하지 않는 경로에서 같은 독립 PE221행을 전부 재생한다.
TEST_CASE(LocalGeyser_DeferredOwnerReplaysIndependent221) { CheckLocalGeyserFixture(true,true,true,true); }
