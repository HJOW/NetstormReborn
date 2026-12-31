// 업스케일링 방법의 값 해석이다. 원본에 없는 설정이라 번역 문구도 여기에 둔다(dotnetpj UpscalerOption.cs와 같은 문구). (2026-12-31 CP1607)
#include "client/UpscalerOption.h"
#include "o/OriginalText.h"

// 게임 클라이언트의 네임스페이스다. 이 파일은 업스케일링 방법의 해석을 담는다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 상수다: kTargetPrefix.
namespace { constexpr std::string_view kTargetPrefix="patch1101.setupscaler("; /* 선택 명령의 소문자 접두다. */ }
Upscaler ParseUpscaler(std::string_view value) {
    constexpr std::string_view kBlank=" \t\r\n"; // 앞뒤에서 버리는 글자다.
    const auto first=value.find_first_not_of(kBlank);if (first==std::string_view::npos) return Upscaler::Fsr31;
    return o::AsciiLower(value.substr(first,value.find_last_not_of(kBlank)-first+1))==UpscalerConfigValue(Upscaler::Fsr1) ? Upscaler::Fsr1 : Upscaler::Fsr31;
}
std::string_view UpscalerConfigValue(Upscaler upscaler) { return upscaler==Upscaler::Fsr31 ? "fsr31" : "fsr1"; }
std::string_view UpscalerName(Upscaler upscaler) { return upscaler==Upscaler::Fsr31 ? "FSR 3.1" : "FSR 1.0"; }
std::string UpscalerTarget(Upscaler upscaler) { return "Patch1101.SetUpscaler("+std::string(UpscalerConfigValue(upscaler))+')'; }
bool IsUpscalerTarget(std::string_view target) { return o::AsciiLower(target).starts_with(kTargetPrefix); }
std::optional<Upscaler> ParseUpscalerTarget(std::string_view target) {
    for (const auto upscaler:kUpscalerChoices) if (o::AsciiLower(target)==o::AsciiLower(UpscalerTarget(upscaler))) return upscaler; // 메뉴가 만드는 두 명령과 정확히 같을 때만 인정한다.
    return std::nullopt;
}
std::string_view UpscalerMenuLabel(std::uint32_t language) {
    switch (language) {
    case 2: return "Mise à l'échelle";
    case 3: return "Hochskalierung";
    case 4: return "Método de escalado";
    case 5: return "アップスケーリング方式";
    case 7: return "업스케일링 방법";
    default: return "Upscaling Method";
    }
}
}
