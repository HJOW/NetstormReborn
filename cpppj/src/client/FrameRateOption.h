// 출력 프레임의 기본/향상 선택과 저장값·Tell 대상 해석이다. 원본 논리 갱신 주기는 두 모드에서 같다.
#pragma once
#include <array>
#include <optional>
#include <string_view>

namespace netstorm::client { // 게임 규칙·UI 없이 값 해석만 둔다.
// 기본0·향상1의 저장 번호다. 향상은 출력 보간만 추가하고 원본 갱신을 배속하지 않는다.
inline constexpr std::array<int, 2> kFrameQualityChoices{0, 1};
// 세 프로젝트가 공유하는 출력 품질 설정 키다.
inline constexpr std::string_view kFrameQualityConfigKey="frameQuality";
// 원본의 기본 프레임 상한이다(`DAT_005318d8 = 0x4b`).
inline constexpr int kOriginalFrameRate = 75;
// 향상1만 인정하며 누락·잘못된 값·옛 FPS 숫자는 기본0으로 복구한다.
int NormalizeFrameQuality(int configured);
// "Patch1101.SetFrameQuality(0|1)"만 해석한다. 접두/숫자/닫는 괄호가 다르면 빈 값이다.
std::optional<int> ParseFrameQualityTarget(std::string_view target);
// 폐기한 숫자 FPS Tell은 소비하여 옛 메뉴나 직접 명령이 파일 열기로 우회하지 않게 한다.
bool IsLegacyFrameRateTarget(std::string_view target);
}
