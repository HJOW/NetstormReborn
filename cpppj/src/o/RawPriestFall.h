// 사제 낙하 요청과 0x25b 이벤트의 조건/효과 순서를 복원한다.
#pragma once
#include "o/RawPriestState.h"
#include "o/RawPriestShield.h"
#include "o/RawPathAnimation.h"
#include "o/SquidProcess.h"

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 PriestFallFrames, PriestFallState, PriestFallHooks 등 형식이 있다.
namespace netstorm::o {
class RawFrameAdvance;
class SquidFrame;
// 낙하 처리기가 선택하는 실제 이벤트 번호다. 원본: 004941f0 / CD 0040c880.
inline constexpr std::uint32_t kPriestFallEvent=0x25b;
// 타입별 프레임 선택 입력이다. 실제 공간을 바꾸는 프레임 설정은 훅으로 연결한다.
struct PriestFallFrames {
    std::int32_t falling{}; // 타입 +0x154의 낙하 시작 프레임이다.
    std::int32_t landed{}; // 타입 +0x140의 지면 도착 프레임이다.
};
// 낙하 요청이 권한 효과 직전에 다시 읽는 전역이다.
struct PriestFallState {
    bool authority{true}; // 00540bc4 / CD 00540a2c의 독립 fixture 입력이다.
    const bool* sharedAuthority{}; // 실제 Client의 같은 boss 주소이며 낙하 실행기보다 오래 살아야 한다.
    bool Authority() const { return sharedAuthority ? *sharedAuthority : authority; } // 보호막·프로세스 생성 효과 뒤 현재 권한을 다시 읽는다.
};
// 미복원 공간/소리 효과와 실제 프로세스/보호막을 연결하는 호출 경계다.
struct PriestFallHooks {
    // ensureShield: 사제에게 필요한 보호막을 확보하는 콜백.
    std::function<void(Sid)> ensureShield;
    std::function<bool()> reserveRegular; // new(0x28)의 실패를 공급할 수 있다.
    // addSharedRegular: 공유 커널에 Regular 프로세스를 등록하는 콜백.
    std::function<void(Sid,std::uint32_t,float)> addSharedRegular;
    // unpop: 대상을 공간 등록에서 해제하는 Unpop 콜백.
    // repop: 변경한 대상을 공간에 다시 반영하는 Repop 콜백.
    std::function<void(Sid,std::uint32_t)> unpop,repop;
    std::function<void(Sid,float,float)> sound; // 현재 좌표의 priestFall.wav, flags 0이다.
    // setFrame: 대상의 프레임 번호를 변경하는 콜백.
    std::function<void(Sid,std::int32_t,std::uint32_t)> setFrame; // 004acee0 / CD 004acbc0.
    // advanceFrame: 대상의 애니메이션 프레임을 진행하는 콜백.
    std::function<void(Sid,std::uint32_t,std::uint32_t)> advanceFrame; // 004afc90 / CD 004acce0.
    // clearShield: 사제의 보호막 연결을 해제하는 콜백.
    std::function<void(Sid)> clearShield;
};
// 같은 월드에서 낙하 요청과 주기 이벤트를 실행한다. 일반 사제 Pop 지원을 바꾸지 않는다.
class RawPriestFall {
public:
    // 풀/상태/프레임/지도는 이 객체보다 오래 살아야 하며 지도는 256×256 WORD다.
    RawPriestFall(SidPool& pool,const RawPriestState& priest,std::span<const RiftTypeFrames> frames,
        std::span<const PriestFallFrames> choices,std::span<const std::uint16_t> surfaces,PriestFallState& state,PriestFallHooks hooks);
    // 보호막→공유 이벤트 예약→권한 Unpop(0)/Repop(0x800)→현재 좌표 소리 순서다.
    // 원본: 004941f0 / CD 0040c880. 기존 낙하 예약 중복은 검색하지 않는다.
    void Begin(Sid sid) const;
    // 현재 signed 방향이 J가 아닐 때만 Begin을 호출하고 항상 참을 반환한다.
    // 원본: 사제 vtable +0xc8, 00494e80 / CD 0040d770. 기존 예약 개수는 검사하지 않는다.
    bool TryFall(Sid sid) const;
    // count/payload는 읽지 않는다. 지면이 있으면 0, 없으면 0.1f를 반환한다.
    // 원본: 00494580→00493e60 / CD 0040ccd0→0040c430.
    float Handle(Sid sid,std::uint32_t event,std::uint32_t count,float payload) const;
    // 분배기/효과 어댑터의 같은 월드 연결 검사에 사용한다.
    const SidPool& Pool() const;
private:
    // 원본의 거의 올림 좌표를 유지한다. 지도 밖은 지면 없음이며 비유한 입력은 진단한다.
    bool SurfaceAt(Sid sid) const;
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // priest_: 사제 상태를 조회·변경하는 처리기 또는 사제 경로 여부.
    const RawPriestState& priest_;
    // frames_: 타입별 프레임 자료.
    std::span<const RiftTypeFrames> frames_;
    // choices_: 사제 추락에 사용할 방향별 프레임 선택표.
    std::span<const PriestFallFrames> choices_;
    // surfaces_: 표면 객체의 공간·연결·수명 처리 자료.
    std::span<const std::uint16_t> surfaces_;
    // state_: 낙하 요청이 권한 효과 직전에 다시 읽는 전역이다 (PriestFallState).
    PriestFallState& state_;
    // hooks_: 외부 저장소 조회와 가상 동작을 연결하는 콜백 묶음 (PriestFallHooks).
    PriestFallHooks hooks_;
};
// 실제 사제 vtable의 0x25b를 처리하고 다른 사건은 명시 fallback에 넘긴다.
RegularHandler MakePriestFallHandler(const SidPool& pool,const RawPriestFall& fall,RegularHandler fallback={});
// 실제 사제 vtable의 +0xc8을 연결한다. 다른 walker는 명시 fallback이 있어야 처리한다.
std::function<bool(Sid)> MakePriestFallWalker(const SidPool& pool,const RawPriestFall& fall,
    std::function<bool(Sid)> fallback={});
// 실제 공유 Regular/보호막 생성·조회와 공급된 공간/소리 훅을 합친다.
PriestFallHooks MakePriestFallHooks(SquidProcessHost& host,const RawPriestShield& shield,
    const RawPriestForcefield& lookup,std::function<void(Sid,std::uint32_t)> destroy,PriestFallHooks hooks);
// 0x25b의 시작/도착 지정과 J 진행을 같은 실제 프레임 지정기에 연결한다. 나머지 효과는 공급된 훅을 유지한다.
PriestFallHooks MakePriestFallFrameHooks(const SquidFrame& setter,const RawFrameAdvance& advance,PriestFallHooks hooks);
}
