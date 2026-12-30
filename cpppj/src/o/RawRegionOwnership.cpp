//원본의반복조회·중립처리·마지막신전테마·도장후재투표를보존한다.
#include "o/RawRegionOwnership.h"
#include "o/RawCanonPlacementTerrain.h"
#include <bit>
#include <cmath>
#include <limits>
#include <stdexcept>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawRegionOwnership 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: Coordinate, Truncate, NativeListValue.
namespace {
// 비정렬 raw 좌표와 두 판본에 같은 float snap 편향의 정확한 비트다.
constexpr std::size_t kX=14,kY=18;
constexpr float kSnapBias=std::bit_cast<float>(std::uint32_t{0x3f7fff58});
// little endian 좌표 비트를 조립하며 원본 float 값을 보존한다.
float Coordinate(std::span<const std::uint8_t> raw,std::size_t offset) {
    std::uint32_t bits=0;
    // 각 바이트를 원본 DWORD 위치에 넣는다.
    for (std::size_t i=0;i<4;++i) bits|=static_cast<std::uint32_t>(raw[offset+i])<<(8*i);
    return std::bit_cast<float>(bits);
}
// 유효한 int 범위만 지원하며 x87처럼 double 합산 후 0 방향으로 절삭한다.
int Truncate(double value) {
    const auto result=std::trunc(value);
    if (!std::isfinite(result) || result<std::numeric_limits<int>::min() || result>std::numeric_limits<int>::max())
        throw std::out_of_range("지역 소유 좌표 절삭 범위 오류");
    return static_cast<int>(result);
}
// 실제선택된DWORD의물리만검사하며capacity/전체count/다음항목을미리읽지않는다.
std::uint32_t NativeListValue(SquidPostPopList& list,std::uint32_t index) {
    const auto storage=list.Storage();if (index>=storage.size()) throw std::out_of_range("지역Native목록의현재DWORD물리부족");return storage[index];
}
}
// 필수 경계와 서로 다른 전역 목록/테마 표를 먼저 확인한다.
RawRegionOwnership::RawRegionOwnership(const SidPool& pool,SquidPostPopList& additional,SquidPostPopList& temples,
    std::span<const std::uint32_t> themes,RegionOwnershipState& state,RegionOwnershipHooks hooks)
    :pool_(pool),additional_(additional),temples_(temples),themes_(themes),state_(state),hooks_(std::move(hooks)) {
    if (&additional==&temples || !hooks_.regionAt || !hooks_.paint ||
        (pool.Edition()==OriginalEdition::Patch1078 && (!hooks_.themeMode || (!hooks_.typeTheme && themes.size()<188))))
        throw std::invalid_argument("지역 소유 목록/테마/필수 효과 연결 오류");
}
// 실제 TYPE 참조는 같은 장기 저장소에 있고 기존 fixture는 원래 입력표를 유지한다.
std::uint32_t RawRegionOwnership::Theme(std::uint32_t type) const {
    if (hooks_.typeTheme) return hooks_.typeTheme(type);if (type>=themes_.size()) throw std::out_of_range("지역 테마 타입 오류");return themes_[type];
}
// getter 호출 뒤의 현재 소유자를 읽으며 query 지역은 항목마다 다시 조회한다.
void RawRegionOwnership::Vote(SquidPostPopList& list,float x,float y,std::array<std::int32_t,9>& votes,
    const std::size_t* affectedIndex) const {
    // 동적 count/목록 변경을 반영하고 중복 SID도 독립적인 표로 센다.
    for (std::size_t i=0;i<list.Items().size();++i) {
        const auto number=list.Items()[i];if (number>65535) throw std::out_of_range("지역 투표 SID 범위 오류");
        const Sid sid{static_cast<std::uint16_t>(number)};const auto raw=pool_.Slot(sid);
        const auto region=hooks_.regionAt(Coordinate(raw,kX),Coordinate(raw,kY));
        const auto target=affectedIndex ? state_.affected.at(*affectedIndex).region : hooks_.regionAt(x,y);
        if (region!=target) continue;
        const auto owner=pool_.Slot(sid)[pool_.Edition()==OriginalEdition::Patch1078 ? 34 : 32];
        if (owner>=votes.size() || votes[owner]==std::numeric_limits<std::int32_t>::max())
            throw std::out_of_range("지역 투표 소유자/표 개수 오류");
        ++votes[owner];
    }
}
// CD는 한 번 도장하며 패치는 초기 도장·최종 도장·필요한 누적 재투표를 수행한다.
void RawRegionOwnership::Update(float x,float y,std::uint32_t mode) const {
    const bool patch=pool_.Edition()==OriginalEdition::Patch1078,special=patch && mode==10;
    const int paintX=Truncate(x),paintY=Truncate(y);std::array<std::int32_t,9> votes{};
    if (special) {
        // 지역마다 표를 초기화하지 않으며 중복 지역도 다시 누적한다.
        for (std::size_t index=0;index<state_.affected.size();++index) {
            Vote(additional_,x,y,votes,&index);Vote(temples_,x,y,votes,&index);
        }
        mode=0;
    } else {
        if (patch) state_.affected.clear();Vote(additional_,x,y,votes,nullptr);Vote(temples_,x,y,votes,nullptr);
    }
    std::uint32_t owner=0;std::int32_t best=0;bool tied=false;
    // 소유자 0도 정상 투표 대상이며 더 큰 최대값이 나오면 앞선 동률을 해제한다.
    for (std::uint32_t i=0;i<votes.size();++i) {
        if (votes[i]>best) { best=votes[i];owner=i;tied=false; } else if (votes[i]==best) tied=true;
    }
    if (!patch) { hooks_.paint({paintX,paintY,tied ? 0U : owner,0});return; }
    std::uint32_t theme=0;
    if (tied || owner==0) {
        hooks_.paint({paintX,paintY,1,0});state_.affected.clear();owner=0;
    } else {
        if (mode==0) {
            //지역과무관하게같은소유자의마지막신전테마가남는다.
            for (std::size_t i=0;i<temples_.Items().size();++i) {
                const auto number=temples_.Items()[i];if (number>65535) throw std::out_of_range("지역 테마 SID 범위 오류");
                const auto raw=pool_.Slot(Sid{static_cast<std::uint16_t>(number)});if (raw[34]!=owner) continue;
                const auto kind=Theme(raw[10]);const auto enabled=hooks_.themeMode();
                theme=!enabled ? 0U : kind==0 ? 2U : kind==1 ? 3U : kind==2 ? 1U : 0U;
            }
        }
        hooks_.paint({paintX,paintY,0,0});
    }
    hooks_.paint({paintX,paintY,owner,theme});++state_.WorldRedraw();state_.MapRevision()=1;
    if (!special && state_.affected.size()>1) Update(x,y,10);
}
// 원문signed현재count가0이하면배열을읽지않고각지역조회callback뒤현재owner만표에더한다.
void RawRegionOwnership::VoteNative(SquidPostPopList& list,float x,float y,std::array<std::int32_t,9>& votes,const std::size_t* affectedIndex) const {
    for (std::uint32_t index=0;std::bit_cast<std::int32_t>(index)<std::bit_cast<std::int32_t>(list.Count());++index) { //원문각반복의현재count/현재포인터를사용한다.
        const auto number=NativeListValue(list,index);if (number>65535U) throw std::out_of_range("지역Native투표의실제DWORD SID물리범위");
        const Sid sid{static_cast<std::uint16_t>(number)};const auto raw=pool_.Slot(sid);
        const auto region=hooks_.regionAt(Coordinate(raw,kX),Coordinate(raw,kY));
        const auto target=affectedIndex ? state_.affected.at(*affectedIndex).region:hooks_.regionAt(x,y);
        if (region!=target) continue;
        const auto owner=pool_.Slot(sid)[34];if (owner>=votes.size()) throw std::out_of_range("지역Native투표의현재owner물리범위");
        votes[owner]=std::bit_cast<std::int32_t>(std::bit_cast<std::uint32_t>(votes[owner])+1U); //원문표의DWORD감김이며동률선택은후행signed비교다.
    }
}
// 같은455380의PATCH도장/재투표이며typedUpdate의unsigned전체목록선검사와분리한다.
void RawRegionOwnership::UpdateNative(float x,float y,std::uint32_t mode) const {
    const bool special=mode==10;std::array<std::int32_t,9> votes{}; //원문지역호출마다실제아홉표를0으로시작한다.
    const auto paint=[this,x,y](std::uint32_t owner,std::uint32_t theme) { hooks_.paint({Truncate(x),Truncate(y),owner,theme}); }; //좌표절삭은실제도장을선택한위치에서만수행한다.
    if (special) {
        for (std::size_t index=0;index<state_.affected.size();++index) { VoteNative(additional_,x,y,votes,&index);VoteNative(temples_,x,y,votes,&index); } //지역별표를다시초기화하지않고현재영향목록을순회한다.
        mode=0;
    } else { state_.affected.clear();VoteNative(additional_,x,y,votes,nullptr);VoteNative(temples_,x,y,votes,nullptr); }
    std::uint32_t owner{};std::int32_t best{};bool tied=false; //현재최대와동률을원문순서로선택한다.
    for (std::uint32_t index=0;index<votes.size();++index) { if (votes[index]>best) { best=votes[index];owner=index;tied=false; }else if (votes[index]==best) tied=true; } //더큰최대가나오면앞선동률을해제한다.
    std::uint32_t theme{};
    if (tied || !owner) { paint(1,0);state_.affected.clear();owner=0; }
    else {
        if (!mode) {
            for (std::uint32_t index=0;std::bit_cast<std::int32_t>(index)<std::bit_cast<std::int32_t>(temples_.Count());++index) { //현재신전signed개수와포인터를매항목선택한다.
                const auto number=NativeListValue(temples_,index);if (number>65535U) throw std::out_of_range("지역Native테마의실제DWORD SID물리범위");
                const auto raw=pool_.Slot(Sid{static_cast<std::uint16_t>(number)});if (raw[34]!=owner) continue;
                const auto kind=Theme(raw[10]);const auto enabled=hooks_.themeMode();theme=!enabled ? 0U:kind==0 ? 2U:kind==1 ? 3U:kind==2 ? 1U:0U;
            }
        }
        paint(0,0);
    }
    paint(owner,theme);++state_.WorldRedraw();state_.MapRevision()=1;
    if (!special && state_.affected.size()>1) UpdateNative(x,y,10); //실제후행영향목록이여러개면같은owner/모듈로누적재투표한다.
}
// 연결 객체들이 같은 실제 raw 슬롯을 조회하는지 확인할 수 있다.
const SidPool& RawRegionOwnership::Pool() const { return pool_; }
// double 정밀도로 편향을 더하고 float에 저장한 정수값을 기존 지역 getter에 넘긴다.
RegionOwnershipHooks MakeTerrainRegionOwnershipHooks(const SidPool& pool,const RawCanonPlacementTerrain& terrain,RegionOwnershipHooks hooks) {
    if (&pool!=&terrain.Pool()) throw std::invalid_argument("지역 소유/지형 SID 풀이 다릅니다");
    hooks.regionAt=[&terrain](float x,float y) {
        const auto sx=static_cast<float>(Truncate(static_cast<double>(x)+kSnapBias));
        const auto sy=static_cast<float>(Truncate(static_cast<double>(y)+kSnapBias));
        return terrain.RegionAt(Truncate(sx),Truncate(sy));
    };return hooks;
}
// outpost의 원본 지역 통지는 항상 mode 0으로 투표를 시작한다.
OutpostLifecycleHooks MakeOutpostRegionOwnershipHooks(const SidPool& pool,const RawRegionOwnership& ownership,OutpostLifecycleHooks hooks) {
    if (&pool!=&ownership.Pool()) throw std::invalid_argument("outpost/지역 소유 SID 풀이 다릅니다");
    hooks.regionChanged=[&ownership](float x,float y) { ownership.Update(x,y); };return hooks;
}
}
