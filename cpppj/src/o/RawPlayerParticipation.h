// PATCH의 실제 로그인·방향별 동맹·AI 부착/해제에서 Player 기록의 쓰기와 효과 순서를 복원한다.
#pragma once
#include "o/RiftType.h"
#include <functional>
#include <span>
#include <array>
#include <memory>
#include <optional>
#include <utility>
#include <string_view> // 실제 Tell 문자열/현재 Player 이름을 같은 BYTE로 빌린다.

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 PlayerParticipationAssertion, PlayerParticipationState, PlayerParticipationReads 등 형식이 있다.
namespace netstorm::o {
// 원본의 진단 후 계속 진행하는 두 assertion 경계다.
enum class PlayerParticipationAssertion {
    BrainAlreadyAssigned, // 기존brain이0이어야하는004911a0의진단이다.
    MetamapMode // Player번호getter/Chat방문에서metamap아님을확인하는진단이다.
};
// 각 함수가 실제 도달 시 읽는 mutable 전역이다. Ready와 사람 연결/AI 참여를 같은 bool로 합치지 않는다.
struct PlayerParticipationState {
    std::uint32_t localOwner{1},playerKnown{}; // 00540c70/00595344의 현재 DWORD다.
    bool battle{},metamap{},localTransport{}; // 00594fbc/00594fc8/0054db50의 서로 다른 모드다.
};
// 실제 세션의 다른 모듈이 소유한 현재 전역을 각 원본 읽기 위치에 연결한다.
struct PlayerParticipationReads {
    std::function<std::uint32_t()> localOwner,playerKnown; // 같은 PlayerWorld의 현재 owner/known DWORD다.
    std::function<bool()> battle,metamap,localTransport; // 같은 월드와 전송 계층의 현재 서로 다른 모드다.
};
// 실제 전송/Chat UI와 실제 AI 소유자의 파괴·반납 경계다. 가짜 brain 생성/등록은 제공하지 않는다.
struct PlayerParticipationHooks {
    std::function<void(PlayerParticipationAssertion)> assertion; // 원본 assert 보고 후 계속 수행하는 진단이다.
    std::function<void(std::int32_t,std::int32_t)> assignConnection; // 004e27b0(pending,owner)의 실제 연결 번호 재배치다.
    std::function<void(std::int32_t)> rejectLogin,disconnect; // 004a6920(pending,0)와004e2940(pending)의 순서다.
    std::function<void(std::uint32_t)> clearChat; // 00445080(0x40/0x80)의 실제 채널 초기화다.
    std::function<void(std::uint32_t,std::string_view,std::uint32_t)> addChat; // 00444ee0(sub,name,0,0,-1,channel,-1,0)의 고정 나머지 인자를 갖는 실제 등록이다.
    std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> sendAlliance; // 004e2dc0(9,playerBYTE+maskDWORD)의 논리 packet이다.
    std::function<void(std::uint32_t)> destructBrain,freeBrain; // 00410100(brain) 뒤 CRT free(brain)이며 같은 실제 소유자를 사용한다.
};
// 동맹 협상/Draw 수신의 현재 Client 장치다. 선택되지 않은 효과는 호출하지 않는다.
struct AllianceNegotiationHooks {
    std::function<bool()> boss; //00540bc4의 현재 boss를 안내/방송 뒤 각 원문 위치에서 읽는다.
    std::function<bool(std::uint32_t)> ignoredSubscriber; //548750/548754의 실제 subscriber 목록이며 메뉴 존재/Chat창 busy가 아니다.
    std::function<void(std::string_view)> tell; //원문의 괄호 인자 문자열을 같은 Tell/param.Append/HTML 부모로 전달한다.
    std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> status; //종류/Player/parameter의 같은 MessageBoard 표시1·빈문자열 경계다.
    std::function<void(std::span<const std::uint8_t>)> broadcast; //수신 relay의 같은 실제 버퍼를 기존1..8 연결에 방송한다.
    std::function<double()> gameSeconds; //Draw 방송 뒤 현재55b4d0을 읽는다. 벽시각/CRT clock과 구별한다.
};
//5caf44/68/b0의 실제9 counter·sample/start쌍·초기화 DWORD를 Client 수명에 보관한다.
struct AllianceRequestState {
    std::array<std::uint32_t,9> counters{}; //초과 요청도 감긴32비트 +1을 그대로 남기며 Session 교체로 초기화하지 않는다.
    std::array<std::array<std::uint32_t,2>,9> clocks{}; //각 행은4a68b0이 쓰는 sampled DWORD와 초기화/만료가 쓰는 start DWORD다.
    std::uint32_t initialized{}; //5cafb0의 초기BSS0이며 첫 요청의9회 clock store 뒤1을 쓴다.
    std::int32_t windowSeconds{60},limit{3}; //540bc8/bcc의 실제 signed DWORD 초기값이며 비교/안내 위치마다 현재값을 읽는다.
};
struct AllianceRequestInputHooks { //선택한 입력이 실제 Client의 현재 clock/owner/연결/Tell만 사용한다.
    std::function<std::uint32_t()> clock,localOwner; //CRT clock32와540c70이며 게임/벽 시계와 구별한다.
    std::function<void(std::span<std::uint8_t>)> send; //현재 서버9의 실제 Registry mutable 송신이며 ACK/직접 수신을 만들지 않는다.
    std::function<void(std::string_view)> tell; //AllianceSpam의 같은 괄호 인자/Tell/param.Append 경계다.
};
bool HandleAllianceRequestInput(std::uint32_t event,std::int32_t target,AllianceRequestState& state,std::span<const std::uint8_t> players,const AllianceRequestInputHooks& hooks); //fb/fa/7e/db만 처리하며 공통 뗌은 하위조회 없이 소비한다.
// 9×0xb4 Player와 원본9×9 DWORD 표를 참조한다. 배열 사본/대칭 동맹/추정 active 입력을 만들지 않는다.
class RawPlayerParticipation {
    struct RetirementLifetime {}; // Native 전역이 아닌 이 실제 모듈의 C++ 수명 정체성만 나타낸다.
public:
    class BrainResetPass { // 실제00413ae0의 정상 복귀를 같은 owner의 반납에만 사용하는 이동 전용 증빙이다.
    public:
        BrainResetPass(BrainResetPass&&) noexcept=default;BrainResetPass& operator=(BrainResetPass&&) noexcept=default; // 정상 복귀 증빙만 이동한다.
        BrainResetPass(const BrainResetPass&)=delete;BrainResetPass& operator=(const BrainResetPass&)=delete; // 외부 완료 상태를 복제하지 않는다.
        std::uint32_t Owner() const { return owner_; } // 원문 resetAi가 정상 복귀한1..8 번호만 순수 조회한다.
    private:
        friend class RawPlayerParticipation;
        BrainResetPass(const RawPlayerParticipation* source,std::weak_ptr<const RetirementLifetime> lifetime,std::uint32_t owner) noexcept:source_(source),lifetime_(std::move(lifetime)),owner_(owner) {} // 실제 부모 호출 뒤에만 발급한다.
        const RawPlayerParticipation* source_;std::weak_ptr<const RetirementLifetime> lifetime_;std::uint32_t owner_; // 포인터는 비교만 하며 소멸 뒤 같은 주소 재사용도 lifetime으로 거부한다.
    };

