// 사제 postPop 전체 순서를 조합하며 명시 등록한 일반 Pop/Activate에서도 같은 몸체를 사용한다.
#pragma once
#include "o/RawPriestPostPop.h"
#include "o/RawCarrierPostPop.h"
#include "o/RawPriestState.h"
#include "o/RawPriestShield.h"
#include "o/RawPathAnimation.h"

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 PriestPostPopTailHooks, RawPriestPostPopTail 형식이 있다.
namespace netstorm::o {
// postPop 후반의 외부 효과다. 낙하는 자체 보호막 요청/공간 재등록을 포함하는 별도 몸체다.
// PATCH는 실제 몸체가 도달한 효과만 그 시점에 요구하며, CD는 기존 구성 시 사전 계약을 유지한다(2026-11-04 단위862).
struct PriestPostPopTailHooks {
    std::function<void(Sid)> fall; // 004941f0 / CD 0040c880의 전체 낙하 요청이다.
    std::function<void(Sid)> ensureShield; // 현재 이동 불가 분기에서 보호막을 확보한다.
    std::function<void(Sid)> clearShield; // 이동 가능한 분기에서 현재 보호막을 조회/삭제한다.
};
// 목록/회복 접두→Carrier→현재 지면/프레임→낙하/보호막을 같은 풀에서 실행한다.
// 사용: 직접 호출하거나 SquidPostPop::SetPriestPostPop에 명시 등록한다. 참조 대상은 연결보다 오래 살아야 한다.
class RawPriestPostPopTail {
public:
    // 같은 풀의 실제 모듈·프레임/spot을 연결한다. 프레임은 복사하고 나머지 대상은 더 오래 살아야 한다.
    // 풀/표 크기는 두 판본 모두 효과 전에 거부한다. 훅 누락은 CD만 구성 때 거부하고 PATCH는 도달 시점에 거부한다(단위862).
    RawPriestPostPopTail(SidPool& pool,const RawPriestPostPop& prefix,const RawCarrierPostPop& carrier,
        const RawPriestState& state,std::span<const RiftTypeFrames> frames,std::span<const std::uint8_t> spots,
        PriestPostPopTailHooks hooks);
    // 현재 extra를 Carrier 뒤 다시 읽고 낙하를 요청한 뒤에도 보호막 확보를 실행한다.
    // 원본: 004950f0 / CD 0040c110 전체 wrapper. 낙하/보호막 효과 내부는 연결 대상에 위임한다.
    void PostPop(Sid sid,std::uint32_t flags) const;
    // 일반 Pop의 공간 쓰기 전에 접두의 타입/가상 표/목록 계약을 검사한다.
    void Validate(Sid sid) const;
    // 명시적인 가상 분배 연결에서 다른 월드의 후처리를 섞지 않게 한다.
    const SidPool& Pool() const;
private:
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // prefix_: 사제 목록/회복 예약 접두를 실행한다. 전체 postPop 조합에서도 이 접두를 재사용한다 (RawPriestPostPop).
    const RawPriestPostPop& prefix_;
    // carrier_: 캐리어의 내용물·통행·수명 처리 자료.
    const RawCarrierPostPop& carrier_;
    // state_: 처리 중 조회·갱신하는 상태 (const RawPriestState).
    const RawPriestState& state_;
    // frames_: 타입별 프레임 자료.
    std::vector<RiftTypeFrames> frames_;
    // spots_: 칸별 점유·통행 비트를 읽는 spot 지도.
    std::span<const std::uint8_t> spots_;
    // hooks_: 외부 저장소 조회와 가상 동작을 연결하는 콜백 묶음 (PriestPostPopTailHooks).
    PriestPostPopTailHooks hooks_;
};
// 같은 풀의 실제 보호막 생성/조회에 연결한다. destroy는 가상 +0x10(flags 0), fall은 전체 낙하 경계다.
PriestPostPopTailHooks MakePriestPostPopTailShieldHooks(const SidPool& pool,const RawPriestShield& shield,
    const RawPriestForcefield& lookup,std::function<void(Sid,std::uint32_t)> destroy,std::function<void(Sid)> fall);
}
