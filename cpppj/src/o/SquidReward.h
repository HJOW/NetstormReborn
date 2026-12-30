// 삭제/해체 보상(패치 0044c2f0 ↔ CD 004626d0): 비용 곡선·소유자 비율·SP 지급·AI 지갑·샘 풀을 복원한다.
#pragma once
#include "o/RawCheckingFlag.h" // 원문 checking의 현재 DWORD 뷰와 독립 입력을 구별한다.
#include "o/SidPool.h"
#include "o/SpStore.h"
#include "o/SquidPostPop.h"
#include <array>
#include <functional>
#include <span>
#include <string_view> // TYPE HP의 원문 식/파일을 실제 진단 장치에 빌린다.

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 SquidRewardTypes, SquidRewardState, SquidRewardHooks 등 형식이 있다.
namespace netstorm::o {
// 원본 타입 번호 전역의 실제 초기값이다(두 PE 공통). 이름은 `--dump-types`의 타입 이름이다.
struct SquidRewardTypes {
    std::uint32_t none{164};         // altar(DAT_005412e8): 보상 대상이 아니며 개수 곡선이 하나 줄어든다.
    std::uint32_t dais{165};         // dais(DAT_005412ec): altar와 같이 개수가 하나 줄어든다.
    std::uint32_t silent{147};       // rainBlocker(DAT_005412a4): 삭제 보상에서는 제외, 해체 보상에서는 포함.
    std::uint32_t alias{150};        // growingRainBlocker(DAT_005412b0): 비용을 rainBlocker 것으로 대체하며 해체 환불은 0.
    std::uint32_t fullValue{154};    // nugget(DAT_005412c0): 해체 환불 비용에 1/4 배율을 곱하지 않는다.
    std::uint32_t priest{158};       // priest(DAT_005412d0): 디버그 플래그가 켜지면 최대 HP를 1/4로 본다.
};
// 보상 계산이 읽거나 갱신하는 판본별 전역과 AI 지갑이다. 패치 주소/CD 주소는 괄호에 둔다.
struct SquidRewardState {
    // types: 타입 번호로 속성·플래그를 조회하는 타입 표.
    SquidRewardTypes types;
    std::uint32_t percent{25};           // 삭제 보상 비율(DAT_005424bc / CD 005395d0). 전투 초기화가 25로 정한다.
    std::int32_t geyserPool{};           // 보상하지 않은 가치의 누적(DAT_00595088 / CD 00512110). 샘 생성 비교에 쓰인다.
    bool fixedSpA{},fixedSpB{};          // SP를 고정값으로 만드는 두 전역(DAT_00594fb8,DAT_005c85a4 / CD 00540a1c,00518904).
    bool halfHealthMode{};               // 해체 환불을 HP 절반 미만에서 0으로 만드는 전역(DAT_00594fbc / CD 00540a20).
    const bool* sharedHalfHealthMode{}; // 실제 Session은 같은 World의 현재00594fbc 전투 모드를 빌리며 독립 fixture는 기존 bool을 유지한다.
    bool HalfHealthMode() const { return sharedHalfHealthMode ? *sharedHalfHealthMode : halfHealthMode; } // 환불의 HP 절반 관문에서 현재 모드를 읽는다. 메뉴와 실제 보상이 같은 값 원천을 사용한다.
    bool aiMirrorDisabled{};             // AI 지갑 갱신을 끄는 전역(DAT_00594fc8 / CD 00540a24).
    bool walletClamp{};                  // 지갑을 0x4a6 이상으로 올리는 객체 조건(DAT_005634a0->+0x68 / CD 00549a08->+0x68).
    bool priestQuarterHp{};              // priest 최대 HP 1/4 전역(DAT_005ca8f0 / CD 00511c90).
    RawCheckingFlag debugAsserts{};                 // 패치 0049fce0의 디버그 assert 전역(DAT_005e4794). 켜지면 위반 입력을 거부한다.
    std::array<std::int32_t,kPlayerCount+1> aiWallet{}; // 독립 값형/CD 재생의 지갑이다. 실제 PATCH Session은 BindPatchWallet로 같은 brain+2d8에 연결한다.
    float cdLocalSp{};                   // CD판 로컬 SP 전역(005120d4). 패치판은 ScrambledSpStore를 쓴다.
    std::uint32_t* sharedPercent{};std::int32_t* sharedGeyserPool{}; // 실제25비율과 같은 signed 자원 DWORD를 빌린다.
    std::uint32_t& Percent() { return sharedPercent ? *sharedPercent : percent; } // 현재 비율을 원문 위치에서 읽는다.
    const std::uint32_t& Percent() const { return sharedPercent ? *sharedPercent : percent; } // 값형 fixture는 기존 값을 사용한다.
    std::int32_t& GeyserPool() { return sharedGeyserPool ? *sharedGeyserPool : geyserPool; } // 삭제 효과 뒤에도 같은 현재 자원을 읽는다.
    const std::int32_t& GeyserPool() const { return sharedGeyserPool ? *sharedGeyserPool : geyserPool; } // 다른 타입의 ref로 변환하지 않는다.
    const bool* sharedPriestQuarterHp{}; // 실제005ca8f0을 빌리며 독립 fixture만 기존 bool을 쓴다.
    bool PriestQuarterHp() const { return sharedPriestQuarterHp ? *sharedPriestQuarterHp : priestQuarterHp; } // 원문 최대HP 조회 시점의 현재 약화 값을 읽는다.
    // 실제 Session은 0049fce0/CD00444720이 1/4 비교에 읽는005412d0/CD0051cbbc 현재 사제 TYPE DWORD를 빌린다.
    // 비어 있으면 독립 fixture의 types.priest 값을 쓴다. (2026-11-04 단위862: 사제 회복 분자의 현재 TYPE 연결과 함께 추가했다.)
    const std::uint32_t* sharedPriestType{};
    // 최대HP 조회 시점의 현재 사제 TYPE 번호를 읽는다. 사본을 보관하지 않는다(단위862 추가).
    std::uint32_t PriestType() const { return sharedPriestType ? *sharedPriestType : types.priest; }
    const std::uint32_t* sharedAltarType{};const std::uint32_t* sharedDaisType{}; // 실제005412e8/005412ec의 현재 장기 owner이며 독립 구성은 기존 types 사본을 쓴다.
    const std::uint32_t* sharedSilentType{};const std::uint32_t* sharedAliasType{}; //005412a4/005412b0의 현재 일반/성장 레인 바리케이드 TYPE다.
    const std::uint32_t* sharedNuggetType{}; //005412c0의 현재 너겟 TYPE이며 TYPE float 비용과 별개다.
    std::uint32_t AltarType() const { return sharedAltarType ? *sharedAltarType : types.none; } // 현재 보상 제외·개수 보정·다이스 최대HP의 제단 번호다.
    std::uint32_t DaisType() const { return sharedDaisType ? *sharedDaisType : types.dais; } // 현재 HP 예외/개수 보정의 다이스 번호다.
    std::uint32_t SilentType() const { return sharedSilentType ? *sharedSilentType : types.silent; } // 삭제 보상 제외와 성장형 비용 별칭을 같은 현재 번호로 판단한다.
    std::uint32_t AliasType() const { return sharedAliasType ? *sharedAliasType : types.alias; } // 가상Count 뒤의 현재 성장형 제외를 조회한다.
    std::uint32_t NuggetType() const { return sharedNuggetType ? *sharedNuggetType : types.fullValue; } // 현재 너겟만 환불 단가의1/4 배율을 생략한다.
    const bool* sharedFixedSpA{}; // 실제 Client의 bool fort 모드이며 독립 입력은 기존 fixedSpA를 쓴다.
    const std::uint32_t* sharedFixedSpB{}; // 실제 Client의 현재 editor DWORD이며 bool 임시값을 빌리지 않는다.
    bool FixedSpA() const { return sharedFixedSpA ? *sharedFixedSpA : fixedSpA; } // SP 가산 관문의 현재 fort 모드를 조회한다.
    // 아래 네 장치는 원본에 없는 11.01 추가이며 비어 있으면 원래 계산 그대로다. 21차 캠페인만 연결한다. (2026-12-30 CP1595: 21차 캠페인)
    std::function<bool(Sid)> excluded; // 참인 객체는 삭제·회수 보상과 간헐천 자원을 만들지 않는다.
    std::function<double(Sid)> hitPointScale; // 그 유닛의 최대 HP에 곱할 배율이다.
    std::function<std::int32_t(Sid)> invested; // 건설 뒤에 그 유닛에 더 들어간 돈이다. 회수 금액은 건설 가격에 이 값을 더한 돈의 25%다. (2026-12-30 CP1601: 21차 조정)
    std::function<std::int32_t(std::uint32_t,std::int32_t)> price; // TYPE의 원래 정수 가격을 받아 이 월드에서 쓸 가격을 돌려준다.
    bool FixedSpB() const { return sharedFixedSpB ? *sharedFixedSpB!=0 : fixedSpB; } // SP 고정/정책 setter의 현재 editor를 조회한다.
};
// 객체 보상 외부 동작과 저장소 조회를 연결하는 콜백 묶음이다.
struct SquidRewardHooks {
    std::function<std::int32_t(Sid)> virtualCount; // 파생 객체의 vtable +0x80. 비어 있으면 base(상태 상위 3비트)를 쓴다.
    std::function<void()> refreshSp;               // SP 표시 갱신(0043dad0 / CD 004ee9d0). 표시 효과이므로 비어 있어도 된다.
};
// 한 번의 보상 계산 결과다. applied가 거짓이면 아무 상태도 바뀌지 않았다.
struct SquidRewardResult {
    // applied: 요청한 보상이나 상태 변경이 적용됐는지.
    bool applied{};
    std::int32_t cost{},refund{}; // 정수 비용과 지급액. 지급액은 소유자가 0이면 0이다.
};
// HP·SP·지갑 변경을 공유 객체 상태와 장부에 반영하는 처리기이다.
class SquidReward {
public:
    // 풀/타입/장부는 호출자가 소유한다. 패치판은 SP 저장소가 필요하고 CD판은 필요 없다.
    SquidReward(SidPool& pool,std::span<const RiftTypeRecord> types,SquidPostPopState& bookkeeping,
        SquidRewardState& state,ScrambledSpStore* store,SquidRewardHooks hooks={});
    // 실제 PATCH 월드의 주소가 고정된 TYPE 표를 빌린다. 호출자는 표를 더 오래 유지하고 재할당하지 않아야 한다.
    // 빈 표는 생성 시 소유한 사본으로 복귀한다. 독립 재생과 CD의 기존 계약은 그대로 유지한다(단위863).
    void BindCurrentTypes(std::span<const RiftTypeRecord> types);
    void BindHitPointDiagnostics(std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion); // 공유 TYPE HP의 선택된 원문 진단만 실제 Client 서비스에 연결한다.
    // PATCH 별도 정수 비용표의 최초 로딩 기록을 빌린다. 표는 변경/재할당 없이 더 오래 살아야 하며 빈 표는 생성 시 비용 사본으로 복귀한다.
    void BindLoadedCosts(std::span<const RiftTypeRecord> types);
    // 상태를 바꾸지 않고 비용/지급액을 계산한다. 손상 입력은 여기서 거부한다.
    SquidRewardResult Plan(Sid sid,std::uint32_t recipient,bool salvage) const;
    // 0044c2f0 / 004626d0. salvage는 원본 세 번째 인자로, 거짓이면 삭제 보상 비율, 참이면 남은 HP 비례 환불이다.
    SquidRewardResult Refund(Sid sid,std::uint32_t recipient,bool salvage);
    // 패치판 정수 비용 표(DAT_0059ab50)의 디코딩 값이다. 로더가 ftol(cost + 번호*23)을 저장하고 읽을 때 번호*23을 뺀다.
    std::int32_t TypeCostUnits(std::uint32_t type) const;
    // 삭제 장부가 같은 풀/장부를 쓰는지 확인하기 위한 연결 대상이다.
    const SidPool& Pool() const;
    // 연결 확인을 위해 이 보상 계산이 쓰는 삭제 장부를 돌려준다.
    const SquidPostPopState& Bookkeeping() const;
    // 원본 vtable +0x80을 물은 횟수다. 기계어 대조에서 호출 순서와 횟수를 확인하는 진단 값이다.
    std::uint32_t VirtualCountCalls() const;
    // 004adcb0/004aed30와 0049fce0/00444720: 회복 예약도 사용하는 객체/타입의 최대 HP다.
    // 현재 HP와 구별하며 사제 1/4 모드 및 dais 부류를 그대로 적용한다.
    std::int32_t MaxHitPoints(Sid sid) const;
    // 타입 번호의 최대 HP 값을 돌려준다.
    std::int32_t TypeHitPoints(std::uint32_t type) const;
    // 004adc60/004aecf0: HP가 있는 객체인지 판단한다. dais 부류(flags2 0x400000)는 객체의 abstract 비트가, 그 밖에는 타입 flags1 0x10이 정한다.
    // 건설 배치도 HP를 쓰기 전에 이 판정을 부른다. (2026-10-10 건설 배치 연결을 위해 공개했다.)
    bool HasHitPoints(Sid sid) const;
    // 0044c240/CD00462610: 메뉴가 이미 보존한 명시 타입/가상 개수를 현재 HP와 조합해 환불만 계산한다.
    // SP 지급이나 새 가상 개수 조회를 수행하지 않으며 실제 메뉴 callback 순서 보존에 사용한다.
    std::int32_t SalvageRefund(Sid sid,std::uint32_t type,std::int32_t count) const;
    // 패치 0040eec0/0041df80 및 CD 00414680: 소유자의 SP에 delta를 더하고 AI 지갑과 SP 표시를 갱신한다.
    // 음수 delta는 차감이다. SP 고정 모드에서는 delta 대신 고정값과의 차이가 쓰인다. (2026-10-10 건설 비용 차감 연결을 위해 공개했다.)
    void AddSp(std::uint32_t owner,float delta);
    // 패치 00413bb0: SP를 바꾸기 전 너겟 내용물 삭제가 별도로 수행하는 AI 지갑 정수 가산이다.
    // 기존 지갑 비활성/부착/최솟값·DWORD 감김 규칙을 사용하며 SP 표시/난수를 갱신하지 않는다.
    void CreditWallet(std::uint32_t owner,std::int32_t amount);
    // PATCH 실제 세션의00413bb0을 연결한다. 이후 모든 지갑 가산은 이 몸체를 쓰며 값형 부착/지갑 배열과 동기화하지 않는다.
    void BindPatchWallet(std::function<void(std::uint32_t,std::int32_t)> credit);
private:
    // vtable +0x80의 개수. 훅이 있으면 파생 구현이고 없으면 base의 상태 상위 3비트다.
    std::int32_t Count(Sid sid) const;
    // 0044b220 / CD 004147c0. 판본별 부동소수 순서로 비용 곡선을 계산한 뒤 0방향으로 절삭한다.
    std::int32_t CostCurve(std::uint32_t type,std::int32_t count) const;
    // 0043cb30 / CD 00414830. 해체 환불용 float 비용이다(nugget 외에는 1/4). extra는 건설 뒤에 더 들어간 돈이며 원래 규칙에서는 0이다.
    float SalvageCost(std::uint32_t type,std::int32_t count,std::int32_t extra) const;
    // AI가 부착된 소유자의 지갑(AI 객체 +0x2d8)에 정수 금액을 더한다. SP 가산이 함께 부른다.
    void AddWallet(std::uint32_t owner,std::int32_t amount);
    // 객체 슬롯의 raw 바이트를 읽기 전용으로 돌려준다.
    std::span<const std::uint8_t> Raw(Sid sid) const;
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // types_: 타입 번호로 속성·플래그를 조회하는 타입 표.
    std::vector<RiftTypeRecord> types_;
    // 실제 PATCH 월드의 현재 TYPE 표다. 독립 구성에서는 비어 있고 types_ 사본을 사용한다.
    std::span<const RiftTypeRecord> currentTypes_;
    // 실제 Client의 불변 GameAssets 표다. 현재 TYPE와 Session 교체 뒤에도 로딩 비용 캐시 초기값을 구별한다(단위865).
    std::span<const RiftTypeRecord> loadedCostTypes_;
    // 조회 시점마다 현재 표를 선택한다. TYPE 번호는 실제 역참조 위치에서 범위를 검사한다.
    std::span<const RiftTypeRecord> CurrentTypes() const;
    // 현재 표의 지정 TYPE 기록을 읽고 물리 범위 밖 번호는 예외로 보고한다.
    const RiftTypeRecord& TypeRecord(std::uint32_t type) const;
    // bookkeeping_: 객체 종류·소유자별 등록 목록과 개수를 관리하는 장부.
    SquidPostPopState& bookkeeping_;
    // state_: 보상 계산이 읽거나 갱신하는 판본별 전역과 AI 지갑이다. 패치 주소/CD 주소는 괄호에 둔다 (SquidRewardState).
    SquidRewardState& state_;
    // store_: 패치판이 플레이어별 SP를 32개의 9칸 DWORD 배열에 흩뿌려 보관하는 방식이다 (ScrambledSpStore).
    ScrambledSpStore* store_{};
    // hooks_: 외부 저장소 조회와 가상 동작을 연결하는 콜백 묶음 (SquidRewardHooks).
    SquidRewardHooks hooks_;
    std::function<void(std::string_view,std::string_view,std::uint32_t)> hitPointAssertion_; // 현재 TYPE HP 진단 장치이며 자기 연결 교체 중에도 선택한 callable은 복사해 보존한다.
    std::function<void(std::uint32_t,std::int32_t)> creditWallet_; // 실제 PATCH의 현재 Player/brain 지갑 처리기다. 미연결 독립 재생은 기존 값형 경로를 유지한다.
    // virtualCalls_: 가상 호출.
    mutable std::uint32_t virtualCalls_{};
};
}
