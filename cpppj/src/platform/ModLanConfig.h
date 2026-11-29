// LAN 확장의 활성 패키지/신뢰 실행 자료를 고정하고 원본 게임 패킷과 별도인 구성 바이트를 검증한다.
#pragma once
#include "platform/ModRuntime.h"
#include <span>

namespace netstorm::platform::modding { // guest API가 아닌 호스트 간 입장 검사 자료다.
inline constexpr std::uint32_t kModLanVersion = 1; // 단일 플레이 API0.1.0과 독립적인 LAN 확장 버전이다.
inline constexpr std::size_t kModLanMaxConfigBytes = 4096; // 분할 TCP 수신에서도 이 크기 이상을 할당하지 않는다.
inline constexpr std::string_view kModLanMathProfile = "stdlib-fdlibm-js-v0"; // 공통 고정 JS 수학의 정확한 식별자다.
inline constexpr std::string_view kModLanExecution = "peer-local-input-v1"; // 각 참가자의 원래 FIFO로 입력하는 실행 의미다.
// 한 활성 모드의 실제 정규화 원문 식별자이며 소스 자체는 전송하지 않는다.
struct ModLanPackage {
    std::string id; // 공통 소문자 ASCII id다.
    std::string version; // 정확한 세 정수 버전이며 범위 추론을 하지 않는다.
    std::string sha256; // WB 정규화 UTF-8 패키지 전체의 소문자 SHA-256이다.
};
// 검증한 다음 미션 설정을 전투 시작 때 값 사본으로 고정한다.
struct ModLanConfig {
    std::vector<ModLanPackage> packages; // 활성 모드만 ASCII id 순서이며 중복을 허용하지 않는다.
    std::string runtimeSha256; // 실제 신뢰 API/수학 원문 해시이며 빈 활성 목록이면64개의0이다.
    std::string sha256; // 고정된 이진 구성 본문의 SHA-256이다.
};
// 원인 코드는 로컬 UI/봇 진단에만 사용하며 기존 guest 오류 코드를 늘리지 않는다.
struct ModLanMismatch {
    std::string code; // 빈 문자열이면 일치, 아니면 목록/버전/내용/실행 자료 불일치다.
    std::string id; // 해당하는 첫 모드 id이며 실행 자료 불일치면 비어 있다.
};
std::string ModLanSha256(std::string_view bytes); // 호스트의 실제 바이트를 Windows CNG SHA-256으로 해시한다.
ModLanConfig MakeModLanConfig(std::span<const ModPackageResult> enabled, const ModRuntimeSources& trusted); // 검증 사본을 정렬/해시하며 guest나 RNG를 실행하지 않는다.
std::vector<std::uint8_t> EncodeModLanConfig(const ModLanConfig& config); // 본문 뒤32B digest를 붙이고 변경/비정규 구성을 거부한다.
ModLanConfig DecodeModLanConfig(std::span<const std::uint8_t> bytes); // 길이/버전/정렬/해시를 모두 검사한 뒤에만 값 사본을 반환한다.
ModLanMismatch CompareModLanConfig(const ModLanConfig& expected, const ModLanConfig& actual); // 검증된 두 구성을 목록→버전→내용→실행 자료 순서로 대조한다.
} // namespace netstorm::platform::modding
