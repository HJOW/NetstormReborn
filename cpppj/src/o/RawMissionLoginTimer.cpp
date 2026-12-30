// 원본 로그인 종료는 missionPost이면 ready 장벽을 추가하지 않고 사제/타이머 정리를 실행한다.
#include "o/RawMissionLoginTimer.h"
#include <algorithm>
#include <array>
#include <bit>
#include <cmath>
#include <cstdio>
#include <stdexcept>
#include <utility>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 MissionLoginPlayerCounts, RawMissionLoginTimer 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: Need.
namespace {
constexpr std::size_t kPlayerStride=0xb4,kPlayerCount=9; // 같은 실제9 Player의 물리 폭/개수다.
constexpr std::array<std::uint8_t,8> kBeginPacket{1,0x6e,8,0,0,0,0,0x80}; // 보호 PE0052ee72의type/version을 실제version/type배치로 작성하고DWORD80000000을 붙인다.
// 실제로 선택된 경계만 확인한다. inactive 타이머에서 사용하지 않는 효과를 호출하거나 성공으로 채우지 않는다.
template<class Function> const Function& Need(const Function& function,const char* message) {
    if (!function) throw std::logic_error(message);return function;
}
}
// 다른 판본이나 잘린 Player 기록을 원본 정상 입력으로 간주하지 않는다.
MissionLoginPlayerCounts::MissionLoginPlayerCounts(OriginalEdition edition,std::span<const std::uint8_t> players):players_(players) {
    if (edition!=OriginalEdition::Patch1078 || players.size()!=kPlayerCount*kPlayerStride)
        throw std::invalid_argument("로그인 집계의 실제 PATCH9 Player 기록 누락");
}
// 원본 DWORD를 정렬 가정 없이 낮은BYTE부터 읽는다.
std::uint32_t MissionLoginPlayerCounts::Read(std::uint32_t owner,std::size_t offset) const {
    std::uint32_t value{};
    // 네BYTE를 그대로 조립하며 현재 기록에 숨은 부호/참여 추정을 덧붙이지 않는다.
    for (std::size_t byte=0;byte<4;++byte) value|=std::uint32_t(players_[owner*kPlayerStride+offset+byte])<<(byte*8);
    return value;
}
// flags를 읽지 않는 원본 subscriber 집계다. Player0은 포함하지 않는다.
std::uint32_t MissionLoginPlayerCounts::Subscribers() const {
    std::uint32_t count{};
    // 현재1..8의 subscriber만 방문한다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner) if (Read(owner,0x2c)!=0) ++count;
    return count;
}
// 로그인된 것과 별개인 flags2 참여 집계다.
std::uint32_t MissionLoginPlayerCounts::Participating() const {
    std::uint32_t count{};
    // subscriber가 없는 기록의 stale flags는 집계하지 않는다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner) if (Read(owner,0x2c)!=0 && (Read(owner,0x50)&2U)!=0) ++count;
    return count;
}
// disconnected100은 subscriber와flags2가 모두 있을 때만 센다.
std::uint32_t MissionLoginPlayerCounts::Disconnected() const {
    std::uint32_t count{};
    // flags100만 있는 기록을 접속/참여로 추정하지 않는다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner)
        if (Read(owner,0x2c)!=0 && (Read(owner,0x50)&2U)!=0 && (Read(owner,0x50)&0x100U)!=0) ++count;
    return count;
}
// flags2/1/40의 세 조건은 서로 다른 원본 상태다.
std::uint32_t MissionLoginPlayerCounts::Ready() const {
    std::uint32_t count{};
    // Ready40이 켜졌어도 실제 subscriber/참여/로그인이 없으면 제외한다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner)
        if (Read(owner,0x2c)!=0 && (Read(owner,0x50)&2U)!=0 && (Read(owner,0x50)&1U)!=0 && (Read(owner,0x50)&0x40U)!=0) ++count;
    return count;
}
// timeout 뒤 최소 두 명 검사는 Ready와 별개인 flags2/1을 읽는다.
std::uint32_t MissionLoginPlayerCounts::LoggedIn() const {
    std::uint32_t count{};
    // Player0과 subscriber0의 stale 로그인표시는 제외한다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner)
        if (Read(owner,0x2c)!=0 && (Read(owner,0x50)&2U)!=0 && (Read(owner,0x50)&1U)!=0) ++count;
    return count;
}
// 원본 미로그인/미단절 참여자를 Ready/연결 전 기록과 별도로 센다.
std::uint32_t MissionLoginPlayerCounts::Pending() const {
    std::uint32_t count{};
    // 원문의 펼친 여덟 기록과 같은 owner1..8을 현재 값으로 방문한다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner) if (Read(owner,0x2c)!=0 && (Read(owner,0x50)&0x103U)==2U) ++count;
    return count;
}
// 참여 전 연결 중 상태는 flags2 부재만으로 결정한다.
std::uint32_t MissionLoginPlayerCounts::Connecting() const {
    std::uint32_t count{};
    // stale flags와 Player0을 제외하고 실제 subscriber가 있는 기록만 센다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner) if (Read(owner,0x2c)!=0 && (Read(owner,0x50)&2U)==0) ++count;
    return count;
}
// 이름/flags의 별도 사본 목록을 만들지 않고 같은 물리9기록을 조회한다.
std::span<const std::uint8_t> MissionLoginPlayerCounts::Record(std::uint32_t owner) const {
    if (owner>=kPlayerCount) throw std::out_of_range("로그인 진행 Player 범위");return players_.subspan(owner*kPlayerStride,kPlayerStride);
}
// 번역 서식은 실제 공급한 문자열/문자열/정수/문자열 네 인자와 폭/정밀도만 허용한다.
std::string RawMissionLoginTimer::ProgressText(double frameWall,const std::function<std::string(std::string_view)>& translate) const {
    std::string list; // 원본1024BYTE 지역 명단의 첫NUL 앞을 보존한다.
    // subscriber가 있는 owner1..8의 이름 뒤 현재 flags의 상태 문구와 LF를 붙인다.
    for (std::uint32_t owner=1;owner<kPlayerCount;++owner) {
        const auto record=players_.Record(owner);std::uint32_t subscriber{};
        // 정렬되지 않은 같은 subscriber DWORD를 먼저 읽고 없는 기록의 이름을 생략한다.
        for (std::size_t byte=0;byte<4;++byte) subscriber|=std::uint32_t(record[0x2c+byte])<<(8*byte);
        if (!subscriber) continue;
        const auto name=record.subspan(12,32);const auto end=std::find(name.begin(),name.end(),0);if (end==name.end()) throw std::length_error("로그인 진행 이름의 NUL 누락");list.append(reinterpret_cast<const char*>(name.data()),static_cast<std::size_t>(end-name.begin()));
        std::uint32_t flags{};
        // 주소 formatter의 버려지는 지역 결과는 표시하지 않으며 DNS 조회도 추가하지 않는다.
        for (std::size_t byte=0;byte<4;++byte) flags|=std::uint32_t(record[0x50+byte])<<(8*byte);
        const auto key=!(flags&2U) ? ": ~iConnecting~." : !(flags&1U) ? (flags&0x100U ? ": ~iDisconnected~." : ": ~iPending~.") : !(flags&0x40U) ? ": ~iTransferring~." : ": ~iReady~.";
        list+=Need(translate,"로그인 진행 번역 미연결")(key);list+='\n';if (list.size()>=1024) throw std::length_error("로그인 진행 명단1024BYTE 초과");
    }
    const auto difference=state_.end-frameWall; // PE4b6a8b/93은 현재 end와0055b4d8의 차이를 x87에 남긴다.
    const auto bits=(!std::isfinite(difference) || difference>=9223372036854775808.0 || difference< -9223372036854775808.0) ? 0U : static_cast<std::uint32_t>(static_cast<std::int64_t>(difference));
    auto remaining=std::bit_cast<std::int32_t>(bits);if (remaining<0) remaining=0;std::string extra;
    if (remaining<1) extra=Need(translate,"로그인 지연 번역 미연결")("\n\nThere may be Internet traffic, or the Server\nmay have a slow Internet connection which is\ntaking longer than expected. You can abort\nthis game, or continue waiting to get in. Most\ngames reconnect correctly even after long delays.\n$ButtonInstant=Abort,LeaveBattle,3\n");
    std::string_view titleKey="Starting Game"; // 최초 비서버 선택은 제목을 다시 서버 조회로 바꾸지 않는다.
    if (reads_.server()) {
        const auto disconnected=players_.Disconnected(),subscribers=players_.Subscribers(),pending=players_.Pending(),connecting=players_.Connecting(),ready=players_.Ready(); // 원문 bc0/ab0/c50/cf0/b20 순서를 유지한다.
        if (subscribers-disconnected-pending-connecting==ready && std::bit_cast<std::int32_t>(static_cast<std::uint32_t>(state_.timeout)-static_cast<std::uint32_t>(remaining))>10)
            extra=Need(translate,"로그인 강제 시작 번역 미연결")("\n\nSome players are not connected and may\nnot make it back. Press Start to begin now.$ButtonInstant=Start,ServerForceBattleStart,0 ");
        if (reads_.server()) titleKey="Becoming Server"; // 강제 시작 안내의 번역 효과 뒤에만 현재 서버를 다시 읽는다.
    }
    const auto title=Need(translate,"로그인 제목 번역 미연결")(titleKey);const auto pattern=Need(translate,"로그인 진행 서식 번역 미연결")("~.~3%s~*~.\n\n%s\nTime Remaining: ~i%d~.%s");std::size_t argument{};
    // CRT에 미공급 인자를 읽게 하는 번역은 명시 거부하고 %%와 상수 폭/정밀도는 유지한다.
    for (std::size_t at=0;at<pattern.size();++at) if (pattern[at]=='%') {
        if (++at<pattern.size() && pattern[at]=='%') continue;
        // 변환 지정자 앞의 플래그, 너비, 정밀도 문자를 건너뛰어 서식 종류 글자까지 이동한다.
        while (at<pattern.size() && (pattern[at]=='-' || pattern[at]=='+' || pattern[at]==' ' || pattern[at]=='#' || pattern[at]=='0' || pattern[at]=='.' || (pattern[at]>='0' && pattern[at]<='9'))) ++at;
        if (argument>=4 || at==pattern.size() || pattern[at]!=(argument==2 ? 'd':'s')) throw std::invalid_argument("로그인 진행 번역의 네 인자 서식 오류");++argument;
    }
    if (argument!=4) throw std::invalid_argument("로그인 진행 번역의 인자 개수 오류");std::array<char,1024> output{};
    const auto count=std::snprintf(output.data(),output.size(),pattern.c_str(),title.c_str(),list.c_str(),remaining,extra.c_str());if (count<0 || static_cast<std::size_t>(count)>=output.size()) throw std::length_error("로그인 진행 HTML1024BYTE 초과");return std::string(output.data(),static_cast<std::size_t>(count));
}
// 값형 사본 대신 실제 기존 상태 참조와 현재 모드를 빌린다.
RawMissionLoginTimer::RawMissionLoginTimer(OriginalEdition edition,MissionLoginTimerState state,const MissionLoginPlayerCounts& players,
    MissionLoginTimerReads reads,MissionLoginTimerHooks hooks):state_(state),players_(players),reads_(std::move(reads)),hooks_(std::move(hooks)) {
    if (edition!=OriginalEdition::Patch1078 || !reads_.savedGame || !reads_.server || !reads_.mission || !reads_.missionPost ||
        !reads_.initialGeysers || !reads_.checkingAssertions) throw std::invalid_argument("로그인 타이머의 PATCH 현재 모드 조회 누락");
}
// 정지된 게임 시각과 무관한 현재 wall을 별도로 읽는다.
bool RawMissionLoginTimer::Expired() const {
    const auto now=Need(hooks_.wallSeconds,"로그인 실제 벽시각 미연결")(); // 원본은 wall 효과 뒤 같은end를 다시 읽는다.
    return state_.end<=now;
}
// 실제 메세지8BYTE와 쓰기/송신 순서를 유지한다. 송신 효과 뒤의 begin1을 앞당기지 않는다.
void RawMissionLoginTimer::Begin() const {
    if (reads_.checkingAssertions() && !reads_.server()) Need(hooks_.serverAssertion,"로그인 Begin 서버 진단 미연결")();
    state_.end=0.0;Need(hooks_.broadcast,"로그인 Begin 실제 송신 미연결")(kBeginPacket);state_.begin=1;
}
// 요청 phase는 실제 하위004b6350이 다시 바꿀 수 있으므로 마지막에4로 덮어쓰지 않는다.
void RawMissionLoginTimer::Abort() const {
    state_.begin=0;state_.end=0.0;state_.scriptBreak=1;state_.requestPhase=4;
    Need(hooks_.abortBattle,"로그인 Abort 실제 상태 정리 미연결")();Need(hooks_.closeProgress,"로그인 진행 창 해제 미연결")();
}
// missionPost와 Begin은 별개이며 미ready/미만료가 항상 진행 창 대기를 뜻하지 않는다.
void RawMissionLoginTimer::Run(bool start) const {
    if (start) {
        Need(hooks_.log,"로그인 시작 로그 미연결")(MissionLoginTimerLog::TimerStart,"login status timer start\n");
        const auto timeout=Need(hooks_.configInt,"로그인 현재 설정 미연결")("loginTimeout"); // 원본 stack local의 선택된 정수값이다.
        state_.timeout=timeout;const auto now=Need(hooks_.wallSeconds,"로그인 실제 벽시각 미연결")(); // 설정 저장 뒤 실제 wall 효과를 수행한다.
        state_.end=static_cast<double>(timeout)+now;return;
    }
    if (state_.end==0.0) return;
    if (!reads_.savedGame()) state_.clock=Need(hooks_.clock,"로그인 실제 CRT 시각 미연결")();
    bool serverBranch=true; // 연결 조회 효과가 서버 모드를 바꾸면 원문 재조회 결과로 서버 사슬을 선택한다.
    if (!reads_.server()) {
        if (!Need(hooks_.connection,"로그인 현재 서버 연결 조회 미연결")(9)) { Abort();return; }
        if (!reads_.server()) { Need(hooks_.remoteStatus,"로그인 실제 원격 상태 요청 미연결")(9,0,0);serverBranch=false; }
    }
    if (serverBranch) {
        bool begin=true; // 미ready/미만료이면 Begin만 생략하고 아래 실제 missionPost 종료 판정으로 간다.
        if (state_.begin==0) {
            const auto dropped=players_.Disconnected();const auto subscribers=players_.Subscribers();const auto ready=players_.Ready(); // 원본 bc0→ab0→b20 순서다.
            if (subscribers-dropped!=ready) {
                if (!Expired()) begin=false;
                else if (players_.LoggedIn()<2 && !reads_.savedGame()) { Abort();return; }
            }
        }
        if (begin) Begin();
    }
    if (reads_.missionPost() || state_.begin!=0) {
        if (!reads_.savedGame()) {
            if (!reads_.mission()) Need(hooks_.initializeGeneral,"로그인 일반 전투 초기화 부모 미연결")();
            if (reads_.initialGeysers() && !reads_.mission()) {
                Need(hooks_.log,"일반 초기 간헐천 로그 미연결")(MissionLoginTimerLog::Status,"Creating initial geysers\n");Need(hooks_.createInitialGeysers,"일반 초기 간헐천 실제 부모 미연결")();Need(hooks_.log,"일반 초기 간헐천 완료 로그 미연결")(MissionLoginTimerLog::Status,"Done\n");
            }
        }
        Need(hooks_.log,"로그인 사제 상태 로그 미연결")(MissionLoginTimerLog::Status,"Seting Priest State\n");
        // 같은 현재 Player/사제 상태의 실제 owner1..8을 원본 순서로 재조회한다.
        for (std::uint32_t owner=1;owner<9;++owner) Need(hooks_.priestRefresh,"로그인 실제 사제 상태 재설정 미연결")(owner);
        Need(hooks_.log,"로그인 상태 완료 로그 미연결")(MissionLoginTimerLog::Status,"Done\n");
        state_.begin=0;state_.scriptBreak=0;Need(hooks_.saveReconnect,"로그인 실제 재접속 저장 경계 미연결")();
        state_.end=0.0;Need(hooks_.closeProgress,"로그인 진행 창 해제 미연결")();
        Need(hooks_.log,"로그인 카메라 로그 미연결")(MissionLoginTimerLog::Status,"Moveing Camera\n");
        if (!reads_.missionPost()) Need(hooks_.resetCamera,"로그인 실제 카메라 초기화 미연결")();
        Need(hooks_.log,"로그인 상태 완료 로그 미연결")(MissionLoginTimerLog::Status,"Done\n");return;
    }
    Need(hooks_.progress,"로그인 일반 진행 창 꼬리004b68d6은 아직 미연결")();
}
}