    // 이 첫 구현은 PATCH전용이다. 실제 저장소/모드/효과 대상은 객체보다 오래 살아야 한다.
    RawPlayerParticipation(OriginalEdition edition,std::span<std::uint8_t> players,std::span<std::uint32_t> allies,
        std::span<const std::uint8_t> hidden,PlayerParticipationState& state,PlayerParticipationHooks hooks);
    RawPlayerParticipation(const RawPlayerParticipation&)=delete;RawPlayerParticipation& operator=(const RawPlayerParticipation&)=delete; // 살아 있는 모듈의 반납 증빙을 복제하지 않는다.
    RawPlayerParticipation(RawPlayerParticipation&&)=delete;RawPlayerParticipation& operator=(RawPlayerParticipation&&)=delete; // 발급한 증빙과 callback이 식별하는 실제 모듈 주소를 고정한다.
    // 다섯 현재 조회를 모두 공급한다. 독립 원본 대조의 기존 값형 state는 미연결일 때만 사용한다.
    void BindCurrentInputs(PlayerParticipationReads reads);
    // 004a6dc0: 유효 owner1..8의 bit1 부재에서만 flags=(flags&~100)|3 뒤 연결을 수락한다.
    // 이미 로그인/무효 owner는 거부 응답→연결 해제를 수행한다. Ready40이나 AI20은 이 분기와 별개다.
    bool CheckLogin(std::int32_t pending,std::int32_t owner) const;
    // 00490ea0: 자기 bit를 포함한+54 mask/현재 한행9칸만 쓰고, playerKnown이면 양방향 Chat 표시를 재구성한다.
    void SetAlliance(std::uint32_t owner,std::uint32_t mask) const;
    // 0048f6a0: 지정 방향의 한 bit/한 cell만 켜며 battle이면 현재 mask를 서버9에 요청한다.
    void AddAlly(std::uint32_t owner,std::uint32_t target) const;
    void RemoveAlly(std::uint32_t owner,std::uint32_t target) const; //48f710의 mask해제→번호진단→현재battle→방향한칸0→각3dh송신 순서다.
    void ReceiveAllianceRequest(std::span<const std::uint8_t> packet,const AllianceNegotiationHooks& hooks) const; //77h는 먼저 boss relay 뒤 현재 target/ignored subscriber/Tell을 선택한다.
    void ReceiveBrokenAlliance(std::span<const std::uint8_t> packet,const AllianceNegotiationHooks& hooks) const; //79h는 양방향 Remove/relay 뒤 현재 local의 Tell 또는 종류8 안내다.
    void ReceiveDraw(std::span<const std::uint8_t> packet,double& deadline,const AllianceNegotiationHooks& hooks) const; //6fh는 실제 flag80/종류6/현재boss relay/현재yes 재조회 뒤20초 기한이다.
    // 00491220: 같은 수신 packet의 자기 bit→Player mask→방향표/Chat→broadcast 순서를 보존한다.
    void ReceiveAlliance(std::span<std::uint8_t> packet,const std::function<void(std::span<const std::uint8_t>)>& broadcast) const;
    // 004911a0: 실제 생성 소유자가 전달한 opaque32 brain을 +b0에 기록하고 flags20을 켠다.
    // 기존 brain은 assert만 보고 덮어쓰며 임의로 해제하지 않는다. 0 입력도 원본 필드쓰기와 동일하다.
    void AttachBrain(std::uint32_t owner,std::uint32_t brain) const;
    // 00413ae0/00413b20: 실제 파괴→반납→+b0=0이다. 원본대로 flags20은 지우지 않는다.
    void RemoveBrain(std::uint32_t owner) const;
    BrainResetPass RemoveBrainForState(std::uint32_t owner) const; // 실제 RemoveBrain 정상 복귀 뒤에만 owner1..8 증빙을 발급한다.
    void ReturnBrainForState(BrainResetPass&& pass); // 같은 실제 모듈/현재brain0/호출복귀 증빙만 소비하며 후속 설치를 닫는다.
    bool BrainReturnedForState(std::uint32_t owner) const; // 보관한 실제 증빙만 조회하며 현재brain이 바뀌었으면 명시 수명 오류다.

