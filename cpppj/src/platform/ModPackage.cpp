// WB와 같은 Acorn/패키지 규칙을 소비한다. 문자열 치환으로 JS 문법을 판정하지 않는다.
#include "platform/ModPackage.h"
#include "platform/ModContract.h"
#include "platform/ModPrelude.h"
#include "platform/ScriptEngine.h"
#include <algorithm>
#include <exception>
#include <vector>
#include <process.h>
#include <windows.h>

namespace netstorm::platform::modding { // 신뢰 검증기는 파일/게임/사용자 모듈 실행 권한이 없다.
namespace { // 원문이 JS 문자열에 들어가기 전 UTF-8 오류를 검사한다.
// overlong·서로게이트·U+10FFFF 초과·잘린 연속 바이트를 거절한다.
bool ValidUtf8(std::string_view text) {
    std::size_t index = 0;
    // UTF-8 code point를 하나씩 읽되 잘못된 원문을 대체 문자로 고치지 않는다.
    while (index < text.size()) {
        const auto first = static_cast<unsigned char>(text[index++]);
        if (first < 0x80) continue;
        std::uint32_t value = 0, minimum = 0;
        unsigned following = 0;
        if (first >= 0xc2 && first <= 0xdf) { value = first & 31; following = 1; minimum = 0x80; }
        else if (first >= 0xe0 && first <= 0xef) { value = first & 15; following = 2; minimum = 0x800; }
        else if (first >= 0xf0 && first <= 0xf4) { value = first & 7; following = 3; minimum = 0x10000; }
        else return false;
        if (text.size() - index < following) return false;
        // 정해진 연속 바이트 수만 합친다.
        for (unsigned count = 0; count < following; ++count) {
            const auto byte = static_cast<unsigned char>(text[index++]);
            if ((byte & 0xc0) != 0x80) return false;
            value = value << 6 | (byte & 63);
        }
        if (value < minimum || value > 0x10ffff || (value >= 0xd800 && value <= 0xdfff)) return false;
    }
    return true;
}
// 실패 결과에는 부분 패키지/정규화 원문을 남기지 않는다.
ModPackageResult Failure(std::string code, std::string message) { return {false, {}, {}, std::move(code), std::move(message)}; }
}

// 검증기의 출처 사본을 고정한다. 설치 단계에서는 이 생성자도 guest를 실행하지 않는다.
ModPackageValidator::ModPackageValidator(ModValidationSources sources) : sources_(std::move(sources)) {}

// 공통 JSON/모듈 AST를 검사하고 WB와 같은 정규화 결과를 반환한다.
ModPackageResult ModPackageValidator::Validate(std::string_view utf8) const {
    if (utf8.size() > kMaxPackageBytes || !ValidUtf8(utf8)) return Failure("invalidPackage", "패키지 크기 또는 UTF-8 오류");
    // Acorn의 신뢰 구문 분석은 JS 함수 호출이 깊다. guest256KiB와 분리한 전용4MiB OS 스택을 사용한다.
    struct ValidationCall {
        const ModPackageValidator* owner; // 대기 완료까지 살아 있는 신뢰 소스 소유자다.
        std::string_view input; // 호출자가 대기하는 동안 고정된 원문이다.
        ModPackageResult result; // 작업 스레드 종료를 기다린 뒤에만 읽는다.
    } call{this, utf8, {}};
    // CRT 초기화가 있는 작업 스레드에서만 신뢰 parser를 실행하며 사용자 모듈은 실행하지 않는다.
    const auto run = [](void* opaque) -> unsigned {
        auto& current = *static_cast<ValidationCall*>(opaque);
        current.result = current.owner->ValidateOnWorker(current.input);
        return 0;
    };
    const auto handle = reinterpret_cast<HANDLE>(::_beginthreadex(nullptr, 4u * 1024u * 1024u, run, &call, STACK_SIZE_PARAM_IS_A_RESERVATION, nullptr));
    if (!handle) return Failure("scriptError", "모드 패키지 검증 스레드 생성 실패");
    const auto status = ::WaitForSingleObject(handle, INFINITE);
    ::CloseHandle(handle);
    if (status != WAIT_OBJECT_0) return Failure("scriptError", "모드 패키지 검증 스레드 대기 실패");
    return call.result;
}

// 실제 모드는 평가하지 않으며 신뢰 AST 분석에만 더 큰 스택을 제공한다.
ModPackageResult ModPackageValidator::ValidateOnWorker(std::string_view utf8) const {
    try {
        ScriptEngineLimits limits;
        limits.stackBytes = 2u * 1024u * 1024u; // Acorn 전용이다. guest ModRuntime은 계속256KiB다.
        // JSON 문자열로 원문을 봉투에 담으면 제어 문자 하나가 최대6바이트로 늘어난다. guest 메시지 상한은 바꾸지 않는다.
        limits.synchronousJsonBytes = kMaxPackageBytes * 6 + 2;
        ScriptEngine engine(limits);
        const std::vector<ScriptModuleSource> modules{
            {"host/mod-api.js", std::string(kTextEncoderPrelude) + sources_.api},
            {"host/mod-package.js", sources_.package},
            {"host/acorn.js", sources_.parser},
            {"host/validate.js", "import {readModPackage} from './mod-package.js'; import {parse} from './acorn.js'; export default text => readModPackage(text, {parse});"}
        };
        const auto result = engine.LoadSynchronousModules(modules, "host/validate.js", Json(utf8).Dump());
        if (!result.succeeded) {
            auto code = result.timeLimitReached ? "timeLimit" : result.memoryLimitReached ? "quotaExceeded" : result.errorCode;
            if (std::find(kErrorCodes.begin(), kErrorCodes.end(), code) == kErrorCodes.end()) code = "invalidPackage";
            return Failure(std::move(code), result.text);
        }
        const auto package = Json::Parse(result.text);
        if (!package || !package->IsObject()) return Failure("invalidPackage", "검증기 출력 JSON 오류");
        return {true, *package, result.text, {}, {}};
    } catch (const std::exception& error) { return Failure("scriptError", error.what()); }
}
} // namespace netstorm::platform::modding
