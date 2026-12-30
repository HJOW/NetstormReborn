// 세 실제 PE의 일반 타입/패턴 배치 미리보기/표면/관계 관찰을 접두와 함께 재생한다.
#include "RawSceneSupport.h"
#include "o/RawCanonPlacementPreview.h"
#include "o/RawCanonPlacementGeometry.h"
#include <limits>

using namespace netstorm::o;
using namespace netstorm::test::rawscene;
// 이 파일 안에서만 쓰는 도우미다: PreviewSurface, MapInput, PreviewScene.
namespace {
// 사각형 12종·지도 5종·전역/소유자 9종·조회 중 변화 3종의 독립 입력 수다.
constexpr std::size_t kRows=1620,kTotalRows=3*kRows,kCells=65536;
// 실제 실행기에 넣은 네 표면 SID/타입/genus/소유자 값이다.
struct PreviewSurface { /* sid: 원본 풀에서 객체를 찾는 SID 번호. 입력 구성 또는 실행 결과 대조에 사용한다. */ Sid sid;/* type: 타입 표에서 객체 종류를 찾는 번호. 입력 구성 또는 실행 결과 대조에 사용한다. */ /* genus: genus. 입력 구성 또는 실행 결과 대조에 사용한다. */ std::uint32_t type,genus;/* owner: 객체나 지역을 소유한 플레이어 번호. 입력 구성 또는 실행 결과 대조에 사용한다. */ std::uint8_t owner; };
constexpr std::array<PreviewSurface,4> kSurfaces{{{{50},83,2,1},{{51},84,2,2},{{52},85,4,0},{{53},86,2,8}}};
// 원본/Python 없는 검사에서도 저장 관찰만 읽는다.
const auto& Fixture() { static const auto data=LoadFixture(NETSTORM_CANONPREVIEW_FIXTURE);return data.rows; }
// 배치 미리보기 검사에 입력할 spot 지도와 표면 SID 배열이다.
struct MapInput { /* spots: 칸별 점유·통행 비트를 읽는 spot 지도. 입력 구성 또는 실행 결과 대조에 사용한다. */ std::vector<std::uint8_t> spots;/* surface: 표면. 입력 구성 또는 실행 결과 대조에 사용한다. */ std::vector<std::uint16_t> surface; };
// 지도 입력만 구성한다. 기대 차단/허용 결과는 계산하지 않는다.
const auto& Maps() {
    static const auto inputs=[] {
        std::array<MapInput,5> result;
        // 다섯 지도는 원본 실행기에 공급한 주기와 같은 입력이다.
        for (std::size_t variant=0;variant<result.size();++variant) {
            auto& map=result[variant];map.spots.resize(kCells);map.surface.resize(kCells);
            // 비대칭 주기를 사용해 x/y 전치와 경계 칸을 구별한다.
            for (std::size_t index=0;index<kCells;++index) {
                const auto x=index%256,y=index/256,choice=(x+2*y)%5;std::uint16_t sid{};std::uint8_t spot{};
                if (variant==1) { sid=50;spot=6; }
                if (variant==2 || variant==4) { const std::array<std::uint16_t,5> ids{0,50,51,52,53};sid=ids[choice];spot=variant==4 && (3*x+y)%7==0 ? 16 : 6; }
                if (variant==3) { sid=choice!=3 ? 0xffff : 52;spot=choice!=3 ? 16 : 6; }
                map.spots[index]=spot;map.surface[index]=sid;
            }
        }
        return result;
    }();return inputs;
}
// CanonPlacementPreview 검사에서 같은 풀·상태·처리기를 조립해 입력과 결과를 대조하는 자료형이다.
struct PreviewScene {
    // pool: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀. 입력 구성 또는 실행 결과 대조에 사용한다.
    SidPool pool;
    // types: 타입 번호로 속성·플래그를 조회하는 타입 표. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<RiftTypeRecord> types;
    // spots: 칸별 점유·통행 비트를 읽는 spot 지도. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::uint8_t> spots=std::vector<std::uint8_t>(kCells);
    // surfaceMap: 표면 지도. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::vector<std::uint16_t> surfaceMap=std::vector<std::uint16_t>(kCells);
    // raw: 원시. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::array<std::span<std::uint8_t>,4> raw;
    // placementState: 배치 상태. 입력 구성 또는 실행 결과 대조에 사용한다.
    PriestPlacementState placementState;
    // previewState: 미리보기 상태. 입력 구성 또는 실행 결과 대조에 사용한다.
    CanonPlacementPreviewState previewState;
    // query: 조회. 입력 구성 또는 실행 결과 대조에 사용한다.
    CanonPlacementQuery query;
    // shape: 프레임 그림을 찾는 셰이프 식별자 또는 셰이프 자료. 입력 구성 또는 실행 결과 대조에 사용한다.
    PriestPlacementRect shape;
    // bounds: 원본 Begin의 정수 사각형이다. 오른쪽/아래 -1은 보드 끝이며 경계 접촉을 포함한다 (SquidSearchArea).
    SquidSearchArea bounds;
    // lower: 하위. 입력 구성 또는 실행 결과 대조에 사용한다.
    // mutation: 변경. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::uint32_t lower{},mutation{};
    // events: 발생한 이벤트 또는 이벤트 처리기. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::string events;
    // 표면 raw 참조를 확보한 뒤 free/void/dead 비트를 입력으로 자유롭게 구성한다.
    explicit PreviewScene(OriginalEdition edition):pool(edition,kCapacity,false),types(edition==OriginalEdition::Patch1078 ? 188 : 171) {
        // 독립 실행기와 같은 슬롯 번호까지 확보한다.
        for (std::uint16_t sid=5;sid<=53;++sid) CHECK(pool.Allocate(2)==Sid{sid});
        // 이후 재생에서는 할당 상태로 표면을 필터링하지 않는다.
        for (std::size_t index=0;index<raw.size();++index) raw[index]=pool.AllocatedBytes(kSurfaces[index].sid);
    }
    // 외부 모양/충돌 경계의 사건만 원본과 같은 형식으로 기록한다.
    void Record(const std::string& event) { if (!events.empty()) events+=';';events+=event; }
    // 원본 실행기와 같은 조회 경계의 입력 변화를 공급한다.
    void Mutate() {
        if (mutation==1) {
            const auto index=static_cast<std::int64_t>(bounds.bottom+1)*256+bounds.right+1;
            if (index>=0 && index<static_cast<std::int64_t>(spots.size())) spots[static_cast<std::size_t>(index)]=16;
        }
        if (mutation==2) {
            previewState.editor=0;previewState.useAlliances=1;previewState.alliances[19]=0;types[83].flags2=4;
            raw[0][pool.Edition()==OriginalEdition::Patch1078 ? 34 : 32]=8;
        }
    }
    // fixture의 입력 열만 사용해 지도/타입/전역/배열을 준비한다.
    void Prepare(const std::vector<std::string>& row) {
        CHECK(row.size()==37);events.clear();query={Number(row[1]),Number(row[2]),std::bit_cast<float>(Number(row[3])),std::bit_cast<float>(Number(row[4])),Number(row[6]),Number(row[5]),Number(row[7])};
        types[query.type].flags2=Number(row[8]);placementState={Number(row[9]),std::stoi(row[10]),0xffffffff};
        shape={std::bit_cast<float>(Number(row[11])),std::bit_cast<float>(Number(row[12])),std::bit_cast<float>(Number(row[13])),std::bit_cast<float>(Number(row[14]))};
        lower=Number(row[15]);CHECK(Number(row[16])==0);bounds={std::stoi(row[17]),std::stoi(row[18]),std::stoi(row[19]),std::stoi(row[20])};
        const auto variant=Number(row[21]);spots=Maps()[variant].spots;surfaceMap=Maps()[variant].surface;
        previewState.blocked.fill(0xa5);previewState.editor=Number(row[22]);previewState.useAlliances=Number(row[23]);previewState.alliances.fill(0);previewState.alliances[19]=Number(row[24]);mutation=Number(row[25]);
        if ((query.owner&255)==255) previewState.alliances[8]=Number(row[24]);
        // 같은 raw/타입 입력을 매 행 복구한다. 실제 구현에서 free/dead 필터를 추가하면 결과가 달라진다.
        for (std::size_t index=0;index<raw.size();++index) {
            const auto& surface=kSurfaces[index];std::fill(raw[index].begin(),raw[index].end(),std::uint8_t{0xcd});raw[index][10]=static_cast<std::uint8_t>(surface.type);
            raw[index][11]=static_cast<std::uint8_t>((variant+surface.sid.value)%16);raw[index][pool.Edition()==OriginalEdition::Patch1078 ? 34 : 32]=surface.owner;types[surface.type].flags2=surface.genus;
        }
    }
    // 미복원된 모양과 충돌 경계만 제공한다.
    CanonPlacementPreviewHooks PreviewHooks() {
        return {[this](const CanonPlacementQuery& request) {
                CHECK(request.type==query.type && request.argument==query.argument && request.x==query.x && request.y==query.y && request.flags==query.flags);
                CHECK(std::all_of(previewState.blocked.begin(),previewState.blocked.end(),[](std::uint8_t value) { return value==0; }));
                Record("B:"+std::to_string(request.type)+':'+std::to_string(request.argument)+':'+std::to_string(std::bit_cast<std::uint32_t>(request.x))+':'+std::to_string(std::bit_cast<std::uint32_t>(request.y))+':'+std::to_string(request.flags));
                Record("R:"+std::to_string(bounds.left)+':'+std::to_string(bounds.top)+':'+std::to_string(bounds.right)+':'+std::to_string(bounds.bottom));Mutate();return bounds; },
            [this](const CanonPlacementQuery& request,bool localOwner) {
                CHECK(request.type==query.type && request.argument==query.argument && request.x==query.x && request.y==query.y);
                Record("C:"+std::to_string(localOwner ? 1 : 0)+':'+std::to_string(request.owner)+':'+std::to_string(request.flags)+':'+std::to_string(request.mode)+':'+std::to_string(lower));return lower!=0; }};
    }
    // 원본 접두의 모양 조회를 같은 기록 경계로 구성한다.
    CanonPlacementHooks PlacementHooks() {
        return {[this](std::uint32_t type,std::uint32_t arg,std::uint32_t flags) {
            CHECK(type==query.type && arg==query.argument && flags==query.flags);Record("H:"+std::to_string(type)+':'+std::to_string(arg)+':'+std::to_string(flags));return shape; },{}};
    }
};
// 현재 미리보기 전체/지도/표면 raw/관계와 반환/사건을 독립 관찰과 대조한다.
void Replay(std::string_view edition) {
    CHECK(Fixture().size()==kTotalRows);PreviewScene scene(edition=="originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072);std::size_t count=0;
    // 기대 mask를 구현으로 계산하지 않고 실제 PE가 저장한 전체 배열과 비교한다.
    for (const auto& row:Fixture()) {
        if (row[0]!=edition) continue;scene.Prepare(row);
        RawCanonPlacementPreview preview(scene.pool,scene.types,scene.spots,scene.surfaceMap,scene.previewState,scene.PreviewHooks());
        RawCanonPlacement placement(scene.pool,scene.types,scene.placementState,MakeCanonPlacementPreviewHooks(scene.pool,preview,scene.PlacementHooks()));
        const auto mapBytes=std::span(reinterpret_cast<const std::uint8_t*>(scene.surfaceMap.data()),scene.surfaceMap.size()*sizeof(std::uint16_t));
        const bool allowed=placement.MayPlace(scene.query);
        const bool same=allowed==(Number(row[26])!=0) && scene.placementState.blockedRelation==Number(row[27]) && scene.previewState.editor==Number(row[28]) &&
            scene.previewState.useAlliances==Number(row[29]) && scene.previewState.alliances[19]==Number(row[30]) && scene.types[83].flags2==Number(row[31]) &&
            Hex(scene.previewState.blocked)==row[32] && Hex(scene.pool.Slot(Sid{50}))==row[33] && Adler(scene.spots)==Number(row[34]) && Adler(mapBytes)==Number(row[35]) && scene.events==row[36];
        CHECK(same);
        if (!same) { std::printf("Canon preview %s 행 %zu: 기대 %s / 실제 %s\n",std::string(edition).c_str(),count,row[36].c_str(),scene.events.c_str());break; }++count;
    }
    CHECK(count==kRows);
}
// 실제 패턴 범위 연결과 미리보기 표시/후반 거부의 독립성을 두 판본에서 검사한다.
TEST_CASE(canon_preview_pattern_geometry_and_collision_boundary) {
    // 실제 decoder에는 3×3 받침 패턴의 방향/번호 메타를 공급한다.
    for (auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        SidPool pool(edition,kCapacity,true);std::vector<RiftTypeRecord> types(edition==OriginalEdition::Patch1078 ? 188 : 171);
        std::vector<PriestPlainCanonType> frames(types.size());PriestPlacementGeometryState geometryState;
        geometryState.patternTypes={107,82,94,157,131,129,140,142};types[157].footX=types[157].footY=1;
        std::vector<FrameCode> codes;
        // 받침 패턴 0은 방향 A..I의 변형 번호 1을 조회한다.
        for (std::uint8_t side='A';side<='I';++side) codes.push_back({side,'P',1,0});
        frames[157].frames=RiftTypeFrames(std::move(codes));
        RawCanonPlacementGeometry geometry(pool,types,frames,geometryState);
        std::vector<std::uint8_t> spots(kCells,16);std::vector<std::uint16_t> surface(kCells);
        CanonPlacementPreviewState state;PriestPlacementState placementState{0,1,0};int collisions=0;
        CanonPlacementQuery query{157,0,20.5f,21.5f,0,1,0};
        RawCanonPlacementPreview preview(pool,types,spots,surface,state,MakeCanonGeometryPreviewHooks(pool,geometry,{
            {},[&](const CanonPlacementQuery& request,bool local) {
                CHECK(request.type==157 && request.argument==0 && local==(request.owner==1));++collisions;return false;
            }}));
        RawCanonPlacement placement(pool,types,placementState,MakeCanonPlacementPreviewHooks(pool,preview,{
            [](std::uint32_t type,std::uint32_t argument,std::uint32_t) { CHECK(type==157 && argument==0);return PriestPlacementRect{0,0,48,33}; },{}}));
        CHECK(!placement.MayPlace(query) && collisions==1);
        const auto area=geometry.Bounds({157,0,0,20.5f,21.5f,false});
        CHECK(area.left==17 && area.top==18 && area.right==20 && area.bottom==21);
        CHECK(std::count(state.blocked.begin(),state.blocked.end(),std::uint8_t{1})==36);
        state.blocked.fill(0xa5);query.owner=2;
        // 비로컬 요청은 실제 범위를 다시 조회하거나 미리보기를 초기화하지 않는다.
        CHECK(!preview.Inspect(query,false) && collisions==2);
        CHECK(std::all_of(state.blocked.begin(),state.blocked.end(),[](std::uint8_t byte) { return byte==0xa5; }));
        SidPool other(edition,kCapacity,false);
        CHECK(Throws([&] { MakeCanonGeometryPreviewHooks(other,geometry,{}); }));
    }
}
}
// 패치의 실제 미리보기/표면/관계와 가장자리 거부를 대조한다.
TEST_CASE(canon_preview_patch_x86) { Replay("originals"); }
// CD의 인라인 표면/관계와 x=256 linear 공간 읽기 및 y=254/255 처리를 대조한다.
TEST_CASE(canon_preview_cd_x86) { Replay("originalCD"); }
// 추가 10.37의 실제 본문도 별도로 대조한다.
TEST_CASE(canon_preview_1037_x86) { Replay("original1037"); }
// 자료 누락과 원본 assert/정의되지 않은 읽기를 C++에서 안전하게 진단한다.
TEST_CASE(canon_preview_guards) {
    // 두 판본의 지도/관계/산술 범위와 연결 계약을 확인한다.
    for (auto edition:{OriginalEdition::Patch1078,OriginalEdition::Cd1072}) {
        PreviewScene scene(edition);scene.Prepare(Fixture().front());auto hooks=scene.PreviewHooks();hooks.bounds={};
        CHECK(Throws([&] { RawCanonPlacementPreview missing(scene.pool,scene.types,scene.spots,scene.surfaceMap,scene.previewState,hooks); }));
        CHECK(Throws([&] { RawCanonPlacementPreview shortMap(scene.pool,scene.types,scene.spots,std::span(scene.surfaceMap).first(1),scene.previewState,scene.PreviewHooks()); }));
        RawCanonPlacementPreview preview(scene.pool,scene.types,scene.spots,scene.surfaceMap,scene.previewState,scene.PreviewHooks());
        scene.bounds={1,1,11,1};CHECK(Throws([&] { preview.Inspect(scene.query,true); }));
        scene.bounds.right=std::numeric_limits<int>::max();CHECK(Throws([&] { preview.Inspect(scene.query,true); }));
        scene.bounds={20,255,20,255};
        if (edition==OriginalEdition::Patch1078) CHECK(!preview.Inspect(scene.query,true));
        else CHECK(Throws([&] { preview.Inspect(scene.query,true); }));
        scene.bounds={20,21,20,21};std::fill(scene.spots.begin(),scene.spots.end(),std::uint8_t{});std::fill(scene.surfaceMap.begin(),scene.surfaceMap.end(),std::uint16_t{50});
        scene.previewState.editor=0;scene.previewState.useAlliances=1;scene.query.owner=128;CHECK(Throws([&] { preview.Inspect(scene.query,true); }));
        SidPool other(edition,kCapacity,false);CHECK(Throws([&] { MakeCanonPlacementPreviewHooks(other,preview,{}); }));
    }
}
