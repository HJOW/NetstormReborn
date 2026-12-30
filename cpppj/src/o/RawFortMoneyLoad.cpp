// 저장금액을직접대입하지않고원본의현재모드/플레이어정책과분산SP쓰기순서를보존한다.
#include "o/RawFortMoneyLoad.h"
#include <bit>
#include <stdexcept>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawFortMoneyLoad 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: NeedSp.
namespace {
constexpr std::array<std::int32_t,3> kInitialSp{1000,2500,3000}; // 패치0041c7d0의실제지역배열이며difficulty0..2로조회한다.
constexpr std::uint8_t kExcludedPlayer=0x20; // Money시작SP지정에서건너뛰는현재Player+50 비트다.
constexpr float kPatchFortSp=194162.0f,kCdFortSp=100000.0f,kSpecialLocalSp=194162.0f; // 실제판본별Money fort값과모든유효owner의special 지정값이다.
constexpr std::uint32_t kBonusSp=4000,kSpCheckCount=99; // 패치시작SP의가산DWORD와검사잔여횟수다.
// 원문이 선택한 실제 조회/표시 장치만 그 호출 위치에서 요구한다.
template<class F> const F& NeedSp(const F& function) { if (!function) throw std::logic_error("현재 Player SP 지정 장치 누락");return function; }
}

// 현재 known/owner를 원문 위치에서 조회하고 선택된 같은 분산 SP 잔액만 읽는다.
float ReadPlayerSpAmount(std::uint32_t owner,ScrambledSpStore& store,const PlayerSpSetReads& reads) {
    if (NeedSp(reads.clientActive)() && owner==NeedSp(reads.localOwner)()) return std::bit_cast<float>(store.Get(NeedSp(reads.localOwner)()));
    const auto number=std::bit_cast<std::int32_t>(owner);
    return number>0 && number<9 ? std::bit_cast<float>(store.Get(owner)) : 0.0F;
}
// 현재 known/owner/Editor를 다시 조회하는 정책 setter다. getter와 상태 사본을 공유하지 않는다.
void SetPlayerSpAmount(std::int32_t owner,std::int32_t amount,ScrambledSpStore& store,const PlayerSpSetReads& reads,const std::function<void()>& refresh) {
    if (NeedSp(reads.clientActive)() && static_cast<std::uint32_t>(owner)==NeedSp(reads.localOwner)()) {
        const float value=NeedSp(reads.editor)() ? kSpecialLocalSp : static_cast<float>(amount);
        store.Set(NeedSp(reads.localOwner)(),std::bit_cast<std::uint32_t>(value));NeedSp(refresh)();
    } else if (owner>0 && owner<9) {
        const float value=NeedSp(reads.editor)() ? kSpecialLocalSp : static_cast<float>(amount);
        store.Set(static_cast<std::uint32_t>(owner),std::bit_cast<std::uint32_t>(value));
    }
}

// 판본별Player기록크기와필수효과/분산저장소를구성전에확인한다.
RawFortMoneyLoad::RawFortMoneyLoad(OriginalEdition edition,SquidRewardState& reward,SquidPostPopState& players,
    std::span<const std::uint8_t> playerRecords,std::uint32_t& loadingDepth,
    FortMoneyState& state,ScrambledSpStore* patchStore,FortMoneyHooks hooks)
    :edition_(edition),reward_(reward),players_(players),playerRecords_(playerRecords),loadingDepth_(loadingDepth),
     state_(state),patchStore_(patchStore),hooks_(std::move(hooks)) {
    const auto stride=edition==OriginalEdition::Patch1078 ? 0xb4U : 0xacU;
    if (playerRecords.size()!=9U*stride || !hooks_.assertion || !hooks_.loadingDepthChanged || !hooks_.refreshSp ||
        (edition==OriginalEdition::Patch1078 && !patchStore)) throw std::invalid_argument("FortMoney 실제Player/SP/필수효과누락");
}

