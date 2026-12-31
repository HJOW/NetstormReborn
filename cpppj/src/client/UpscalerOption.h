// 1280보다 큰 출력에 쓰는 업스케일링 방법의 설정 키·명령·표시 문구다.
#pragma once
#include <array>
#include <cstdint>
#include <optional>
#include <string>
#include <string_view>

// 게임 클라이언트의 네임스페이스다. 이 파일에는 Upscaler와 그 값 해석 함수가 있다.
namespace netstorm::client {
// 화면을 확대하는 방법이다. 게임이 속도를 보고 스스로 바꾸지 않고 사용자가 옵션에서 고른다(2026-12-28 사용자 지시). (2026-12-31 CP1607)
enum class Upscaler {
    Fsr31, // 여러 화면을 모아 확대하는 FSR 3.1이다. 기본값이며 그래픽 카드를 더 쓴다. 쓸 수 없는 환경에서는 FSR 1.0으로 그린다. (기본값은 2027-01-01 CP1608에 AGENTS 16차 변경으로 바꿨다)
    Fsr1, // 한 화면만 확대하는 FSR 1.0이다. 느린 그래픽 카드에서도 가볍다.
};
inline constexpr std::string_view kUpscalerConfigKey="upscaler"; // options.cfg의 키다. 값은 "fsr1" 또는 "fsr31"이며 dotnetpj와 같다.
inline constexpr std::array<Upscaler,2> kUpscalerChoices{Upscaler::Fsr31,Upscaler::Fsr1}; // 메뉴에 나오는 순서다. 기본값이 먼저 온다.
Upscaler ParseUpscaler(std::string_view value); // 설정 문자열을 해석한다. 대소문자와 앞뒤 공백은 무시하며 누락·무효 값은 기본값 FSR 3.1이다. 지금 쓸 수 있는지는 호출자가 따로 확인한다.
std::string_view UpscalerConfigValue(Upscaler upscaler); // 설정 파일과 명령에 쓰는 값이다.
std::string_view UpscalerName(Upscaler upscaler); // 고유 이름이라 번역하지 않는 메뉴 표기다.
std::string UpscalerTarget(Upscaler upscaler); // 메뉴가 보내는 Tell 대상 문자열을 만든다.
std::optional<Upscaler> ParseUpscalerTarget(std::string_view target); // "Patch1101.SetUpscaler(fsr1|fsr31)"만 해석한다. 다른 대상이면 빈 값이다.
bool IsUpscalerTarget(std::string_view target); // 인자가 틀렸더라도 업스케일링 명령인지다. 틀린 명령이 파일 열기로 넘어가지 않게 한다.
std::string_view UpscalerMenuLabel(std::uint32_t language); // 옵션 메뉴 행의 현재 언어 표기(UTF-8)다. 번호는 원문 언어 번호이며 모르는 번호는 영어다.
}
