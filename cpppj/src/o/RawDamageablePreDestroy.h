// Damageable의 붕괴/폭발·해방 소리 접두와 공통 삭제 호출을 복원한다.
#pragma once
#include "o/RawCarrierPreDestroy.h"

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 DamageableSound, DamageableSoundEvent, DamageablePreDestroyState 등 형식이 있다.
namespace netstorm::o {
// 피해를 받는 객체가 내는 소리의 종류(붕괴, 폭발, 사제 해방)이다.
enum class DamageableSound { Collapse,Explosion,PriestFree };
// 피해가능객체 소리 발생한 동작의 대상과 인자를 기록하는 이벤트이다.
struct DamageableSoundEvent {
    // sound: 소리.
    DamageableSound sound{};
    float x{},y{}; // Collapse/Explosion은 현재 raw 좌표다. PriestFree는 전역 소리의 0 인자다.
};
// 피해가능객체 전처리 삭제 처리 중 조회·갱신하는 상태 묶음이다.
struct DamageablePreDestroyState {
    std::uint32_t priestType{158}; // 005412d0 / CD 0051cbbc: 종속 kind WORD와 비교하는 DWORD다.
    const std::uint32_t* sharedPriestType{}; // Native의 실제005412d0을 같은 Client owner에서 빌린다.
    std::uint32_t PriestType() const { return sharedPriestType ? *sharedPriestType:priestType; } // 각 현재 내용물 비교에서 사제 TYPE를 다시 읽는다.
};
// 피해가능객체 전처리 삭제 외부 동작과 저장소 조회를 연결하는 콜백 묶음이다.
struct DamageablePreDestroyHooks {
    std::function<void(Sid)> collapse; // 004605f0 / CD 00454800: 붕괴 효과의 하위 몸체다.
    std::function<void(Sid)> explosion; // 004605d0 / CD 004547d0: 폭발 효과의 하위 몸체다.
    std::function<void(const DamageableSoundEvent&)> sound; // 좌표 소리와 전역 priestFree 소리의 요청 경계다.
    std::function<void(Sid)> releaseContained; // 권한·flags 조건 뒤 해방 몸체다. MakeDamageableReleaseHooks로 실제 순회/요청을 연결한다.
    std::function<void(Sid,std::uint32_t)> validateBase; // 공통 장부/깊이/후속 공간 효과의 순수 사전 검사다.
    std::function<void(Sid,std::uint32_t)> base; // 004b0950 / CD 004add20: 같은 flags의 공통 preDestroy다.
};
// Damageable의 붕괴/폭발·해방 소리 접두와 공통 삭제 호출을 복원한다.
class RawDamageablePreDestroy {
public:
    // 공간 자료는 256×256 바이트다. 풀·전역·공간·훅 대상은 더 오래 살아야 한다.
    RawDamageablePreDestroy(SidPool& pool,std::span<const std::uint8_t> spots,const ContainedFinderState& finderState,
        const DamageablePreDestroyState& state,DamageablePreDestroyHooks hooks);
    // 자산 상태/타입과 연결된 공통 경계를 효과 전에 검사한다.
    void EnableNativeBody(); // 실제 PATCH 장기 owner만 원문 위치의 검사/효과를 선택하며 typed 선검사를 추가하지 않는다.
    // 삭제 전 처리를 하기 전에 자산 상태, 타입, 연결된 경계를 검사한다.
    void Validate(Sid sid,std::uint32_t flags) const;
    // 0044b4b0 / CD 004615e0. extra&9는 첫 진입에서만 검사하고 공통 body는 항상 호출한다.
    void PreDestroy(Sid sid,std::uint32_t flags) const;
    void PreDestroyNative(Sid sid,std::uint32_t flags,const std::function<void(Sid)>& releaseContained) const; //44b4b0의현재extra/효과/후행Spot/해방/공통부모만실행하며typedValidate를선행하지않는다.
    // 같은 풀의 Carrier 연결에 사용한다.
    const SidPool& Pool() const;
private:
    void RunPreDestroy(Sid sid,std::uint32_t flags,const std::function<void(Sid)>& releaseContained,bool native) const; //typed선검사뒤또는Native진입뒤같은실제효과순서를공유한다.
    // raw 현재 좌표에 단정도 0.9999를 더한 뒤 0 방향 절삭해 spot을 읽는다.
    std::uint8_t Spot(Sid sid) const;
    std::uint8_t SpotNative(Sid sid) const; //원문은Y절삭/왼쪽8비트감김뒤X를더한현재flatBYTE물리만선택한다.
    // 각 효과 뒤 현재 좌표 비트를 다시 읽어 위치 소리 요청을 만든다.
    void SoundAt(Sid sid,DamageableSound sound) const;
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // spots_: 칸별 점유·통행 비트를 읽는 spot 지도.
    std::span<const std::uint8_t> spots_;
    // finderState_: 검색기 상태.
    const ContainedFinderState& finderState_;
    // state_: 처리 중 조회·갱신하는 상태 (const DamageablePreDestroyState).
    const DamageablePreDestroyState& state_;
    bool nativeBody_{}; // 명시 실제 Native owner의 선택이며 독립 typed의 기존 계약은 기본false다.
    // hooks_: 실제 외부 효과와 같은 공통 부모이며 장기 Native 장치는 Session을 캡처하지 않는다.
    DamageablePreDestroyHooks hooks_;
};
// Carrier의 Damageable 경계만 같은 풀의 실제 접두/공통 호출로 교체한다.
CarrierPreDestroyHooks MakeDamageablePreDestroyHooks(const SidPool& pool,const RawDamageablePreDestroy& damageable,CarrierPreDestroyHooks hooks);
}