    // 모든 플레이어의 AI brain을 제거한다.
    void RemoveAllBrains() const;
    // 다른 실제 AI 소비자가 같은 현재 토큰을 조회한다. 이 클래스는 brain 메모리를 소유하지 않는다.
    std::uint32_t Brain(std::uint32_t owner) const;
private:
    // 실제 0..8 Player와 little endian DWORD를 조회/기록한다.
    std::span<std::uint8_t> Player(std::uint32_t owner) const;
    // 지정한 플레이어 기록의 DWORD를 읽는다.
    std::uint32_t Read(std::uint32_t owner,std::size_t offset) const;
    // 지정한 플레이어 기록의 offset에 값을 써넣는다.
    void Put(std::uint32_t owner,std::size_t offset,std::uint32_t value) const;
    // 원본 Player+0xc NUL 문자열을 현재 채널 등록 직전에 읽는다.
    std::string_view Name(std::uint32_t owner) const;
    // 효과 callback 뒤에도 같은 원본 전역의 현재 값을 다시 읽는다.
    std::uint32_t LocalOwner() const;
    // 로컬 플레이어가 확정됐는지를 나타내는 현재 전역 값을 읽는다.
    std::uint32_t PlayerKnown() const;
    // 전투 중인지 현재 전역에서 확인한다.
    bool Battle() const;
    // 메타맵 상태인지 현재 전역에서 확인한다.
    bool Metamap() const;
    // 로컬 전송(같은 컴퓨터의 연결)을 쓰는지 확인한다.
    bool LocalTransport() const;
    std::shared_ptr<const RetirementLifetime> retirementLifetime_{std::make_shared<RetirementLifetime>()}; // 증빙보다 실제 모듈이 먼저 소멸한 경우를 식별한다.
    std::array<std::optional<BrainResetPass>,9> returnedBrains_; // owner0은 사용하지 않으며 실제 소비한 정상 복귀 증빙만 보관한다.
    mutable std::size_t activeBrainCalls_{}; // 실제 파괴/반납 callback이 끝나기 전 증빙 재진입을 막는 C++ 호출 대여 수다.
    std::span<std::uint8_t> players_; // 같은 실제9 Player 기록이다.
    std::span<std::uint32_t> allies_; // 한쪽 방향만 바뀔 수 있는 원본81 DWORD다.
    std::span<const std::uint8_t> hidden_; // 0052f81e의 현재9개 숨김 표시다.
    PlayerParticipationState& state_; // 효과 callback 이후에도 다시 읽는 현재 전역이다.
    PlayerParticipationHooks hooks_; // 실제 전송·Chat·생성 소유자 수명 효과다.
    PlayerParticipationReads reads_; // 실제 세션이 바인딩한 현재 전역 getter이며 값형 fixture와 구분한다.
};
}
