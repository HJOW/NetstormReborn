// Native976B와 별개인 복구 원문 자료만 검증하며 파일/World/VM 수명을 시작하지 않는다.
#pragma once
#include "client/LanBattleRoutes.h"
#include "client/ModLanSnapshot.h"
#include <set>

namespace netstorm::client { // 원본 저장의 digest/세대 결합은 별도 파일 거래에 맡긴다.
inline constexpr std::size_t kLanRecoveryCapsuleMaxBytes=8U*1048576U+8192U; // 활성8개 정규화 원문과 제한된 구성/경로/해시의 상한이다.
// 현재 설치 목록과 무관한 한 LAN 전투의 복구 값 사본이다.
struct LanRecoveryCapsule {
    std::shared_ptr<const LanBattleRoutes> routes; // MOD 없는 전투에도 필요한 실제 광고 포트 사본이다.
    std::shared_ptr<const modding::ModLanSnapshot> frozen; // 빈 구성도 명시하며 신뢰 실행 원문은 파일에 넣지 않는다.
    std::uint32_t battleId=0; // 로비에서 합의한 비0 전투 ID다.
    std::uint32_t seed=0; // MOD의 최초32비트 seed이며0도 유효하다. 빈 MOD는0만 쓴다.
    std::set<std::string> faultedIds; // 고정 구성의 부분집합인 로컬 오류 중지 ID다.
};
std::vector<std::uint8_t> EncodeLanRecoveryCapsule(const LanRecoveryCapsule& capsule); // NSLCAP01/v1 정규 little endian 본문과 SHA256을 만든다.
LanRecoveryCapsule DecodeLanRecoveryCapsule(std::span<const std::uint8_t> bytes,const platform::modding::ModValidationSources& validation={},const platform::modding::ModRuntimeSources& trusted={}); // 실제 EXE 배포 자료로 guest AST/원문/구성을 재검증하며 guest를 평가하지 않는다.
} // namespace netstorm::client