// 실제physical Player0..8의현재BYTE만읽는다.
std::uint8_t RawFortMoneyLoad::PlayerFlags(std::uint32_t owner) const {
    if (owner>=9) throw std::out_of_range("FortMoney 실제Player범위오류");
    const auto stride=edition_==OriginalEdition::Patch1078 ? 0xb4U : 0xacU;
    return playerRecords_[owner*stride+0x50U];
}

// AI지갑가산이나SP차감용AddSp를사용하지않고실제지정몸체의분기를따른다.
void RawFortMoneyLoad::SetPlayerSp(std::int32_t owner,std::int32_t amount) const {
    if (edition_!=OriginalEdition::Patch1078) throw std::logic_error("CD Money에패치SetPlayerSp를호출할수없습니다");
    SetPlayerSpAmount(owner,amount,*patchStore_,{[this] { return state_.clientActive ? 1U : 0U; },[this] { return std::uint32_t(players_.localOwner); },[this] { return reward_.FixedSpB() ? 1U : 0U; }},hooks_.refreshSp);
}

// wrapper의현재깊이/Template진단뒤Money4바이트소비·현재모드별SP를순서대로적용한다.
void RawFortMoneyLoad::Load(FortMoneyCursor& stream) const {
    LoadSelected([&stream]() -> FortMoneyCursor& { stream.position=0;return stream; }); // 독립 입력도 원본 getter 시점에서 위치를 초기화한다.
}
// 실제 getter는 wrapper의 현재 깊이/진단 효과 뒤에 실행하고 실패 시 같은 원래 깊이를 복구한다.
void RawFortMoneyLoad::LoadSelected(const std::function<FortMoneyCursor&()>& select) const {
    if (!select) throw std::invalid_argument("Fort Money 실제 섹션 선택 누락");
    const bool patch=edition_==OriginalEdition::Patch1078;
    if (patch && reward_.HalfHealthMode() && !state_.economyBlocked) state_.spCheckCount=kSpCheckCount;
    ++loadingDepth_;hooks_.loadingDepthChanged(loadingDepth_);
    try {
        if (!state_.templatePresent) hooks_.assertion(FortMoneyAssertion::MissingTemplate);
        ReadMoney(select()); // 실제DataManager getter가 같은 현재 노드를 선택하고 위치를 초기화한다.
    } catch (...) {
        --loadingDepth_;hooks_.loadingDepthChanged(loadingDepth_);throw;
    }
    --loadingDepth_;hooks_.loadingDepthChanged(loadingDepth_);
}

// 섹션4바이트소비와현재모드별SP설정을그대로실행한다. 저장float비트를SP로대입하지않는다.
void RawFortMoneyLoad::ReadMoney(FortMoneyCursor& stream) const {
        const bool patch=edition_==OriginalEdition::Patch1078;
        stream.position+=4U;
        if (std::bit_cast<std::int32_t>(stream.end)<std::bit_cast<std::int32_t>(stream.position)) hooks_.assertion(FortMoneyAssertion::StreamPastEnd);
        if (reward_.FixedSpA()) {
            if (patch) patchStore_->Set(players_.localOwner,std::bit_cast<std::uint32_t>(kPatchFortSp));
            else reward_.cdLocalSp=kCdFortSp;
        }
        if (reward_.HalfHealthMode() && !state_.economyBlocked) {
            if (patch) {
                if (state_.difficulty>=kInitialSp.size()) throw std::out_of_range("FortMoney 실제difficulty배열범위오류");
                const auto amount=std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(kInitialSp[state_.difficulty])+kBonusSp);
                // 원본은현재Player1..8의flags를각반복에서읽고같은게임난수를소비하는SP지정몸체를호출한다.
                for (std::int32_t owner=1;owner<9;++owner) if (!(PlayerFlags(static_cast<std::uint32_t>(owner))&kExcludedPlayer)) SetPlayerSp(owner,amount);
            } else if (!(PlayerFlags(players_.localOwner)&kExcludedPlayer)) reward_.cdLocalSp=static_cast<float>(state_.cdStartingSp);
        }
}
}
