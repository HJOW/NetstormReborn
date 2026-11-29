// 공통 모드 API v0.1.0의 이름과 한도다. shared/modding/v0/contract.json과 집중 검사로 대조한다.
#pragma once
#include <array>
#include <cstddef>
#include <cstdint>
#include <string_view>

namespace netstorm::platform::modding { // 게임 Raw 형식을 드러내지 않는 모드 실행 경계다.
// 패키지와 실행기가 정확히 일치시켜야 하는 API 버전이다.
inline constexpr std::string_view kApiVersion = "0.1.0";
// 모드에 공개하는 최상위 이름이다. 순서도 기준 구현과 같다.
inline constexpr std::array<std::string_view, 10> kRootNames{"apiVersion", "modId", "on", "off", "getState", "getPlayers", "getSelection", "randomInt", "log", "commands"};
// 원래 입력으로 번역하는 공개 명령 이름이다.
inline constexpr std::array<std::string_view, 7> kCommandNames{"click", "pressKey", "selectPriest", "nextUnit", "produceBridge", "repeatProduction", "rotatePiece"};
// 공개 사건 종류다. 실제 발행 우선순위는 시작→결과→tick→종료다.
inline constexpr std::array<std::string_view, 4> kEventNames{"sessionStart", "tick", "sessionEnd", "commandResult"};
// 문자 및 방향 가상 키의 허용 이름이다.
inline constexpr std::array<std::string_view, 17> kKeyNames{"p", "r", "n", "h", "q", "w", "a", "s", "z", "x", "e", "d", "c", "ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown"};
// JS/호스트가 공통으로 사용하는 오류 코드다.
inline constexpr std::array<std::string_view, 13> kErrorCodes{"invalidArgument", "unsupportedVersion", "invalidPackage", "moduleNotFound", "permissionDenied", "quotaExceeded", "noSession", "staleSession", "inputBlocked", "queueFull", "scriptError", "timeLimit", "disposed"};
// 설치 가능한 모드 수의 상한이다.
inline constexpr std::size_t kMaxInstalledMods = 8;
// 정규화 패키지 UTF-8 바이트 상한이다.
inline constexpr std::size_t kMaxPackageBytes = 1048576;
// 모듈 원문 하나의 UTF-8 바이트 상한이다.
inline constexpr std::size_t kMaxModuleBytes = 262144;
// 패키지 안 모듈 수의 상한이다.
inline constexpr std::size_t kMaxModules = 32;
// 모드 한 인스턴스의 구독 수 상한이다.
inline constexpr std::size_t kMaxHandlers = 32;
// 한 사건이 만들 수 있는 명령 수다.
inline constexpr std::size_t kMaxCommandsPerEvent = 8;
// 한 결과 사건에 담는 원래 요청 결과 수다.
inline constexpr std::size_t kMaxCommandResultsPerEvent = 16;
// 한 등록/사건의 로그 수 상한이다.
inline constexpr std::size_t kMaxLogsPerEvent = 8;
// 로그 본문 UTF-16 code unit 수 상한이다.
inline constexpr std::size_t kMaxLogCharacters = 1024;
// 사건/출력 JSON의 UTF-8 바이트 상한이다.
inline constexpr std::size_t kMaxMessageBytes = 65536;
// 등록 또는 사건 한 번의 단조 시계 제한이다.
inline constexpr std::uint32_t kTimeLimitMilliseconds = 1000;
// 런타임별 강제 힙 예산이다.
inline constexpr std::size_t kQuickJsMemoryBytes = 16777216;
// 런타임별 강제 네이티브 스택 예산이다.
inline constexpr std::size_t kQuickJsStackBytes = 262144;
// tick의 게임 시각 간격이다. 벽시각을 사용하지 않는다.
inline constexpr std::uint32_t kTickGameSeconds = 1;
} // namespace netstorm::platform::modding
