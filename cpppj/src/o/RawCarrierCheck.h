// Carrier의 가상 +0xcc 지면 조회를 복원하고 실제 사제 +0xc8 분배와 합성한다.
#pragma once
#include "o/RawCarrierPostPop.h"
#include "o/RawPriestSpawn.h"

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 RawCarrierCheck 형식이 있다.
namespace netstorm::o {
// 타입/지면이 허용할 때만 walker 낙하를 요청하는 조회 객체다. 상태/HP는 자체 조건이 아니다.
class RawCarrierCheck {
public:
    // 표는 참조하며 생성 뒤에도 현재 genus/spot을 읽는다. 참조와 낙하 함수 대상은 더 오래 살아야 한다.
    RawCarrierCheck(const SidPool& pool,std::span<const RiftTypeRecord> types,std::span<const std::uint8_t> spots,
        std::function<bool(Sid)> fallWalker);
    // genus & 0x320000이면 즉시 거짓, 거의 올림 spot & 6이면 거짓, 그 외에는 +0xc8의 0 아님을 반환한다.
    // 원본: 00426fc0 / CD 004e50d0. 사제의 실제 genus 0x210000은 좌표/낙하를 읽지 않고 제외된다.
    bool Check(Sid sid) const;
    // 실제 postPop/생성 연결에서 다른 월드의 풀 혼합을 거부한다.
    const SidPool& Pool() const;
private:
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    const SidPool& pool_;
    // types_: 타입 번호로 속성·플래그를 조회하는 타입 표.
    std::span<const RiftTypeRecord> types_;
    // spots_: 칸별 점유·통행 비트를 읽는 spot 지도.
    std::span<const std::uint8_t> spots_;
    // fallWalker_: 통행 조건을 잃은 이동 유닛의 추락 처리를 호출하는 콜백.
    std::function<bool(Sid)> fallWalker_;
};
// postPop의 +0xcc만 실제 조회로 바꾸며 지면 소유/공통 장부 경계는 유지한다.
CarrierPostPopHooks MakeCarrierCheckPostPopHooks(const SidPool& pool,const RawCarrierCheck& check,CarrierPostPopHooks hooks);
// 사제 나선 생성의 genus 래퍼 다음 +0xcc만 같은 실제 조회로 연결한다.
PriestSpawnHooks MakeCarrierCheckSpawnHooks(const SidPool& pool,const RawCarrierCheck& check,PriestSpawnHooks hooks);
}
